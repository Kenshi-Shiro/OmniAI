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

public class OpenAIProviderTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Provider _providerConfig;
    private readonly ICryptoService _cryptoService;
    private readonly OpenAIProvider _provider;

    public OpenAIProviderTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object);
        
        _providerConfig = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "OpenAI",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.openai.com",
            IsEnabled = true,
            Timeout = TimeSpan.FromSeconds(30)
        };

        _cryptoService = new CryptoService();
        _provider = new OpenAIProvider(_httpClient, _providerConfig, _cryptoService);
    }

    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        // Assert
        _provider.ProviderType.Should().Be(ProviderType.OpenAI);
        _provider.Name.Should().Be("OpenAI");
        _provider.BaseUrl.Should().Be("https://api.openai.com");
    }

    [Fact]
    public async Task IsHealthyAsync_ShouldReturnTrue_WhenHealthEndpointResponds()
    {
        // Arrange
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/health")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _provider.IsHealthyAsync();

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsHealthyAsync_ShouldReturnFalse_WhenHealthEndpointFails()
    {
        // Arrange
        var response = new HttpResponseMessage(HttpStatusCode.InternalServerError);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/health")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _provider.IsHealthyAsync();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsHealthyAsync_ShouldReturnFalse_WhenExceptionThrown()
    {
        // Arrange
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/health")),
                ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _provider.IsHealthyAsync();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ListModelsAsync_ShouldReturnModels_WhenApiCallSucceeds()
    {
        // Arrange
        var openAIResponse = """
            {
                "object": "list",
                "data": [
                    {"id": "gpt-4", "object": "model", "created": 1687882411, "owned_by": "openai", "permission": []},
                    {"id": "gpt-3.5-turbo", "object": "model", "created": 1677610602, "owned_by": "openai", "permission": []}
                ]
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(openAIResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var models = await _provider.ListModelsAsync();

        // Assert
        models.Should().HaveCount(2);
        models.Should().Contain(m => m.ModelId == "gpt-4");
        models.Should().Contain(m => m.ModelId == "gpt-3.5-turbo");
        models.All(m => m.ProviderId == _providerConfig.Id).Should().BeTrue();
        models.All(m => m.Type == ModelType.Chat).Should().BeTrue();
        models.All(m => m.SupportsStreaming).Should().BeTrue();
    }

    [Fact]
    public async Task ListModelsAsync_ShouldReturnEmptyList_WhenApiCallFails()
    {
        // Arrange
        var response = new HttpResponseMessage(HttpStatusCode.Unauthorized);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var models = await _provider.ListModelsAsync();

        // Assert
        models.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldReturnResponse_WhenApiCallSucceeds()
    {
        // Arrange
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            },
            Temperature = 0.7,
            MaxTokens = 100
        };

        var openAIResponse = """
            {
                "id": "chatcmpl-123",
                "object": "chat.completion",
                "created": 1677652288,
                "model": "gpt-4",
                "choices": [
                    {
                        "index": 0,
                        "message": {
                            "role": "assistant",
                            "content": "Hello! How can I help you?"
                        },
                        "finish_reason": "stop"
                    }
                ],
                "usage": {
                    "prompt_tokens": 10,
                    "completion_tokens": 15,
                    "total_tokens": 25
                }
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(openAIResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/chat/completions")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _provider.CreateChatCompletionAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be("chatcmpl-123");
        result.Model.Should().Be("gpt-4");
        result.Choices.Should().HaveCount(1);
        result.Choices[0].Message.Content.Should().Be("Hello! How can I help you?");
        result.Choices[0].FinishReason.Should().Be("stop");
        result.Usage.PromptTokens.Should().Be(10);
        result.Usage.CompletionTokens.Should().Be(15);
        result.Usage.TotalTokens.Should().Be(25);
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldThrow_WhenApiCallFails()
    {
        // Arrange
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } }
        };

        var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{\"error\":{\"message\":\"Invalid model\"}}")
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/chat/completions")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act & Assert
        await _provider.Invoking(p => p.CreateChatCompletionAsync(request))
            .Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task CreateEmbeddingsAsync_ShouldReturnEmbeddings_WhenApiCallSucceeds()
    {
        // Arrange
        var request = new EmbeddingRequest
        {
            Model = "text-embedding-ada-002",
            Input = new List<string> { "Hello world", "Test input" }
        };

        var openAIResponse = """
            {
                "object": "list",
                "data": [
                    {"object": "embedding", "embedding": [0.1, 0.2, 0.3], "index": 0},
                    {"object": "embedding", "embedding": [0.4, 0.5, 0.6], "index": 1}
                ],
                "model": "text-embedding-ada-002",
                "usage": {"prompt_tokens": 10, "total_tokens": 10}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(openAIResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/embeddings")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var result = await _provider.CreateEmbeddingsAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Data.Should().HaveCount(2);
        result.Data[0].Embedding.Should().BeEquivalentTo(new[] { 0.1, 0.2, 0.3 });
        result.Data[1].Embedding.Should().BeEquivalentTo(new[] { 0.4, 0.5, 0.6 });
        result.Usage.PromptTokens.Should().Be(10);
        result.Usage.TotalTokens.Should().Be(10);
    }

    [Fact]
    public async Task CreateChatCompletionStreamAsync_ShouldStreamChunks_WhenApiCallSucceeds()
    {
        // Arrange
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } },
            Stream = true
        };

        var streamContent = """
            data: {"id":"chatcmpl-123","object":"chat.completion.chunk","created":1677652288,"model":"gpt-4","choices":[{"index":0,"delta":{"role":"assistant","content":"Hello"},"finish_reason":null}]}

            data: {"id":"chatcmpl-123","object":"chat.completion.chunk","created":1677652288,"model":"gpt-4","choices":[{"index":0,"delta":{"content":" world"},"finish_reason":null}]}

            data: {"id":"chatcmpl-123","object":"chat.completion.chunk","created":1677652288,"model":"gpt-4","choices":[{"index":0,"delta":{},"finish_reason":"stop"}]}

            data: [DONE]
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(streamContent)))
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/chat/completions") && req.Method == HttpMethod.Post),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        // Act
        var chunks = new List<ChatCompletionStreamResponse>();
        await foreach (var chunk in _provider.CreateChatCompletionStreamAsync(request))
        {
            chunks.Add(chunk);
        }

        // Assert
        chunks.Should().HaveCount(3);
        chunks[0].Choices[0].Delta.Content.Should().Be("Hello");
        chunks[1].Choices[0].Delta.Content.Should().Be(" world");
        chunks[2].Choices[0].FinishReason.Should().Be("stop");
    }

    [Fact]
    public async Task ValidateConfigurationAsync_ShouldReturnValid_WhenHealthyAndHasModels()
    {
        // Arrange
        var healthResponse = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/health")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(healthResponse);

        var modelsResponse = """
            {
                "object": "list",
                "data": [{"id": "gpt-4", "object": "model", "created": 1687882411, "owned_by": "openai", "permission": []}]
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

        // Act
        var result = await _provider.ValidateConfigurationAsync();

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.AvailableModels.Should().Contain("gpt-4");
        result.Latency.Should().BeGreaterThan(TimeSpan.Zero);
    }

    [Fact]
    public void GetApiKey_ShouldReturnPlainKey_WhenSet()
    {
        // Arrange
        _providerConfig.ApiKey = "sk-test123";

        // Act
        var apiKey = _provider.GetType()
            .GetMethod("GetApiKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(_provider, null) as string;

        // Assert
        apiKey.Should().Be("sk-test123");
    }

    [Fact]
    public void GetApiKey_ShouldDecryptEncryptedKey_WhenPlainKeyNotSet()
    {
        // Arrange
        _providerConfig.ApiKey = null;
        var encrypted = _cryptoService.Encrypt("sk-encrypted123");
        _providerConfig.EncryptedApiKey = encrypted;

        // Act
        var apiKey = _provider.GetType()
            .GetMethod("GetApiKey", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(_provider, null) as string;

        // Assert
        apiKey.Should().Be("sk-encrypted123");
    }
}