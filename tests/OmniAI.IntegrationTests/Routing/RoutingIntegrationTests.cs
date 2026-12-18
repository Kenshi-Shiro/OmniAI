using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using FluentAssertions;
using OmniAI.Application.Services;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Core.Enums;
using OmniAI.Infrastructure.Data;
using OmniAI.Infrastructure.Repositories;
using OmniAI.Providers.Providers;

// Use namespace aliases to resolve ambiguity
using IRoutingService = OmniAI.Core.Interfaces.IRoutingService;
using IProviderService = OmniAI.Core.Interfaces.IProviderService;

namespace OmniAI.IntegrationTests.Routing;

public class RoutingIntegrationTests : IClassFixture<RoutingTestFixture>
{
    private readonly RoutingTestFixture _fixture;
    private readonly OmniAIDbContext _context;
    private readonly IRoutingService _routingService;
    private readonly IProviderService _providerService;
    private readonly IModelRepository _modelRepository;

    public RoutingIntegrationTests(RoutingTestFixture fixture)
    {
        _fixture = fixture;
        _context = fixture.CreateContext();
        _routingService = fixture.CreateRoutingService(_context);
        _providerService = fixture.CreateProviderService(_context);
        _modelRepository = new ModelRepository(_context);
    }

    [Fact]
    public async Task RouteAsync_ShouldMatchRule_WhenModelFilterMatches()
    {
        // Setup: Provider with models and a routing rule
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com");
        var gpt4 = await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        var gpt35 = await _fixture.CreateTestModel(_context, provider.Id, "gpt-3.5-turbo", "GPT-3.5 Turbo", ModelType.Chat, false);

        var rule = new RoutingRule
        {
            Name = "GPT-4 Priority Rule",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            IsEnabled = true,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = gpt4.Id
        };
        _context.RoutingRules.Add(rule);
        await _context.SaveChangesAsync();

        // Act: Route request for gpt-4
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.ProviderId.Should().Be(provider.Id);
        result.ModelId.Should().Be("gpt-4");
        result.MatchedRuleId.Should().Be(rule.Id);
        result.Strategy.Should().Be(RoutingStrategy.Priority);
    }

    [Fact]
    public async Task RouteAsync_ShouldNotMatchRule_WhenModelFilterDoesNotMatch()
    {
        // Setup
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com");
        var gpt4 = await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        var rule = new RoutingRule
        {
            Name = "GPT-4 Only Rule",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            IsEnabled = true,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = gpt4.Id
        };
        _context.RoutingRules.Add(rule);
        await _context.SaveChangesAsync();

        // Act: Route request for gpt-3.5-turbo (doesn't match gpt-4*)
        var request = new RoutingRequest { Model = "gpt-3.5-turbo" };
        var result = await _routingService.RouteAsync(request);

        // Assert: Should fall back to default strategy
        result.Success.Should().BeTrue();
        result.MatchedRuleId.Should().BeNull();
    }

