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

public class RoutingServiceTests
{
    private readonly Mock<IProviderRepository> _providerRepositoryMock;
    private readonly Mock<IModelRepository> _modelRepositoryMock;
    private readonly Mock<IRoutingRuleRepository> _routingRuleRepositoryMock;
    private readonly Mock<IProviderFactory> _providerFactoryMock;
    private readonly RoutingService _routingService;

    public RoutingServiceTests()
    {
        _providerRepositoryMock = new Mock<IProviderRepository>();
        _modelRepositoryMock = new Mock<IModelRepository>();
        _routingRuleRepositoryMock = new Mock<IRoutingRuleRepository>();
        _providerFactoryMock = new Mock<IProviderFactory>();

        _routingService = new RoutingService(
            _providerRepositoryMock.Object,
            _modelRepositoryMock.Object,
            _routingRuleRepositoryMock.Object,
            _providerFactoryMock.Object);
    }

    [Fact]
    public async Task RouteAsync_ShouldReturnError_WhenNoEnabledProviders()
    {
        // Arrange
        var request = new RoutingRequest { Model = "gpt-4" };
        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Provider>());

        // Act
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No enabled providers available");
    }

    [Fact]
    public async Task RouteAsync_ShouldMatchRoutingRule_WhenRuleMatches()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        var modelId = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "gpt-4" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = providerId, Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com", IsEnabled = true, Priority = 10 }
        };

        var rules = new List<RoutingRule>
        {
            new RoutingRule
            {
                Id = Guid.NewGuid(),
                Name = "GPT-4 Rule",
                Strategy = RoutingStrategy.Priority,
                Priority = 100,
                IsEnabled = true,
                ModelTypeFilter = "gpt-4*",
                TargetProviderId = providerId,
                TargetModelId = modelId
            }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rules);

        // Act
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.ProviderId.Should().Be(providerId);
        result.ModelId.Should().Be(modelId.ToString());
        result.Strategy.Should().Be(RoutingStrategy.Priority);
        result.MatchedRuleId.Should().Be(rules[0].Id);
    }

    [Fact]
    public async Task RouteAsync_ShouldNotMatchRule_WhenModelFilterDoesNotMatch()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "gpt-3.5-turbo" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = providerId, Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com", IsEnabled = true }
        };

        var rules = new List<RoutingRule>
        {
            new RoutingRule
            {
                Id = Guid.NewGuid(),
                Name = "GPT-4 Only Rule",
                Strategy = RoutingStrategy.Priority,
                Priority = 100,
                IsEnabled = true,
                ModelTypeFilter = "gpt-4*", // Only matches gpt-4 models
                TargetProviderId = providerId
            }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rules);

        // Act
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue(); // Falls back to default strategy
        result.MatchedRuleId.Should().BeNull();
    }

    [Fact]
    public async Task RouteAsync_ShouldUseDefaultStrategy_WhenNoRulesMatch()
    {
        // Arrange
        var providerId1 = Guid.NewGuid();
        var providerId2 = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "gpt-4" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = providerId1, Name = "Provider 1", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 5, Weight = 1.0 },
            new Provider { Id = providerId2, Name = "Provider 2", Type = ProviderType.OpenAI, BaseUrl = "https://api2.com", IsEnabled = true, Priority = 10, Weight = 2.0 }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoutingRule>());

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = providerId1, ModelId = "gpt-4", IsEnabled = true } });
        
        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = providerId2, ModelId = "gpt-4", IsEnabled = true } });

        // Act
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.ProviderId.Should().BeOneOf(providerId1, providerId2);
        result.ModelId.Should().Be("gpt-4");
    }

    [Fact]
    public async Task RouteAsync_ShouldReturnError_WhenNoProviderSupportsModel()
    {
        // Arrange
        var providerId = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "unsupported-model" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = providerId, Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com", IsEnabled = true }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoutingRule>());

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = providerId, ModelId = "gpt-4", IsEnabled = true } });

        // Act
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("No provider supports model");
    }

    [Fact]
    public async Task RouteWithFallbackAsync_ShouldIncludeFallbackProviders()
    {
        // Arrange
        var primaryProviderId = Guid.NewGuid();
        var fallbackProviderId1 = Guid.NewGuid();
        var fallbackProviderId2 = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "gpt-4" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = primaryProviderId, Name = "Primary", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 10, Weight = 2.0 },
            new Provider { Id = fallbackProviderId1, Name = "Fallback 1", Type = ProviderType.OpenAI, BaseUrl = "https://api2.com", IsEnabled = true, Priority = 5, Weight = 1.5 },
            new Provider { Id = fallbackProviderId2, Name = "Fallback 2", Type = ProviderType.OpenAI, BaseUrl = "https://api3.com", IsEnabled = true, Priority = 5, Weight = 1.0 }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoutingRule>());

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = It.IsAny<Guid>(), ModelId = "gpt-4", IsEnabled = true } });

        // Act
        var result = await _routingService.RouteWithFallbackAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.FallbackProviders.Should().HaveCount(2);
        result.FallbackProviders.Should().Contain(fallbackProviderId1);
        result.FallbackProviders.Should().Contain(fallbackProviderId2);
        result.FallbackProviders.Should().NotContain(primaryProviderId);
    }

    [Fact]
    public async Task RouteWithFallbackAsync_ShouldOrderFallbacksByPriorityAndWeight()
    {
        // Arrange
        var primaryProviderId = Guid.NewGuid();
        var fallbackProviderId1 = Guid.NewGuid();
        var fallbackProviderId2 = Guid.NewGuid();
        var fallbackProviderId3 = Guid.NewGuid();
        
        var request = new RoutingRequest { Model = "gpt-4" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = primaryProviderId, Name = "Primary", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 10, Weight = 2.0 },
            new Provider { Id = fallbackProviderId1, Name = "High Priority", Type = ProviderType.OpenAI, BaseUrl = "https://api2.com", IsEnabled = true, Priority = 10, Weight = 1.0 },
            new Provider { Id = fallbackProviderId2, Name = "Low Priority High Weight", Type = ProviderType.OpenAI, BaseUrl = "https://api3.com", IsEnabled = true, Priority = 5, Weight = 3.0 },
            new Provider { Id = fallbackProviderId3, Name = "Low Priority Low Weight", Type = ProviderType.OpenAI, BaseUrl = "https://api4.com", IsEnabled = true, Priority = 5, Weight = 1.0 }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoutingRule>());

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = It.IsAny<Guid>(), ModelId = "gpt-4", IsEnabled = true } });

        // Act
        var result = await _routingService.RouteWithFallbackAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.FallbackProviders.Should().HaveCount(3);
        // Should be ordered by priority desc, then weight desc
        result.FallbackProviders[0].Should().Be(fallbackProviderId1); // Priority 10
        result.FallbackProviders[1].Should().Be(fallbackProviderId2); // Priority 5, Weight 3.0
        result.FallbackProviders[2].Should().Be(fallbackProviderId3); // Priority 5, Weight 1.0
    }

    [Fact]
    public void MatchesPattern_ShouldReturnTrue_ForWildcard()
    {
        // Test via reflection or public method
        // Since MatchesPattern is private, we test through the public API
        var request = new RoutingRequest { Model = "any-model" };
        
        var providers = new List<Provider>
        {
            new Provider { Id = Guid.NewGuid(), Name = "Test", Type = ProviderType.OpenAI, BaseUrl = "https://api.com", IsEnabled = true }
        };

        var rules = new List<RoutingRule>
        {
            new RoutingRule
            {
                Id = Guid.NewGuid(),
                Name = "Wildcard Rule",
                Strategy = RoutingStrategy.Priority,
                Priority = 100,
                IsEnabled = true,
                ModelTypeFilter = "*",
                TargetProviderId = providers[0].Id
            }
        };

        _providerRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(providers);

        _routingRuleRepositoryMock.Setup(x => x.GetEnabledAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rules);

        _modelRepositoryMock.Setup(x => x.GetByProviderIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Model> { new Model { ProviderId = It.IsAny<Guid>(), ModelId = "any-model", IsEnabled = true } });

        // Act
        var result = _routingService.RouteAsync(request).Result;

        // Assert
        result.Success.Should().BeTrue();
        result.MatchedRuleId.Should().Be(rules[0].Id);
    }
}