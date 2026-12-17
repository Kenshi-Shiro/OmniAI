using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Gateway.Services;
using OmniAI.Core.Enums;

namespace OmniAI.UnitTests;

public class GatewayServiceTests
{
    private readonly Mock<IApiKeyService> _apiKeyServiceMock;
    private readonly Mock<IProviderService> _providerServiceMock;
    private readonly Mock<IRoutingService> _routingServiceMock;
    private readonly Mock<ProviderFactory> _providerFactoryMock;
    private readonly Mock<IRequestLogRepository> _requestLogRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<Microsoft.Extensions.Logging.ILogger<GatewayService>> _loggerMock;
    private readonly GatewaySettings _settings;
    private readonly GatewayService _gatewayService;

    public GatewayServiceTests()
    {
        _apiKeyServiceMock = new Mock<IApiKeyService>();
        _providerServiceMock = new Mock<IProviderService>();
        _routingServiceMock = new Mock<IRoutingService>();
        
        // ProviderFactory needs special setup
        var httpClientFactoryMock = new Mock<IHttpClientFactory>();
        var cryptoServiceMock = new Mock<ICryptoService>();
        var services = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        services.AddSingleton(httpClientFactoryMock.Object);
        services.AddSingleton(cryptoServiceMock.Object);
        _providerFactoryMock = new Mock<ProviderFactory>(services.BuildServiceProvider()) { CallBase = true };

        _requestLogRepositoryMock = new Mock<IRequestLogRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _loggerMock = new Mock<Microsoft.Extensions.Logging.ILogger<GatewayService>>();
        _settings = new GatewaySettings { Host = "localhost", Port = 5000 };

        _gatewayService = new GatewayService(
            _apiKeyServiceMock.Object,
            _providerServiceMock.Object,
            _routingServiceMock.Object,
            _providerFactoryMock.Object,
            _requestLogRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _loggerMock.Object,
            _settings);
    }

