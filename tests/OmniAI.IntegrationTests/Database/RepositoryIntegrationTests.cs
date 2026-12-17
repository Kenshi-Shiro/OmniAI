using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using FluentAssertions;
using OmniAI.Infrastructure.Data;
using OmniAI.Infrastructure.Repositories;
using OmniAI.Core.Models;
using OmniAI.Core.Enums;

namespace OmniAI.IntegrationTests.Database;

public class RepositoryIntegrationTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;
    private readonly OmniAIDbContext _context;

    public RepositoryIntegrationTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        _context = _fixture.CreateContext();
    }

    [Fact]
    public async Task ProviderRepository_FullCrud_ShouldWork()
    {
        var repo = new ProviderRepository(_context);

        // Create
        var provider = new Provider
        {
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com",
            IsEnabled = true,
            Priority = 10,
            Weight = 1.5
        };
        await repo.AddAsync(provider);
        await _context.SaveChangesAsync();

        provider.Id.Should().NotBeEmpty();

        // Read
        var retrieved = await repo.GetByIdAsync(provider.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("Test Provider");
        retrieved.Type.Should().Be(ProviderType.OpenAI);

        // Update
        retrieved.BaseUrl = "https://api.updated.com";
        retrieved.Priority = 20;
        repo.Update(retrieved);
        await _context.SaveChangesAsync();

        var updated = await repo.GetByIdAsync(provider.Id);
        updated!.BaseUrl.Should().Be("https://api.updated.com");
        updated.Priority.Should().Be(20);

        // Delete
        repo.Remove(updated);
        await _context.SaveChangesAsync();

        var deleted = await repo.GetByIdAsync(provider.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task ModelRepository_FullCrud_ShouldWork()
    {
        var providerRepo = new ProviderRepository(_context);
        var modelRepo = new ModelRepository(_context);

        // Create provider first
        var provider = new Provider
        {
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com",
            IsEnabled = true
        };
        await providerRepo.AddAsync(provider);
        await _context.SaveChangesAsync();

        // Create model
        var model = new Model
        {
            ProviderId = provider.Id,
            ModelId = "gpt-4",
            Name = "GPT-4",
            Type = ModelType.Chat,
            ContextWindow = 8192,
            MaxOutputTokens = 4096,
            SupportsStreaming = true,
            SupportsFunctions = true,
            IsEnabled = true,
            IsDefault = true
        };
        await modelRepo.AddAsync(model);
        await _context.SaveChangesAsync();

        model.Id.Should().NotBeEmpty();

        // Read
        var retrieved = await modelRepo.GetByIdAsync(model.Id);
        retrieved.Should().NotBeNull();
        retrieved!.ModelId.Should().Be("gpt-4");
        retrieved.ProviderId.Should().Be(provider.Id);

        // Update
        retrieved.MaxOutputTokens = 8192;
        modelRepo.Update(retrieved);
        await _context.SaveChangesAsync();

        var updated = await modelRepo.GetByIdAsync(model.Id);
        updated!.MaxOutputTokens.Should().Be(8192);

        // Test GetByProviderId
        var models = await modelRepo.GetByProviderIdAsync(provider.Id);
        models.Should().HaveCount(1);

        // Test GetDefaultModel
        var defaultModel = await modelRepo.GetDefaultModelAsync(provider.Id);
        defaultModel.Should().NotBeNull();
        defaultModel!.IsDefault.Should().BeTrue();

        // Delete
        modelRepo.Remove(updated);
        await _context.SaveChangesAsync();

        var deleted = await modelRepo.GetByIdAsync(model.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task ApiKeyRepository_FullCrud_ShouldWork()
    {
        var repo = new ApiKeyRepository(_context);

        // Create
        var apiKey = new ApiKey
        {
            Name = "Test Key",
            KeyHash = "test-hash-123",
            EncryptedKey = "encrypted-key",
            RateLimit = 1000,
            IsActive = true
        };
        await repo.AddAsync(apiKey);
        await _context.SaveChangesAsync();

        apiKey.Id.Should().NotBeEmpty();

        // Read
        var retrieved = await repo.GetByIdAsync(apiKey.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("Test Key");

        // Test GetByKeyHash
        var byHash = await repo.GetByKeyHashAsync("test-hash-123");
        byHash.Should().NotBeNull();
        byHash!.Id.Should().Be(apiKey.Id);

        // Test GetActiveKeys
        var activeKeys = await repo.GetActiveKeysAsync();
        activeKeys.Should().Contain(k => k.Id == apiKey.Id);

        // Update
        retrieved.RateLimit = 2000;
        retrieved.IsActive = false;
        repo.Update(retrieved);
        await _context.SaveChangesAsync();

        var updated = await repo.GetByIdAsync(apiKey.Id);
        updated!.RateLimit.Should().Be(2000);
        updated.IsActive.Should().BeFalse();

        // Delete
        repo.Remove(updated);
        await _context.SaveChangesAsync();

        var deleted = await repo.GetByIdAsync(apiKey.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task RoutingRuleRepository_FullCrud_ShouldWork()
    {
        var providerRepo = new ProviderRepository(_context);
        var modelRepo = new ModelRepository(_context);
        var ruleRepo = new RoutingRuleRepository(_context);

        // Create provider and model
        var provider = new Provider
        {
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com",
            IsEnabled = true
        };
        await providerRepo.AddAsync(provider);
        await _context.SaveChangesAsync();

        var model = new Model
        {
            ProviderId = provider.Id,
            ModelId = "gpt-4",
            Name = "GPT-4",
            Type = ModelType.Chat,
            IsEnabled = true
        };
        await modelRepo.AddAsync(model);
        await _context.SaveChangesAsync();

        // Create rule
        var rule = new RoutingRule
        {
            Name = "GPT-4 Rule",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            IsEnabled = true,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = model.Id
        };
        await ruleRepo.AddAsync(rule);
        await _context.SaveChangesAsync();

        rule.Id.Should().NotBeEmpty();

        // Read
        var retrieved = await ruleRepo.GetByIdAsync(rule.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("GPT-4 Rule");
        retrieved.Strategy.Should().Be(RoutingStrategy.Priority);

        // Test GetEnabled
        var enabledRules = await ruleRepo.GetEnabledAsync();
        enabledRules.Should().Contain(r => r.Id == rule.Id);

        // Update
        retrieved.Priority = 200;
        retrieved.IsEnabled = false;
        ruleRepo.Update(retrieved);
        await _context.SaveChangesAsync();

        var updated = await ruleRepo.GetByIdAsync(rule.Id);
        updated!.Priority.Should().Be(200);
        updated.IsEnabled.Should().BeFalse();

        // Test GetEnabled should not include disabled
        var enabledAfterUpdate = await ruleRepo.GetEnabledAsync();
        enabledAfterUpdate.Should().NotContain(r => r.Id == rule.Id);

        // Delete
        ruleRepo.Remove(updated);
        await _context.SaveChangesAsync();

        var deleted = await ruleRepo.GetByIdAsync(rule.Id);
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task RequestLogRepository_QueryOperations_ShouldWork()
    {
        var apiKeyRepo = new ApiKeyRepository(_context);
        var logRepo = new RequestLogRepository(_context);

        // Create API key
        var apiKey = new ApiKey
        {
            Name = "Test Key",
            KeyHash = "test-hash",
            EncryptedKey = "encrypted",
            RateLimit = 1000,
            IsActive = true
        };
        await apiKeyRepo.AddAsync(apiKey);
        await _context.SaveChangesAsync();

        // Create logs
        var logs = new List<RequestLog>
        {
            new RequestLog
            {
                ApiKeyId = apiKey.Id,
                RequestId = "req-1",
                Model = "gpt-4",
                StatusCode = 200,
                LatencyMs = 100,
                PromptTokens = 10,
                CompletionTokens = 20,
                TotalTokens = 30,
                Timestamp = DateTime.UtcNow.AddHours(-2)
            },
            new RequestLog
            {
                ApiKeyId = apiKey.Id,
                RequestId = "req-2",
                Model = "gpt-3.5-turbo",
                StatusCode = 200,
                LatencyMs = 150,
                PromptTokens = 15,
                CompletionTokens = 25,
                TotalTokens = 40,
                Timestamp = DateTime.UtcNow.AddHours(-1)
            },
            new RequestLog
            {
                ApiKeyId = apiKey.Id,
                RequestId = "req-3",
                Model = "gpt-4",
                StatusCode = 500,
                LatencyMs = 500,
                PromptTokens = 5,
                CompletionTokens = 0,
                TotalTokens = 5,
                Timestamp = DateTime.UtcNow.AddMinutes(-30)
            }
        };

        foreach (var log in logs)
        {
            await logRepo.AddAsync(log);
        }
        await _context.SaveChangesAsync();

        // Test GetByApiKeyId
        var apiKeyLogs = await logRepo.GetByApiKeyIdAsync(apiKey.Id);
        apiKeyLogs.Should().HaveCount(3);

        // Test GetByDateRange
        var rangeLogs = await logRepo.GetByDateRangeAsync(
            DateTime.UtcNow.AddHours(-3),
            DateTime.UtcNow.AddHours(-0.5));
        rangeLogs.Should().HaveCount(2);

        // Test GetStats
        var stats = await logRepo.GetStatsAsync(apiKey.Id);
        stats.Should().NotBeNull();
        stats.TotalRequests.Should().Be(3);
        stats.SuccessfulRequests.Should().Be(2);
        stats.FailedRequests.Should().Be(1);
        stats.TotalTokens.Should().Be(75);
        stats.AverageLatencyMs.Should().BeApproximately(250, 1);
    }

    [Fact]
    public async Task SettingsRepository_FullCrud_ShouldWork()
    {
        var repo = new SettingsRepository(_context);

        // Create
        await repo.SetAsync("setting1", "value1", "Description 1");
        await _context.SaveChangesAsync();

        // Read
        var setting = await repo.GetAsync("setting1");
        setting.Should().NotBeNull();
        setting!.Value.Should().Be("value1");
        setting.Description.Should().Be("Description 1");

        // Update
        await repo.SetAsync("setting1", "value2", "Updated description");
        await _context.SaveChangesAsync();

        var updated = await repo.GetAsync("setting1");
        updated!.Value.Should().Be("value2");
        updated.Description.Should().Be("Updated description");

        // Test GetAll
        await repo.SetAsync("setting2", "value3", "Description 3");
        await _context.SaveChangesAsync();

        var allSettings = await repo.GetAllAsync();
        allSettings.Should().HaveCount(2);
    }

    [Fact]
    public async Task ComplexRelationships_ShouldWork()
    {
        var providerRepo = new ProviderRepository(_context);
        var modelRepo = new ModelRepository(_context);
        var ruleRepo = new RoutingRuleRepository(_context);

        // Create multiple providers with models
        var openai = new Provider { Name = "OpenAI", Type = ProviderType.OpenAI, BaseUrl = "https://api.openai.com", IsEnabled = true, Priority = 10 };
        var gemini = new Provider { Name = "Gemini", Type = ProviderType.Gemini, BaseUrl = "https://generativelanguage.googleapis.com", IsEnabled = true, Priority = 5 };
        
        await providerRepo.AddAsync(openai);
        await providerRepo.AddAsync(gemini);
        await _context.SaveChangesAsync();

        var gpt4 = new Model { ProviderId = openai.Id, ModelId = "gpt-4", Name = "GPT-4", Type = ModelType.Chat, IsEnabled = true, IsDefault = true };
        var gpt35 = new Model { ProviderId = openai.Id, ModelId = "gpt-3.5-turbo", Name = "GPT-3.5 Turbo", Type = ModelType.Chat, IsEnabled = true };
        var geminiPro = new Model { ProviderId = gemini.Id, ModelId = "gemini-1.5-pro", Name = "Gemini 1.5 Pro", Type = ModelType.Chat, IsEnabled = true, IsDefault = true };
        
        await modelRepo.AddAsync(gpt4);
        await modelRepo.AddAsync(gpt35);
        await modelRepo.AddAsync(geminiPro);
        await _context.SaveChangesAsync();

        // Create routing rules
        var rule1 = new RoutingRule { Name = "GPT-4 Priority", Strategy = RoutingStrategy.Priority, Priority = 100, IsEnabled = true, ModelTypeFilter = "gpt-4*", TargetProviderId = openai.Id, TargetModelId = gpt4.Id };
        var rule2 = new RoutingRule { Name = "Default Fallback", Strategy = RoutingStrategy.Weighted, Priority = 10, IsEnabled = true, ModelTypeFilter = "*" };
        
        await ruleRepo.AddAsync(rule1);
        await ruleRepo.AddAsync(rule2);
        await _context.SaveChangesAsync();

        // Verify relationships
        var openaiModels = await modelRepo.GetByProviderIdAsync(openai.Id);
        openaiModels.Should().HaveCount(2);

        var geminiModels = await modelRepo.GetByProviderIdAsync(gemini.Id);
        geminiModels.Should().HaveCount(1);

        var enabledRules = await ruleRepo.GetEnabledAsync();
        enabledRules.Should().HaveCount(2);
        enabledRules.Should().Contain(r => r.TargetProviderId == openai.Id);
        enabledRules.Should().Contain(r => r.TargetProviderId == null); // Default fallback
    }
}

public class DatabaseFixture : IDisposable
{
    private readonly string _databaseName;
    private readonly DbContextOptions<OmniAIDbContext> _options;

    public DatabaseFixture()
    {
        _databaseName = $"OmniAI_Test_{Guid.NewGuid()}";
        _options = new DbContextOptionsBuilder<OmniAIDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .Options;

        // Ensure database is created
        using var context = new OmniAIDbContext(_options);
        context.Database.EnsureCreated();
    }

    public OmniAIDbContext CreateContext()
    {
        return new OmniAIDbContext(_options);
    }

    public void Dispose()
    {
        using var context = new OmniAIDbContext(_options);
        context.Database.EnsureDeleted();
    }
}