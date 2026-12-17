using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;
using OmniAI.Infrastructure.Repositories;

namespace OmniAI.UnitTests;

public class ProviderRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly ProviderRepository _repository;

    public ProviderRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new ProviderRepository(_context);
    }

    [Fact]
    public async Task GetByNameAsync_ShouldReturnProvider_WhenExists()
    {
        var provider = new Provider
        {
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com"
        };
        await _context.Providers.AddAsync(provider);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByNameAsync("Test Provider");

        result.Should().NotBeNull();
        result!.Name.Should().Be("Test Provider");
    }

    [Fact]
    public async Task GetByNameAsync_ShouldReturnNull_WhenNotExists()
    {
        var result = await _repository.GetByNameAsync("Non-existent");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetEnabledAsync_ShouldReturnOnlyEnabledProviders()
    {
        var enabled = new Provider { Name = "Enabled", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 10 };
        var disabled = new Provider { Name = "Disabled", Type = ProviderType.Gemini, BaseUrl = "https://api2.com", IsEnabled = false, Priority = 5 };
        
        await _context.Providers.AddRangeAsync(enabled, disabled);
        await _context.SaveChangesAsync();

        var result = await _repository.GetEnabledAsync();

        result.Should().HaveCount(1);
        result.First().Name.Should().Be("Enabled");
    }

    [Fact]
    public async Task GetEnabledAsync_ShouldOrderByPriorityDescending()
    {
        var p1 = new Provider { Name = "Low Priority", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 5 };
        var p2 = new Provider { Name = "High Priority", Type = ProviderType.Gemini, BaseUrl = "https://api2.com", IsEnabled = true, Priority = 10 };
        var p3 = new Provider { Name = "Medium Priority", Type = ProviderType.Anthropic, BaseUrl = "https://api3.com", IsEnabled = true, Priority = 7 };
        
        await _context.Providers.AddRangeAsync(p1, p2, p3);
        await _context.SaveChangesAsync();

        var result = await _repository.GetEnabledAsync();

        result.Should().HaveCount(3);
        result[0].Name.Should().Be("High Priority");
        result[1].Name.Should().Be("Medium Priority");
        result[2].Name.Should().Be("Low Priority");
    }

    [Fact]
    public async Task GetByTypeAsync_ShouldReturnProvidersOfType()
    {
        var openai1 = new Provider { Name = "OpenAI 1", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true };
        var openai2 = new Provider { Name = "OpenAI 2", Type = ProviderType.OpenAI, BaseUrl = "https://api2.com", IsEnabled = true };
        var gemini = new Provider { Name = "Gemini", Type = ProviderType.Gemini, BaseUrl = "https://api3.com", IsEnabled = true };
        
        await _context.Providers.AddRangeAsync(openai1, openai2, gemini);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByTypeAsync(ProviderType.OpenAI);

        result.Should().HaveCount(2);
        result.All(p => p.Type == ProviderType.OpenAI).Should().BeTrue();
    }
}

