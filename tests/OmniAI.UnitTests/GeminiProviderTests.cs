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

public class GeminiProviderTests
{
    private readonly Mock<HttpMessageHandler> _httpMessageHandlerMock;
    private readonly HttpClient _httpClient;
    private readonly Provider _providerConfig;
    private readonly ICryptoService _cryptoService;
    // Use GoogleProvider instead of GeminiProvider
    private readonly GoogleProvider _provider;

    public GeminiProviderTests()
    {
        _httpMessageHandlerMock = new Mock<HttpMessageHandler>();
        _httpClient = new HttpClient(_httpMessageHandlerMock.Object);

        _providerConfig = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Gemini",
            Type = ProviderType.Gemini,
            BaseUrl = "https://generativelanguage.googleapis.com",
            IsEnabled = true,
            Timeout = TimeSpan.FromSeconds(30)
        };

        _cryptoService = new CryptoService();
        _provider = new GoogleProvider(_httpClient, _providerConfig, _cryptoService);
    }

    [Fact]
    public void Constructor_ShouldSetProperties()
    {
        _provider.ProviderType.Should().Be(ProviderType.Gemini);
        _provider.Name.Should().Be("Gemini");
        _provider.BaseUrl.Should().Be("https://generativelanguage.googleapis.com");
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
        var geminiResponse = """
            {
                "models": [
                    {"name": "models/gemini-1.5-pro", "displayName": "Gemini 1.5 Pro", "description": "Best for complex tasks", "supportedGenerationMethods": ["generateContent"]},
                    {"name": "models/gemini-1.5-flash", "displayName": "Gemini 1.5 Flash", "description": "Fast and versatile", "supportedGenerationMethods": ["generateContent"]},
                    {"name": "models/embedding-001", "displayName": "Text Embedding", "description": "For embeddings", "supportedGenerationMethods": ["embedContent"]}
                ]
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(geminiResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains("/v1/models")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var models = await _provider.ListModelsAsync();

        models.Should().HaveCount(3);
        models.Should().Contain(m => m.ModelId == "gemini-1.5-pro");
        models.Should().Contain(m => m.ModelId == "gemini-1.5-flash");
        models.Should().Contain(m => m.ModelId == "embedding-001");
        models.All(m => m.ProviderId == _providerConfig.Id).Should().BeTrue();
    }

    [Fact]
    public async Task CreateChatCompletionAsync_ShouldReturnResponse_WhenApiCallSucceeds()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gemini-1.5-pro",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            },
            Temperature = 0.7,
            MaxTokens = 100
        };

        var geminiResponse = """
            {
                "candidates": [
                    {
                        "content": {
                            "parts": [{"text": "Hello! How can I help you?"}],
                            "role": "model"
                        },
                        "finishReason": "STOP",
                        "index": 0,
                        "safetyRatings": []
                    }
                ],
                "usageMetadata": {
                    "promptTokenCount": 10,
                    "candidatesTokenCount": 15,
                    "totalTokenCount": 25
                }
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(geminiResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains(":generateContent")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.CreateChatCompletionAsync(request);

        result.Should().NotBeNull();
        result.Model.Should().Be("gemini-1.5-pro");
        result.Choices.Should().HaveCount(1);
        result.Choices[0].Message.Content.Should().Be("Hello! How can I help you?");
        result.Choices[0].FinishReason.Should().Be("stop");
        result.Usage.PromptTokens.Should().Be(10);
        result.Usage.CompletionTokens.Should().Be(15);
        result.Usage.TotalTokens.Should().Be(25);
    }

    [Fact]
    public async Task CreateEmbeddingsAsync_ShouldReturnEmbeddings_WhenApiCallSucceeds()
    {
        var request = new EmbeddingRequest
        {
            Model = "embedding-001",
            Input = new List<string> { "Hello world", "Test input" }
        };

        var geminiResponse = """
            {
                "embeddings": [
                    {"values": [0.1, 0.2, 0.3]},
                    {"values": [0.4, 0.5, 0.6]}
                ]
            }
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(geminiResponse)
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains(":embedContent")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var result = await _provider.CreateEmbeddingsAsync(request);

        result.Should().NotBeNull();
        result.Data.Should().HaveCount(2);
        result.Data[0].Embedding.Should().BeEquivalentTo(new[] { 0.1, 0.2, 0.3 });
        result.Data[1].Embedding.Should().BeEquivalentTo(new[] { 0.4, 0.5, 0.6 });
    }

    [Fact]
    public async Task CreateChatCompletionStreamAsync_ShouldStreamChunks_WhenApiCallSucceeds()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gemini-1.5-pro",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } },
            Stream = true
        };

        var streamContent = """
            data: {"candidates":[{"content":{"parts":[{"text":"Hello"}],"role":"model"},"finishReason":null,"index":0}]}

            data: {"candidates":[{"content":{"parts":[{"text":" world"}],"role":"model"},"finishReason":null,"index":0}]}

            data: {"candidates":[{"content":{"parts":[],"role":"model"},"finishReason":"STOP","index":0}]}
            """;

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(streamContent)))
        };

        _httpMessageHandlerMock.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString().Contains(":streamGenerateContent") && req.Method == HttpMethod.Post),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var chunks = new List<ChatCompletionStreamResponse>();
        await foreach (var chunk in _provider.CreateChatCompletionStreamAsync(request))
        {
            chunks.Add(chunk);
        }

        chunks.Should().HaveCount(3);
        chunks[0].Choices[0].Delta.Content.Should().Be("Hello");
        chunks[1].Choices[0].Delta.Content.Should().Be(" world");
        chunks[2].Choices[0].FinishReason.Should().Be("stop");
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
                "models": [{"name": "models/gemini-1.5-pro", "displayName": "Gemini 1.5 Pro", "description": "Best for complex tasks", "supportedGenerationMethods": ["generateContent"]}]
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
        result.AvailableModels.Should().Contain("gemini-1.5-pro");
        result.Latency.Should().BeGreaterThan(TimeSpan.Zero);
    }
}