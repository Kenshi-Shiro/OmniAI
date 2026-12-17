using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Moq.Protected;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Security;
using OmniAI.Providers.Providers;

namespace OmniAI.UnitTests;

public class AnthropicProviderTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Provider _providerConfig;
    private readonly ICryptoService _cryptoService;
    private readonly AnthropicProvider _provider;

    public AnthropicProviderTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object);

        _providerConfig = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Anthropic",
            Type = ProviderType.Anthropic,
            BaseUrl = "https://api.anthropic.com",
            IsEnabled = true,
            Timeout = TimeSpan.FromSeconds(60)
        };

        _cryptoService = new CryptoService();
        _provider = new AnthropicProvider(_httpClient, _providerConfig, _cryptoService);
    }

    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        _provider.ProviderType.Should().Be(ProviderType.Anthropic);
        _provider.Name.Should().Be("Anthropic");
        _provider.BaseUrl.Should().Be("https://api.anthropic.com");
    }

    [Fact]
    public async Task IsHealthyAsync_ShouldReturnTrue_WhenMessagesEndpointResponds()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/messages")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.IsHealthyAsync();

        result.Should().BeTrue();
    }

    [Fact]
    public async Task ListModelsAsync_ShouldReturnModels_WhenApiCallSucceeds()
    {
        var anthropicResponse = """
            {
                "data": [
                    {"id": "claude-3-opus-20240229", "type": "model", "display_name": "Claude 3 Opus", "created_at": "2024-02-29T00:00:00Z"},
                    {"id": "claude-3-sonnet-20240229", "type": "model", "display_name": "Claude 3 Sonnet", "created_at": "2024-02-29T00:00:00Z"},
                    {"id": "claude-3-haiku-20240307", "type": "model", "display_name": "Claude 3 Haiku", "created_at": "2024-03-07T00:00:00Z"}
                ],
                "has_more": false
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(anthropicResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var models = await _provider.ListModelsAsync();

        models.Should().HaveCount(3);
        models.Should().Contain(m => m.ModelId == "claude-3-opus-20240229");
        models.Should().Contain(m => m.ModelId == "claude-3-sonnet-20240229");
        models.Should().Contain(m => m.ModelId == "claude-3-haiku-20240307");
        models.All(m => m.ProviderId == _providerConfig.Id).Should().BeTrue();
        models.All(m => m.Type == ModelType.Chat).Should().BeTrue();
        models.All(m => m.SupportsStreaming).Should().BeTrue();
        models.All(m => m.MaxOutputTokens > 0).Should().BeTrue();
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldReturnResponse_WhenApiCallSucceeds()
    {
        var request = new ChatCompletionRequest
        {
            Model = "claude-3-sonnet-20240229",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            },
            Temperature = 0.7,
            MaxTokens = 100
        };

        var anthropicResponse = """
            {
                "id": "msg_123",
                "type": "message",
                "role": "assistant",
                "content": [{"type": "text", "text": "Hello! How can I help you?"}],
                "model": "claude-3-sonnet-20240229",
                "stop_reason": "end_turn",
                "stop_sequence": null,
                "usage": {"input_tokens": 10, "output_tokens": 15}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(anthropicResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/messages") && req.Method == HttpMethod.Post),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.CreateChatCompletionAsync(request);

        result.Should().NotBeNull();
        result.Id.Should().Be("msg_123");
        result.Model.Should().Be("claude-3-sonnet-20240229");
        result.Choices.Should().HaveCount(1);
        result.Choices[0].Message.Content.Should().Be("Hello! How can I help you?");
        result.Choices[0].FinishReason.Should().Be("stop");
        result.Usage.PromptTokens.Should().Be(10);
        result.Usage.CompletionTokens.Should().Be(15);
        result.Usage.TotalTokens.Should().Be(25);
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldHandleSystemMessage_WhenPresent()
    {
        var request = new ChatCompletionRequest
        {
            Model = "claude-3-sonnet-20240229",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "system", Content = "You are a helpful assistant" },
                new ChatMessage { Role = "user", Content = "Hello" }
            },
            Temperature = 0.7,
            MaxTokens = 100
        };

        var anthropicResponse = """
            {
                "id": "msg_123",
                "type": "message",
                "role": "assistant",
                "content": [{"type": "text", "text": "Hello!"}],
                "model": "claude-3-sonnet-20240229",
                "stop_reason": "end_turn",
                "usage": {"input_tokens": 15, "output_tokens": 5}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(anthropicResponse)
        };

        HttpRequestMessage? capturedRequest = null;
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(response);

        var result = await _provider.CreateChatCompletionAsync(request);

        result.Should().NotBeNull();
        capturedRequest.Should().NotBeNull();
        
        var requestBody = await capturedRequest!.Content!.ReadAsStringAsync();
        requestBody.Should().Contain("system");
        requestBody.Should().Contain("You are a helpful assistant");
    }

    [Fact]
    public async Task CreateChatCompletionStreamAsync_ShouldStreamChunks_WhenApiCallSucceeds()
    {
        var request = new ChatCompletionRequest
        {
            Model = "claude-3-sonnet-20240229",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } },
            Stream = true
        };

        var streamContent = """
            event: message_start
            data: {"type":"message_start","message":{"id":"msg_123","type":"message","role":"assistant","content":[],"model":"claude-3-sonnet-20240229","stop_reason":null,"stop_sequence":null,"usage":{"input_tokens":10,"output_tokens":0}}}

            event: content_block_delta
            data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"Hello"}}

            event: content_block_delta
            data: {"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" world"}}

            event: message_delta
            data: {"type":"message_delta","delta":{"stop_reason":"end_turn","stop_sequence":null},"usage":{"output_tokens":10}}

            event: message_stop
            data: {"type":"message_stop"}
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(streamContent)))
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/messages") && req.Method == HttpMethod.Post),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var chunks = new List<ChatCompletionStreamResponse>();
        await foreach (var chunk in _provider.CreateChatCompletionStreamAsync(request))
        {
            chunks.Add(chunk);
        }

        chunks.Should().HaveCountGreaterOrEqualTo(3);
        chunks.Should().Contain(c => c.Choices[0].Delta.Content == "Hello");
        chunks.Should().Contain(c => c.Choices[0].Delta.Content == " world");
        chunks.Should().Contain(c => c.Choices[0].FinishReason == "stop");
    }

    [Fact]
    public async Task ValidateConfigurationAsync_ShouldReturnValid_WhenHealthyAndHasModels()
    {
        var healthResponse = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/messages")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(healthResponse);

        var modelsResponse = """
            {
                "data": [{"id": "claude-3-sonnet-20240229", "type": "model", "display_name": "Claude 3 Sonnet", "created_at": "2024-02-29T00:00:00Z"}],
                "has_more": false
            }
            """;
        var modelsResponseMsg = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(modelsResponse)
        };
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(modelsResponseMsg);

        var result = await _provider.ValidateConfigurationAsync();

        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.AvailableModels.Should().Contain("claude-3-sonnet-20240229");
        result.Latency.Should().BeGreaterThan(TimeSpan.Zero);
    }
}