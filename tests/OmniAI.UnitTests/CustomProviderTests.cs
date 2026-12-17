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

public class CustomProviderTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Provider _providerConfig;
    private readonly ICryptoService _cryptoService;
    private readonly CustomProvider _provider;

    public CustomProviderTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object);

        _providerConfig = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Custom API",
            Type = ProviderType.Custom,
            BaseUrl = "https://custom-api.example.com",
            IsEnabled = true,
            Timeout = TimeSpan.FromSeconds(30),
            CustomHeaders = new Dictionary<string, string>
            {
                { "X-Custom-Header", "custom-value" },
                { "Authorization", "Bearer custom-token" }
            },
            CustomParameters = new Dictionary<string, object>
            {
                { "custom_param", "custom_value" }
            }
        };

        _cryptoService = new CryptoService();
        _provider = new CustomProvider(_httpClient, _providerConfig, _cryptoService);
    }

    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        _provider.ProviderType.Should().Be(ProviderType.Custom);
        _provider.Name.Should().Be("Custom API");
        _provider.BaseUrl.Should().Be("https://custom-api.example.com");
    }

    [Fact]
    public void Constructor_ShouldAddCustomHeaders_WhenConfigured()
    {
        _provider.GetType()
            .GetField("_customHeaders", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(_provider)
            .Should().NotBeNull();
    }

    [Fact]
    public async Task IsHealthyAsync_ShouldReturnTrue_WhenModelsEndpointResponds()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.IsHealthyAsync();

        result.Should().BeTrue();
    }

    [Fact]
    public async Task ListModelsAsync_ShouldReturnModels_WhenApiCallSucceeds()
    {
        var customResponse = """
            {
                "data": [
                    {"id": "custom-model-1", "object": "model", "created": 1677652288, "owned_by": "custom"},
                    {"id": "custom-model-2", "object": "model", "created": 1677652288, "owned_by": "custom"}
                ]
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(customResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var models = await _provider.ListModelsAsync();

        models.Should().HaveCount(2);
        models.Should().Contain(m => m.ModelId == "custom-model-1");
        models.Should().Contain(m => m.ModelId == "custom-model-2");
        models.All(m => m.ProviderId == _providerConfig.Id).Should().BeTrue();
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldIncludeCustomHeaders_WhenConfigured()
    {
        var request = new ChatCompletionRequest
        {
            Model = "custom-model-1",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            }
        };

        var customResponse = """
            {
                "id": "chatcmpl-custom",
                "object": "chat.completion",
                "created": 1677652288,
                "model": "custom-model-1",
                "choices": [
                    {
                        "index": 0,
                        "message": {"role": "assistant", "content": "Hello!"},
                        "finish_reason": "stop"
                    }
                ],
                "usage": {"prompt_tokens": 5, "completion_tokens": 5, "total_tokens": 10}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(customResponse)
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
        
        capturedRequest!.Headers.Should().ContainKey("X-Custom-Header");
        capturedRequest.Headers.GetValues("X-Custom-Header").Should().Contain("custom-value");
        
        capturedRequest.Headers.Authorization.Should().NotBeNull();
        capturedRequest.Headers.Authorization!.Scheme.Should().Be("Bearer");
        capturedRequest.Headers.Authorization.Parameter.Should().Be("custom-token");
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldIncludeCustomParameters_WhenConfigured()
    {
        var request = new ChatCompletionRequest
        {
            Model = "custom-model-1",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            }
        };

        var customResponse = """
            {
                "id": "chatcmpl-custom",
                "object": "chat.completion",
                "created": 1677652288,
                "model": "custom-model-1",
                "choices": [
                    {
                        "index": 0,
                        "message": {"role": "assistant", "content": "Hello!"},
                        "finish_reason": "stop"
                    }
                ],
                "usage": {"prompt_tokens": 5, "completion_tokens": 5, "total_tokens": 10}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(customResponse)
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
        requestBody.Should().Contain("custom_param");
        requestBody.Should().Contain("custom_value");
    }

    [Fact]
    public async Task CreateEmbeddingsAsync_ShouldReturnEmbeddings_WhenApiCallSucceeds()
    {
        var request = new EmbeddingRequest
        {
            Model = "custom-embedding-model",
            Input = new List<string> { "Hello world", "Test input" }
        };

        var customResponse = """
            {
                "object": "list",
                "data": [
                    {"object": "embedding", "embedding": [0.1, 0.2, 0.3], "index": 0},
                    {"object": "embedding", "embedding": [0.4, 0.5, 0.6], "index": 1}
                ],
                "model": "custom-embedding-model",
                "usage": {"prompt_tokens": 10, "total_tokens": 10}
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(customResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/embeddings")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.CreateEmbeddingsAsync(request);

        result.Should().NotBeNull();
        result.Data.Should().HaveCount(2);
        result.Data[0].Embedding.Should().BeEquivalentTo(new[] { 0.1, 0.2, 0.3 });
        result.Data[1].Embedding.Should().BeEquivalentTo(new[] { 0.4, 0.5, 0.6 });
    }

    [Fact]
    public async Task ValidateConfigurationAsync_ShouldReturnValid_WhenHealthyAndHasModels()
    {
        var healthResponse = new HttpResponseMessage(HttpStatusCode.OK);
        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(healthResponse);

        var modelsResponse = """
            {
                "data": [{"id": "custom-model-1", "object": "model", "created": 1677652288, "owned_by": "custom"}]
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
        result.AvailableModels.Should().Contain("custom-model-1");
        result.Latency.Should().BeGreaterThan(TimeSpan.Zero);
    }
}