public class ModelRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly ModelRepository _repository;

    public ModelRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new ModelRepository(_context);
    }

    [Fact]
    public async Task GetByProviderIdAsync_ShouldReturnModelsForProvider()
    {
        var providerId = Guid.NewGuid();
        var otherProviderId = Guid.NewGuid();

        var models = new List<Model>
        {
            new Model { ProviderId = providerId, ModelId = "model-1", Name = "Model 1", Type = ModelType.Chat },
            new Model { ProviderId = providerId, ModelId = "model-2", Name = "Model 2", Type = ModelType.Chat },
            new Model { ProviderId = otherProviderId, ModelId = "model-3", Name = "Model 3", Type = ModelType.Embedding }
        };

        await _context.Models.AddRangeAsync(models);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByProviderIdAsync(providerId);

        result.Should().HaveCount(2);
        result.All(m => m.ProviderId == providerId).Should().BeTrue();
    }

    [Fact]
    public async Task GetByModelIdAsync_ShouldReturnModel_WhenExists()
    {
        var providerId = Guid.NewGuid();
        var model = new Model { ProviderId = providerId, ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat };
        
        await _context.Models.AddAsync(model);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByModelIdAsync("gpt-4");

        result.Should().NotBeNull();
        result!.ModelId.Should().Be("gpt-4");
    }

    [Fact]
    public async Task GetEnabledByProviderAsync_ShouldReturnOnlyEnabledModels()
    {
        var providerId = Guid.NewGuid();
        var models = new List<Model>
        {
            new Model { ProviderId = providerId, ModelId = "enabled-1", Name = "Enabled 1", Type = ModelType.Chat, IsEnabled = true },
            new Model { ProviderId = providerId, ModelId = "disabled-1", Name = "Disabled 1", Type = ModelType.Chat, IsEnabled = false },
            new Model { ProviderId = providerId, ModelId = "enabled-2", Name = "Enabled 2", Type = ModelType.Chat, IsEnabled = true }
        };

        await _context.Models.AddRangeAsync(models);
        await _context.SaveChangesAsync();

        var result = await _repository.GetEnabledByProviderAsync(providerId);

        result.Should().HaveCount(2);
        result.All(m => m.IsEnabled).Should().BeTrue();
    }

    [Fact]
    public async Task GetDefaultModelAsync_ShouldReturnDefaultModel_WhenExists()
    {
        var providerId = Guid.NewGuid();
        var models = new List<Model>
        {
            new Model { ProviderId = providerId, ModelId = "model-1", Name = "Model 1", Type = ModelType.Chat, IsDefault = false },
            new Model { ProviderId = providerId, ModelId = "model-2", Name = "Model 2", Type = ModelType.Chat, IsDefault = true }
        };

        await _context.Models.AddRangeAsync(models);
        await _context.SaveChangesAsync();

        var result = await _repository.GetDefaultModelAsync(providerId);

        result.Should().NotBeNull();
        result!.IsDefault.Should().BeTrue();
        result.ModelId.Should().Be("model-2");
    }

    [Fact]
    public async Task GetDefaultModelAsync_ShouldReturnFirstEnabled_WhenNoDefault()
    {
        var providerId = Guid.NewGuid();
        var models = new List<Model>
        {
            new Model { ProviderId = providerId, ModelId = "model-1", Name = "Model 1", Type = ModelType.Chat, IsEnabled = true, IsDefault = false },
            new Model { ProviderId = providerId, ModelId = "model-2", Name = "Model 2", Type = ModelType.Chat, IsEnabled = true, IsDefault = false }
        };

        await _context.Models.AddRangeAsync(models);
        await _context.SaveChangesAsync();

        var result = await _repository.GetDefaultModelAsync(providerId);

        result.Should().NotBeNull();
        result!.ModelId.Should().Be("model-1");
    }
}

public class ApiKeyRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly ApiKeyRepository _repository;

    public ApiKeyRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new ApiKeyRepository(_context);
    }

    [Fact]
    public async Task GetByKeyHashAsync_ShouldReturnApiKey_WhenExists()
    {
        var apiKey = new ApiKey
        {
            Name = "Test Key",
            KeyHash = "hashed-key-123",
            EncryptedKey = "encrypted",
            RateLimit = 100,
            IsActive = true
        };
        await _context.ApiKeys.AddAsync(apiKey);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByKeyHashAsync("hashed-key-123");

        result.Should().NotBeNull();
        result!.KeyHash.Should().Be("hashed-key-123");
    }

    [Fact]
    public async Task GetByKeyHashAsync_ShouldReturnNull_WhenNotExists()
    {
        var result = await _repository.GetByKeyHashAsync("non-existent-hash");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetActiveKeysAsync_ShouldReturnOnlyActiveKeys()
    {
        var keys = new List<ApiKey>
        {
            new ApiKey { Name = "Active 1", KeyHash = "hash1", EncryptedKey = "enc1", RateLimit = 100, IsActive = true },
            new ApiKey { Name = "Inactive", KeyHash = "hash2", EncryptedKey = "enc2", RateLimit = 100, IsActive = false },
            new ApiKey { Name = "Active 2", KeyHash = "hash3", EncryptedKey = "enc3", RateLimit = 100, IsActive = true }
        };

        await _context.ApiKeys.AddRangeAsync(keys);
        await _context.SaveChangesAsync();

        var result = await _repository.GetActiveKeysAsync();

        result.Should().HaveCount(2);
        result.All(k => k.IsActive).Should().BeTrue();
    }
}