    [Fact]
    public async Task RouteAsync_ShouldUseDefaultStrategy_WhenNoRulesMatch()
    {
        // Setup: Two providers with same model
        var provider1 = await _fixture.CreateTestProvider(_context, "Provider 1", ProviderType.OpenAI, "https://api1.com", priority: 5);
        var provider2 = await _fixture.CreateTestProvider(_context, "Provider 2", ProviderType.OpenAI, "https://api2.com", priority: 10);

        await _fixture.CreateTestModel(_context, provider1.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, provider2.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        // No routing rules

        // Act
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteAsync(request);

        // Assert: Should use default strategy (priority-based)
        result.Success.Should().BeTrue();
        result.ProviderId.Should().Be(provider2.Id); // Higher priority
        result.ModelId.Should().Be("gpt-4");
        result.MatchedRuleId.Should().BeNull();
    }

    [Fact]
    public async Task RouteAsync_ShouldReturnError_WhenNoProviderSupportsModel()
    {
        // Setup: Provider with gpt-4 only
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com");
        await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        // Act: Request unsupported model
        var request = new RoutingRequest { Model = "claude-3-opus" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("No provider supports model");
    }

    [Fact]
    public async Task RouteAsync_ShouldReturnError_WhenNoEnabledProviders()
    {
        // Setup: Disabled provider
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com", isEnabled: false);
        await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        // Act
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No enabled providers available");
    }

    [Fact]
    public async Task RouteWithFallbackAsync_ShouldIncludeFallbackProviders()
    {
        // Setup: Multiple providers with same model
        var primary = await _fixture.CreateTestProvider(_context, "Primary", ProviderType.OpenAI, "https://api1.com", priority: 10, weight: 2.0);
        var fallback1 = await _fixture.CreateTestProvider(_context, "Fallback 1", ProviderType.OpenAI, "https://api2.com", priority: 5, weight: 1.5);
        var fallback2 = await _fixture.CreateTestProvider(_context, "Fallback 2", ProviderType.OpenAI, "https://api3.com", priority: 5, weight: 1.0);

        await _fixture.CreateTestModel(_context, primary.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, fallback1.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, fallback2.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        // Act
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteWithFallbackAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.FallbackProviders.Should().HaveCount(2);
        result.FallbackProviders.Should().Contain(fallback1.Id);
        result.FallbackProviders.Should().Contain(fallback2.Id);
        result.FallbackProviders.Should().NotContain(primary.Id);
    }

    [Fact]
    public async Task RouteWithFallbackAsync_ShouldOrderFallbacksByPriorityAndWeight()
    {
        // Setup: Multiple providers with different priorities/weights
        var primary = await _fixture.CreateTestProvider(_context, "Primary", ProviderType.OpenAI, "https://api1.com", priority: 10, weight: 2.0);
        var highPriority = await _fixture.CreateTestProvider(_context, "High Priority", ProviderType.OpenAI, "https://api2.com", priority: 10, weight: 1.0);
        var lowPriorityHighWeight = await _fixture.CreateTestProvider(_context, "Low Priority High Weight", ProviderType.OpenAI, "https://api3.com", priority: 5, weight: 3.0);
        var lowPriorityLowWeight = await _fixture.CreateTestProvider(_context, "Low Priority Low Weight", ProviderType.OpenAI, "https://api4.com", priority: 5, weight: 1.0);

        await _fixture.CreateTestModel(_context, primary.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, highPriority.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, lowPriorityHighWeight.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, lowPriorityLowWeight.Id, "gpt-4", "GPT-4", ModelType.Chat, true);

        // Act
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteWithFallbackAsync(request);

        // Assert: Fallbacks ordered by priority desc, then weight desc
        result.FallbackProviders.Should().HaveCount(3);
        result.FallbackProviders[0].Should().Be(highPriority.Id);       // Priority 10, Weight 1.0
        result.FallbackProviders[1].Should().Be(lowPriorityHighWeight.Id); // Priority 5, Weight 3.0
        result.FallbackProviders[2].Should().Be(lowPriorityLowWeight.Id);  // Priority 5, Weight 1.0
    }

    [Fact]
    public async Task RouteAsync_WithMultipleProviders_ShouldSelectBestMatch()
    {
        // Setup: Multiple providers with different capabilities
        var openai = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com", priority: 10);
        var anthropic = await _fixture.CreateTestProvider(_context, "Anthropic", ProviderType.Anthropic, "https://api.anthropic.com", priority: 5);

        await _fixture.CreateTestModel(_context, openai.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        await _fixture.CreateTestModel(_context, anthropic.Id, "claude-3-opus", "Claude 3 Opus", ModelType.Chat, true);

        // Act: Request gpt-4
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.ProviderId.Should().Be(openai.Id);
        result.ModelId.Should().Be("gpt-4");
    }

    [Fact]
    public async Task RouteAsync_WithDisabledModel_ShouldNotSelectIt()
    {
        // Setup: Provider with one enabled and one disabled model
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com");
        var enabledModel = await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        var disabledModel = await _fixture.CreateTestModel(_context, provider.Id, "gpt-3.5-turbo", "GPT-3.5 Turbo", ModelType.Chat, false);

        // Act: Request disabled model
        var request = new RoutingRequest { Model = "gpt-3.5-turbo" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("No provider supports model");
    }

    [Fact]
    public async Task RouteAsync_WithMultipleRules_ShouldMatchHighestPriority()
    {
        // Setup: Provider with models
        var provider = await _fixture.CreateTestProvider(_context, "OpenAI", ProviderType.OpenAI, "https://api.openai.com");
        var gpt4 = await _fixture.CreateTestModel(_context, provider.Id, "gpt-4", "GPT-4", ModelType.Chat, true);
        var gpt35 = await _fixture.CreateTestModel(_context, provider.Id, "gpt-3.5-turbo", "GPT-3.5 Turbo", ModelType.Chat, false);

        // Two rules: one specific (higher priority), one generic (lower priority)
        var specificRule = new RoutingRule
        {
            Name = "GPT-4 Specific",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            IsEnabled = true,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = gpt4.Id
        };
        var genericRule = new RoutingRule
        {
            Name = "Generic Fallback",
            Strategy = RoutingStrategy.Priority,
            Priority = 10,
            IsEnabled = true,
            ModelTypeFilter = "*",
            TargetProviderId = provider.Id
        };
        _context.RoutingRules.AddRange(specificRule, genericRule);
        await _context.SaveChangesAsync();

        // Act: Request gpt-4 (should match specific rule)
        var request = new RoutingRequest { Model = "gpt-4" };
        var result = await _routingService.RouteAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.MatchedRuleId.Should().Be(specificRule.Id);
    }
}

public class RoutingTestFixture : IDisposable
{
    private readonly string _databaseName;
    private readonly DbContextOptions<OmniAIDbContext> _options;

    public RoutingTestFixture()
    {
        _databaseName = $"OmniAI_Routing_Test_{Guid.NewGuid()}";
        _options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .Options;

        using var context = new OmniAIDbContext(_options);
        context.Database.EnsureCreated();
    }

    public OmniAIDbContext CreateContext()
    {
        return new OmniAIDbContext(_options);
    }

    public IRoutingService CreateRoutingService(OmniAIDbContext context)
    {
        var providerRepo = new ProviderRepository(context);
        var modelRepo = new ModelRepository(context);
        var ruleRepo = new RoutingRuleRepository(context);
        var providerFactory = new ProviderFactory(
            new Microsoft.Extensions.DependencyInjection.ServiceCollection()
                .AddSingleton<IHttpClientFactory>(new MockHttpClientFactory())
                .AddSingleton<ICryptoService>(new OmniAI.Infrastructure.Security.CryptoService())
                .BuildServiceProvider());

        return new RoutingService(providerRepo, modelRepo, ruleRepo, providerFactory);
    }

    public IProviderService CreateProviderService(OmniAIDbContext context)
    {
        var providerRepo = new ProviderRepository(context);
        var modelRepo = new ModelRepository(context);
        var providerFactory = new ProviderFactory(
            new Microsoft.Extensions.DependencyInjection.ServiceCollection()
                .AddSingleton<IHttpClientFactory>(new MockHttpClientFactory())
                .AddSingleton<ICryptoService>(new OmniAI.Infrastructure.Security.CryptoService())
                .BuildServiceProvider());
        
        // Mock UnitOfWork for testing
        var unitOfWorkMock = new Moq.Mock<OmniAI.Core.Interfaces.IUnitOfWork>();
        unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        return new ProviderService(providerRepo, modelRepo, providerFactory, unitOfWorkMock.Object);
    }

    public async Task<Provider> CreateTestProvider(
        OmniAIDbContext context, 
        string name, 
        ProviderType type, 
        string baseUrl, 
        bool isEnabled = true, 
        int priority = 10,
        double weight = 1.0)
    {
        var provider = new Provider
        {
            Name = name,
            Type = type,
            BaseUrl = baseUrl,
            IsEnabled = isEnabled,
            Priority = priority,
            Weight = weight
        };
        context.Providers.Add(provider);
        await context.SaveChangesAsync();
        return provider;
    }

    public async Task<Model> CreateTestModel(
        OmniAIDbContext context,
        Guid providerId,
        string modelId,
        string name,
        ModelType type,
        bool isDefault = false,
        bool isEnabled = true)
    {
        var model = new Model
        {
            ProviderId = providerId,
            ModelId = modelId,
            Name = name,
            Type = type,
            ContextWindow = 8192,
            MaxOutputTokens = 4096,
            SupportsStreaming = true,
            SupportsFunctions = true,
            IsEnabled = isEnabled,
            IsDefault = isDefault
        };
        context.Models.Add(model);
        await context.SaveChangesAsync();
        return model;
    }

    public void Dispose()
    {
        using var context = new OmniAIDbContext(_options);
        context.Database.EnsureDeleted();
    }
}

// Mock HttpClientFactory for testing
public class MockHttpClientFactory : IHttpClientFactory
{
    public HttpClient CreateClient(string name)
    {
        return new HttpClient(new MockHttpMessageHandler());
    }
}

public class MockHttpMessageHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent("{}")
        });
    }
}