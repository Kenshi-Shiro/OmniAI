using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Application.Services;

namespace OmniAI.UnitTests;

public class ProviderServiceTests
{
    private readonly Mock<IProviderRepository> _providerRepositoryMock;
    private readonly Mock<IModelRepository> _modelRepositoryMock;
    private readonly Mock<IProviderFactory> _providerFactoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly ProviderService _providerService;

    public ProviderServiceTests()
    {
        _providerRepositoryMock = new Mock<IProviderRepository>();
        _modelRepositoryMock = new Mock<IModelRepository>();
        _providerFactoryMock = new Mock<IProviderFactory>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _providerService = new ProviderService(
            _providerRepositoryMock.Object,
            _modelRepositoryMock.Object,
            _providerFactoryMock.Object,
            _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CreateProviderAsync_ShouldCreateProviderAndModels()
    {
        // Arrange
        var request = new CreateProviderRequest
        {
            Name = "Test OpenAI",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.openai.com",
            ApiKey = "sk-test123",
            Priority = 10,
            Weight = 1.5,
            Timeout = TimeSpan.FromSeconds(60),
            MaxRetries = 5,
            RetryDelay = TimeSpan.FromSeconds(2),
            CustomHeaders = new Dictionary<string, string> { { "X-Custom", "value" } },
            CustomParameters = new Dictionary<string, object> { { "param", "value" } },
            Models = new List<CreateModelRequest>
            {
                new CreateModelRequest
                {
                    Name = "GPT-4",
                    ModelId = "gpt-4",
                    Type = ModelType.Chat,
                    ContextWindow = 8192,
                    MaxOutputTokens = 4096,
                    SupportsStreaming = true,
                    SupportsFunctions = true,
                    SupportsVision = false,
                    SupportsJsonMode = true,
                    IsDefault = true
                }
            }
        };

        Provider? capturedProvider = null;
        Model? capturedModel = null;

        _providerRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Provider>(), It.IsAny<CancellationToken>()))
            .Callback<Provider, CancellationToken>((p, _) => capturedProvider = p)
            .Returns(Task.CompletedTask);

        _modelRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Model>(), It.IsAny<CancellationToken>()))
            .Callback<Model, CancellationToken>((m, _) => capturedModel = m)
            .Returns(Task.CompletedTask);

        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _providerService.CreateProviderAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Test OpenAI");
        result.Type.Should().Be(ProviderType.OpenAI);
        result.BaseUrl.Should().Be("https://api.openai.com");
        result.ApiKey.Should().Be("sk-test123");
        result.Priority.Should().Be(10);
        result.Weight.Should().Be(1.5);
        result.Timeout.Should().Be(TimeSpan.FromSeconds(60));
        result.MaxRetries.Should().Be(5);
        result.RetryDelay.Should().Be(TimeSpan.FromSeconds(2));
        result.CustomHeaders.Should().ContainKey("X-Custom");
        result.CustomParameters.Should().ContainKey("param");

        capturedProvider.Should().NotBeNull();
        capturedModel.Should().NotBeNull();
        capturedModel!.Name.Should().Be("GPT-4");
        capturedModel.ModelId.Should().Be("gpt-4");
        capturedModel.ProviderId.Should().Be(capturedProvider!.Id);
        capturedModel.IsDefault.Should().BeTrue();

        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task GetProviderAsync_ShouldReturnProvider_WhenExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var expectedProvider = new Provider
        {
            Id = providerId,
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com"
        };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedProvider);

        // Act
        var result = await _providerService.GetProviderAsync(providerId);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(providerId);
        result.Name.Should().Be("Test Provider");
    }

    [Fact]
    public async Task GetProviderAsync_ShouldReturnNull_WhenNotExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act
        var result = await _providerService.GetProviderAsync(providerId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllProvidersAsync_ShouldReturnAllProviders()
    {
        // Arrange
        var providers = new List<Provider>
        {
            new Provider { Id = Guid.NewGuid(), Name = "Provider 1", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com" },
            new Provider { Id = Guid.NewGuid(), Name = "Provider 2", Type = ProviderType.Gemini, BaseUrl = "https://api2.com" }
        };

        _providerRepositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        // Act
        var result = await _providerService.GetAllProvidersAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Name == "Provider 1");
        result.Should().Contain(p => p.Name == "Provider 2");
    }

    [Fact]
    public async Task GetEnabledProvidersAsync_ShouldReturnOnlyEnabledProviders()
    {
        // Arrange
        var providers = new List<Provider>
        {
            new Provider { Id = Guid.NewGuid(), Name = "Enabled Provider", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true },
            new Provider { Id = Guid.NewGuid(), Name = "Disabled Provider", Type = ProviderType.Gemini, BaseUrl = "https://api2.com", IsEnabled = false }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Provider> { providers[0] });

        // Act
        var result = await _providerService.GetEnabledProvidersAsync();

        // Assert
        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Enabled Provider");
        result.First().IsEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateProviderAsync_ShouldUpdateProvider_WhenExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var existingProvider = new Provider
        {
            Id = providerId,
            Name = "Original Name",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.original.com",
            IsEnabled = true,
            Priority = 5,
            Weight = 1.0
        };

        var request = new UpdateProviderRequest
        {
            Name = "Updated Name",
            BaseUrl = "https://api.updated.com",
            IsEnabled = false,
            Priority = 10,
            Weight = 2.0,
            Timeout = TimeSpan.FromSeconds(45),
            MaxRetries = 3,
            RetryDelay = TimeSpan.FromSeconds(1),
            CustomHeaders = new Dictionary<string, string> { { "X-New", "header" } },
            CustomParameters = new Dictionary<string, object> { { "newParam", "value" } },
            ApiKey = "new-api-key"
        };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingProvider);

        _providerRepositoryMock.Setup(x => x.Update(It.IsAny<Provider>()));
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _providerService.UpdateProviderAsync(providerId, request);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Name");
        result.BaseUrl.Should().Be("https://api.updated.com");
        result.IsEnabled.Should().BeFalse();
        result.Priority.Should().Be(10);
        result.Weight.Should().Be(2.0);
        result.Timeout.Should().Be(TimeSpan.FromSeconds(45));
        result.MaxRetries.Should().Be(3);
        result.RetryDelay.Should().Be(TimeSpan.FromSeconds(1));
        result.CustomHeaders.Should().ContainKey("X-New");
        result.CustomParameters.Should().ContainKey("newParam");
        result.ApiKey.Should().Be("new-api-key");
        result.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task UpdateProviderAsync_ShouldReturnNull_WhenNotExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var request = new UpdateProviderRequest { Name = "Updated" };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act
        var result = await _providerService.UpdateProviderAsync(providerId, request);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteProviderAsync_ShouldDeleteProviderAndModels_WhenExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var provider = new Provider { Id = providerId, Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.com" };
        var models = new List<Model>
        {
            new Model { Id = Guid.NewGuid(), ProviderId = providerId, ModelId = "model1" },
            new Model { Id = Guid.NewGuid(), ProviderId = providerId, ModelId = "model2" }
        };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(provider);

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(models);

        _providerRepositoryMock.Setup(x => x.Remove(It.IsAny<Provider>()));
        _modelRepositoryMock.Setup(x => x.Remove(It.IsAny<Model>()));
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _providerService.DeleteProviderAsync(providerId);

        // Assert
        result.Should().BeTrue();
        _modelRepositoryMock.Verify(x => x.Remove(It.IsAny<Model>()), Times.Exactly(2));
        _providerRepositoryMock.Verify(x => x.Remove(It.IsAny<Provider>()), Times.Once);
    }

    [Fact]
    public async Task DeleteProviderAsync_ShouldReturnFalse_WhenNotExists()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act
        var result = await _providerService.DeleteProviderAsync(providerId);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidateProviderAsync_ShouldReturnValidationResult()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var provider = new Provider { Id = providerId, Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.com" };
        var expectedResult = new ProviderValidationResult
        {
            IsValid = true,
            AvailableModels = new[] { "gpt-4", "gpt-3.5-turbo" },
            Latency = TimeSpan.FromMilliseconds(100)
        };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(provider);

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.ValidateConfigurationAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResult);

        _providerFactoryMock.Setup(x => x.CreateProvider(provider))
            .Returns(mockProvider.Object);

        // Act
        var result = await _providerService.ValidateProviderAsync(providerId);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.AvailableModels.Should().Contain("gpt-4");
    }

    [Fact]
    public async Task ValidateProviderAsync_ShouldReturnInvalid_WhenProviderNotFound()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act
        var result = await _providerService.ValidateProviderAsync(providerId);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("Provider not found");
    }

    [Fact]
    public async Task RefreshProviderModelsAsync_ShouldRefreshModelsFromProvider()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var provider = new Provider { Id = providerId, Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.com" };
        var existingModels = new List<Model>
        {
            new Model { Id = Guid.NewGuid(), ProviderId = providerId, ModelId = "gpt-3.5-turbo", IsEnabled = true }
        };
        var fetchedModels = new List<Model>
        {
            new Model { ModelId = "gpt-3.5-turbo", Name = "GPT-3.5 Turbo", Type = ModelType.Chat },
            new Model { ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat }
        };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(provider);

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.ListModelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(fetchedModels);

        _providerFactoryMock.Setup(x => x.CreateProvider(provider))
            .Returns(mockProvider.Object);

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingModels);

        _modelRepositoryMock.Setup(x => x.Update(It.IsAny<Model>()));
        _modelRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Model>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _providerService.RefreshProviderModelsAsync(providerId);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(m => m.ModelId == "gpt-3.5-turbo");
        result.Should().Contain(m => m.ModelId == "gpt-4");
    }

    [Fact]
    public async Task RefreshProviderModelsAsync_ShouldThrow_WhenProviderNotFound()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act & Assert
        await _providerService.Invoking(s => s.RefreshProviderModelsAsync(providerId))
            .Should().ThrowAsync<ArgumentException>()
            .WithMessage("Provider not found");
    }

    [Fact]
    public async Task GetProviderModelsAsync_ShouldReturnModels()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var models = new List<Model>
        {
            new Model { Id = Guid.NewGuid(), ProviderId = providerId, ModelId = "model1", Name = "Model 1" },
            new Model { Id = Guid.NewGuid(), ProviderId = providerId, ModelId = "model2", Name = "Model 2" }
        };

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(models);

        // Act
        var result = await _providerService.GetProviderModelsAsync(providerId);

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetProviderHealthAsync_ShouldReturnHealthStatus()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var provider = new Provider { Id = providerId, Name = "Test Provider", Type = ProviderType.OpenAI, BaseUrl = "https://api.com" };

        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(provider);

        var mockProvider = new Mock<IAIProvider>();
        mockProvider.Setup(x => x.IsHealthyAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _providerFactoryMock.Setup(x => x.CreateProvider(provider))
            .Returns(mockProvider.Object);

        // Act
        var result = await _providerService.GetProviderHealthAsync(providerId);

        // Assert
        result.Should().NotBeNull();
        result.ProviderId.Should().Be(providerId);
        result.ProviderName.Should().Be("Test Provider");
        result.IsHealthy.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task GetProviderHealthAsync_ShouldReturnUnhealthy_WhenProviderNotFound()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        _providerRepositoryMock.Setup(x => x.GetByIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Provider?)null);

        // Act
        var result = await _providerService.GetProviderHealthAsync(providerId);

        // Assert
        result.Should().NotBeNull();
        result.ProviderId.Should().Be(providerId);
        result.IsHealthy.Should().BeFalse();
        result.ErrorMessage.Should().Be("Provider not found");
    }
}