    [Fact]
    public async Task HandleChatCompletionAsync_ShouldReturnUnauthorized_WhenApiKeyInvalid()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } }
        };

        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult { IsValid = false, ErrorMessage = "Invalid API key" });

        var result = await _gatewayService.HandleChatCompletionAsync("omni_invalid", request);

        result.Should().NotBeNull();
        result.Error.Should().NotBeNull();
        result.Error!.Message.Should().Be("Invalid API key");
        result.Error.Type.Should().Be("invalid_request_error");
    }

    [Fact]
    public async Task HandleChatCompletionAsync_ShouldRouteRequest_WhenApiKeyValid()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } }
        };

        var apiKeyId = Guid.NewGuid();
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult 
            { 
                IsValid = true, 
                ApiKeyId = apiKeyId,
                RateLimit = 1000
            });

        _routingServiceMock.Setup(x => x.RouteAsync(It.IsAny<RoutingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoutingResult
            {
                Success = true,
                ProviderId = Guid.NewGuid(),
                ModelId = "gpt-4"
            });

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.CreateChatCompletionAsync(It.IsAny<ChatCompletionRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChatCompletionResponse
            {
                Id = "chatcmpl-test",
                Model = "gpt-4",
                Choices = new List<ChatChoice>
                {
                    new ChatChoice
                    {
                        Index = 0,
                        Message = new ChatMessage { Role = "assistant", Content = "Hello!" },
                        FinishReason = "stop"
                    }
                },
                Usage = new Usage { PromptTokens = 10, CompletionTokens = 15, TotalTokens = 25 }
            });

        _providerFactoryMock.Setup(x => x.CreateProvider(It.IsAny<Provider>()))
            .Returns(mockProvider.Object);

        _providerServiceMock.Setup(x => x.GetProviderAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Provider { Id = Guid.NewGuid(), Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.test.com" });

        _requestLogRepositoryMock.Setup(x => x.AddAsync(It.IsAny<RequestLog>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _gatewayService.HandleChatCompletionAsync("omni_valid", request);

        result.Should().NotBeNull();
        result.Id.Should().Be("chatcmpl-test");
        result.Model.Should().Be("gpt-4");
        result.Choices.Should().HaveCount(1);
        result.Choices[0].Message.Content.Should().Be("Hello!");

        _requestLogRepositoryMock.Verify(x => x.AddAsync(It.IsAny<RequestLog>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleChatCompletionAsync_ShouldReturnError_WhenRoutingFails()
    {
        var request = new ChatCompletionRequest
        {
            Model = "unsupported-model",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } }
        };

        var apiKeyId = Guid.NewGuid();
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult 
            { 
                IsValid = true, 
                ApiKeyId = apiKeyId 
            });

        _routingServiceMock.Setup(x => x.RouteAsync(It.IsAny<RoutingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoutingResult
            {
                Success = false,
                ErrorMessage = "No provider supports model"
            });

        var result = await _gatewayService.HandleChatCompletionAsync("omni_valid", request);

        result.Should().NotBeNull();
        result.Error.Should().NotBeNull();
        result.Error!.Message.Should().Contain("No provider supports model");
    }

    [Fact]
    public async Task HandleChatCompletionAsync_ShouldReturnError_WhenProviderCallFails()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage> { new ChatMessage { Role = "user", Content = "Hello" } }
        };

        var apiKeyId = Guid.NewGuid();
        var providerId = Guid.NewGuid();
        
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult 
            { 
                IsValid = true, 
                ApiKeyId = apiKeyId 
            });

        _routingServiceMock.Setup(x => x.RouteAsync(It.IsAny<RoutingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoutingResult
            {
                Success = true,
                ProviderId = providerId,
                ModelId = "gpt-4"
            });

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.CreateChatCompletionAsync(It.IsAny<ChatCompletionRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Provider error"));

        _providerFactoryMock.Setup(x => x.CreateProvider(It.IsAny<Provider>()))
            .Returns(mockProvider.Object);

        _providerServiceMock.Setup(x => x.GetProviderAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Provider { Id = providerId, Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.test.com" });

        _requestLogRepositoryMock.Setup(x => x.AddAsync(It.IsAny<RequestLog>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _gatewayService.HandleChatCompletionAsync("omni_valid", request);

        result.Should().NotBeNull();
        result.Error.Should().NotBeNull();
        result.Error!.Message.Should().Contain("Provider error");
    }

    [Fact]
    public async Task HandleEmbeddingsAsync_ShouldReturnEmbeddings_WhenSuccessful()
    {
        var request = new EmbeddingRequest
        {
            Model = "text-embedding-ada-002",
            Input = new List<string> { "Hello world" }
        };

        var apiKeyId = Guid.NewGuid();
        var providerId = Guid.NewGuid();
        
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult { IsValid = true, ApiKeyId = apiKeyId });

        _routingServiceMock.Setup(x => x.RouteAsync(It.IsAny<RoutingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RoutingResult
            {
                Success = true,
                ProviderId = providerId,
                ModelId = "text-embedding-ada-002"
            });

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.CreateEmbeddingsAsync(It.IsAny<EmbeddingRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new EmbeddingResponse
            {
                Data = new List<EmbeddingData>
                {
                    new EmbeddingData { Embedding = new List<float> { 0.1f, 0.2f, 0.3f }, Index = 0 }
                },
                Model = "text-embedding-ada-002",
                Usage = new Usage { PromptTokens = 5, TotalTokens = 5 }
            });

        _providerFactoryMock.Setup(x => x.CreateProvider(It.IsAny<Provider>()))
            .Returns(mockProvider.Object);

        _providerServiceMock.Setup(x => x.GetProviderAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Provider { Id = providerId, Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.test.com" });

        _requestLogRepositoryMock.Setup(x => x.AddAsync(It.IsAny<RequestLog>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _gatewayService.HandleEmbeddingsAsync("omni_valid", request);

        result.Should().NotBeNull();
        result.Data.Should().HaveCount(1);
        result.Data[0].Embedding.Should().BeEquivalentTo(new[] { 0.1f, 0.2f, 0.3f });
    }

    [Fact]
    public async Task HandleListModelsAsync_ShouldReturnModels_WhenSuccessful()
    {
        var apiKeyId = Guid.NewGuid();
        
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult { IsValid = true, ApiKeyId = apiKeyId });

        var provider1 = new Provider { Id = Guid.NewGuid(), Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com" };
        var provider2 = new Provider { Id = Guid.NewGuid(), Name = "Gemini", Type = ProviderType.Gemini, BaseUrl = "https://generativelanguage.googleapis.com" };

        _providerServiceMock.Setup(x => x.GetEnabledProvidersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Provider> { provider1, provider2 });

        var mockProvider1 = new Mock<IAIProvider>();
        mockProvider1.Setup(x => x.ListModelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model>
            {
                new Model { ProviderId = provider1.Id, ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat }
            });

        var mockProvider2 = new Mock<IAIProvider>();
        mockProvider2.Setup(x => x.ListModelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model>
            {
                new Model { ProviderId = provider2.Id, ModelId = "gemini-1.5-pro", Name = "Gemini 1.5 Pro", Type = ModelType.Chat }
            });

        _providerFactoryMock.SetupSequence(x => x.CreateProvider(It.IsAny<Provider>()))
            .Returns(mockProvider1.Object)
            .Returns(mockProvider2.Object);

        var result = await _gatewayService.HandleListModelsAsync("omni_valid");

        result.Should().NotBeNull();
        result.Data.Should().HaveCount(2);
        result.Data.Should().Contain(m => m.Id == "gpt-4");
        result.Data.Should().Contain(m => m.Id == "gemini-1.5-pro");
    }

    [Fact]
    public async Task HandleGetModelAsync_ShouldReturnModel_WhenExists()
    {
        var apiKeyId = Guid.NewGuid();
        var modelId = "gpt-4";
        
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult { IsValid = true, ApiKeyId = apiKeyId });

        var provider = new Provider { Id = Guid.NewGuid(), Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com" };

        _providerServiceMock.Setup(x => x.GetEnabledProvidersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Provider> { provider });

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.ListModelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model>
            {
                new Model { ProviderId = provider.Id, ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat }
            });

        _providerFactoryMock.Setup(x => x.CreateProvider(provider))
            .Returns(mockProvider.Object);

        var result = await _gatewayService.HandleGetModelAsync("omni_valid", modelId);

        result.Should().NotBeNull();
        result.Id.Should().Be("gpt-4");
    }

    [Fact]
    public async Task HandleGetModelAsync_ShouldReturnNull_WhenNotFound()
    {
        var apiKeyId = Guid.NewGuid();
        
        _apiKeyServiceMock.Setup(x => x.ValidateApiKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApiKeyValidationResult { IsValid = true, ApiKeyId = apiKeyId });

        var provider = new Provider { Id = Guid.NewGuid(), Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com" };

        _providerServiceMock.Setup(x => x.GetEnabledProvidersAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Provider> { provider });

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.ListModelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model>
            {
                new Model { ProviderId = provider.Id, ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat }
            });

        _providerFactoryMock.Setup(x => x.CreateProvider(provider))
            .Returns(mockProvider.Object);

        var result = await _gatewayService.HandleGetModelAsync("omni_valid", "non-existent");

        result.Should().BeNull();
    }

    [Fact]
    public async Task StartAsync_ShouldInitializeGateway()
    {
        await _gatewayService.StartAsync();

        _gatewayService.IsRunning.Should().BeTrue();
        _gatewayService.Port.Should().Be(5000);
        _gatewayService.BaseUrl.Should().Be("http://localhost:5000");
    }

    [Fact]
    public async Task StopAsync_ShouldStopGateway()
    {
        await _gatewayService.StartAsync();
        _gatewayService.IsRunning.Should().BeTrue();

        await _gatewayService.StopAsync();

        _gatewayService.IsRunning.Should().BeFalse();
    }

    [Fact]
    public void Constructor_ShouldInitializeWithSettings()
    {
        var settings = new GatewaySettings { Host = "0.0.0.0", Port = 8080 };
        
        var service = new GatewayService(
            _apiKeyServiceMock.Object,
            _providerServiceMock.Object,
            _routingServiceMock.Object,
            _providerFactoryMock.Object,
            _requestLogRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _loggerMock.Object,
            settings);

        service.Port.Should().Be(8080);
        service.BaseUrl.Should().Be("http://0.0.0.0:8080");
    }
}