public class RoutingRuleRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly RoutingRuleRepository _repository;

    public RoutingRuleRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new RoutingRuleRepository(_context);
    }

    [Fact]
    public async Task GetEnabledAsync_ShouldReturnOnlyEnabledRules()
    {
        var rules = new List<RoutingRule>
        {
            new RoutingRule { Name = "Enabled Rule", Strategy = RoutingStrategy.Priority, Priority = 100, IsEnabled = true, ModelTypeFilter = "gpt-4*" },
            new RoutingRule { Name = "Disabled Rule", Strategy = RoutingStrategy.Weighted, Priority = 50, IsEnabled = false, ModelTypeFilter = "gpt-3.5*" },
            new RoutingRule { Name = "Another Enabled", Strategy = RoutingStrategy.RoundRobin, Priority = 75, IsEnabled = true, ModelTypeFilter = "*" }
        };

        await _context.RoutingRules.AddRangeAsync(rules);
        await _context.SaveChangesAsync();

        var result = await _repository.GetEnabledAsync();

        result.Should().HaveCount(2);
        result.All(r => r.IsEnabled).Should().BeTrue();
    }

    [Fact]
    public async Task GetEnabledAsync_ShouldOrderByPriorityDescending()
    {
        var rules = new List<RoutingRule>
        {
            new RoutingRule { Name = "Low", Strategy = RoutingStrategy.Priority, Priority = 10, IsEnabled = true, ModelTypeFilter = "*" },
            new RoutingRule { Name = "High", Strategy = RoutingStrategy.Priority, Priority = 100, IsEnabled = true, ModelTypeFilter = "*" },
            new RoutingRule { Name = "Medium", Strategy = RoutingStrategy.Priority, Priority = 50, IsEnabled = true, ModelTypeFilter = "*" }
        };

        await _context.RoutingRules.AddRangeAsync(rules);
        await _context.SaveChangesAsync();

        var result = await _repository.GetEnabledAsync();

        result.Should().HaveCount(3);
        result[0].Name.Should().Be("High");
        result[1].Name.Should().Be("Medium");
        result[2].Name.Should().Be("Low");
    }
}

public class RequestLogRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly RequestLogRepository _repository;

    public RequestLogRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new RequestLogRepository(_context);
    }

    [Fact]
    public async Task GetByApiKeyIdAsync_ShouldReturnLogsForApiKey()
    {
        var apiKeyId = Guid.NewGuid();
        var otherApiKeyId = Guid.NewGuid();

        var logs = new List<RequestLog>
        {
            new RequestLog { ApiKeyId = apiKeyId, RequestId = "req-1", Model = "gpt-4", StatusCode = 200, LatencyMs = 100 },
            new RequestLog { ApiKeyId = apiKeyId, RequestId = "req-2", Model = "gpt-3.5-turbo", StatusCode = 200, LatencyMs = 150 },
            new RequestLog { ApiKeyId = otherApiKeyId, RequestId = "req-3", Model = "gpt-4", StatusCode = 200, LatencyMs = 200 }
        };

        await _context.RequestLogs.AddRangeAsync(logs);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByApiKeyIdAsync(apiKeyId);

        result.Should().HaveCount(2);
        result.All(l => l.ApiKeyId == apiKeyId).Should().BeTrue();
    }

    [Fact]
    public async Task GetByDateRangeAsync_ShouldReturnLogsInRange()
    {
        var now = DateTime.UtcNow;
        var logs = new List<RequestLog>
        {
            new RequestLog { RequestId = "req-1", Model = "gpt-4", StatusCode = 200, LatencyMs = 100, Timestamp = now.AddHours(-2) },
            new RequestLog { RequestId = "req-2", Model = "gpt-4", StatusCode = 200, LatencyMs = 150, Timestamp = now.AddHours(-1) },
            new RequestLog { RequestId = "req-3", Model = "gpt-4", StatusCode = 200, LatencyMs = 200, Timestamp = now.AddMinutes(-30) }
        };

        await _context.RequestLogs.AddRangeAsync(logs);
        await _context.SaveChangesAsync();

        var result = await _repository.GetByDateRangeAsync(now.AddHours(-3), now.AddHours(-0.5));

        result.Should().HaveCount(2);
        result.All(l => l.Timestamp >= now.AddHours(-3) && l.Timestamp <= now.AddHours(-0.5)).Should().BeTrue();
    }

    [Fact]
    public async Task GetStatsAsync_ShouldReturnAggregatedStats()
    {
        var apiKeyId = Guid.NewGuid();
        var logs = new List<RequestLog>
        {
            new RequestLog { ApiKeyId = apiKeyId, RequestId = "req-1", Model = "gpt-4", StatusCode = 200, LatencyMs = 100, PromptTokens = 10, CompletionTokens = 20, TotalTokens = 30 },
            new RequestLog { ApiKeyId = apiKeyId, RequestId = "req-2", Model = "gpt-4", StatusCode = 200, LatencyMs = 200, PromptTokens = 15, CompletionTokens = 25, TotalTokens = 40 },
            new RequestLog { ApiKeyId = apiKeyId, RequestId = "req-3", Model = "gpt-4", StatusCode = 500, LatencyMs = 500, PromptTokens = 5, CompletionTokens = 0, TotalTokens = 5 }
        };

        await _context.RequestLogs.AddRangeAsync(logs);
        await _context.SaveChangesAsync();

        var result = await _repository.GetStatsAsync(apiKeyId);

        result.Should().NotBeNull();
        result.TotalRequests.Should().Be(3);
        result.SuccessfulRequests.Should().Be(2);
        result.FailedRequests.Should().Be(1);
        result.AverageLatencyMs.Should().BeApproximately(266.67, 1);
        result.TotalTokens.Should().Be(75);
    }
}

public class SettingsRepositoryTests
{
    private readonly OmniAIDbContext _context;
    private readonly SettingsRepository _repository;

    public SettingsRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new OmniAIDbContext(options);
        _repository = new SettingsRepository(_context);
    }

    [Fact]
    public async Task GetAsync_ShouldReturnSettings_WhenExists()
    {
        var settings = new Settings { Key = "test-setting", Value = "test-value", Description = "Test" };
        await _context.Settings.AddAsync(settings);
        await _context.SaveChangesAsync();

        var result = await _repository.GetAsync("test-setting");

        result.Should().NotBeNull();
        result!.Value.Should().Be("test-value");
    }

    [Fact]
    public async Task GetAsync_ShouldReturnNull_WhenNotExists()
    {
        var result = await _repository.GetAsync("non-existent");

        result.Should().BeNull();
    }

    [Fact]
    public async Task SetAsync_ShouldCreateNew_WhenNotExists()
    {
        await _repository.SetAsync("new-setting", "new-value", "New setting");

        var result = await _context.Settings.FindAsync("new-setting");
        result.Should().NotBeNull();
        result!.Value.Should().Be("new-value");
    }

    [Fact]
    public async Task SetAsync_ShouldUpdateExisting_WhenExists()
    {
        var settings = new Settings { Key = "existing", Value = "old-value", Description = "Old" };
        await _context.Settings.AddAsync(settings);
        await _context.SaveChangesAsync();

        await _repository.SetAsync("existing", "new-value", "Updated");

        var result = await _context.Settings.FindAsync("existing");
        result.Should().NotBeNull();
        result!.Value.Should().Be("new-value");
        result.Description.Should().Be("Updated");
    }
}