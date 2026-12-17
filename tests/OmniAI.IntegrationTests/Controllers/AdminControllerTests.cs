using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Xunit;
using FluentAssertions;
using OmniAI.Gateway;
using OmniAI.Infrastructure.Data;
using OmniAI.Core.Models;
using OmniAI.Core.Enums;
using OmniAI.Infrastructure.Security;

namespace OmniAI.IntegrationTests.Controllers;

public class AdminControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly OmniAIDbContext _context;

    public AdminControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<OmniAIDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<OmniAIDbContext>(options =>
                {
                    options.UseInMemoryDatabase("IntegrationTestDb_Admin");
                });
            });
        });

        _client = _factory.CreateClient();
        
        var scope = _factory.Services.CreateScope();
        _context = scope.ServiceProvider.GetRequiredService<OmniAIDbContext>();
        _context.Database.EnsureCreated();
    }

    // ============ API Key Management Tests ============

    [Fact]
    public async Task CreateApiKey_ShouldReturnCreatedApiKey()
    {
        var request = new CreateApiKeyRequest
        {
            Name = "Integration Test Key",
            Description = "Test description",
            RateLimit = 500,
            ExpiresInDays = 30
        };

        var response = await _client.PostAsJsonAsync("/v1/admin/api-keys", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var content = await response.Content.ReadFromJsonAsync<ApiKeyResponse>();
        content.Should().NotBeNull();
        content!.Name.Should().Be("Integration Test Key");
        content.Description.Should().Be("Test description");
        content.RateLimit.Should().Be(500);
        content.Key.Should().NotBeNullOrEmpty();
        content.Key.Should().StartWith("omni_");
    }

    [Fact]
    public async Task CreateApiKey_ShouldReturnBadRequest_WhenNameMissing()
    {
        var request = new CreateApiKeyRequest
        {
            Description = "Test description",
            RateLimit = 500
        };

        var response = await _client.PostAsJsonAsync("/v1/admin/api-keys", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetApiKeys_ShouldReturnAllKeys()
    {
        await CreateTestApiKeys();

        var response = await _client.GetAsync("/v1/admin/api-keys");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<List<ApiKeyResponse>>();
        content.Should().NotBeNull();
        content!.Should().HaveCountGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task GetApiKey_ShouldReturnKey_WhenExists()
    {
        var apiKey = await CreateTestApiKey();

        var response = await _client.GetAsync($"/v1/admin/api-keys/{apiKey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ApiKeyResponse>();
        content.Should().NotBeNull();
        content!.Id.Should().Be(apiKey.Id);
    }

    [Fact]
    public async Task GetApiKey_ShouldReturnNotFound_WhenNotExists()
    {
        var response = await _client.GetAsync($"/v1/admin/api-keys/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateApiKey_ShouldUpdateKey_WhenExists()
    {
        var apiKey = await CreateTestApiKey();

        var request = new UpdateApiKeyRequest
        {
            Name = "Updated Name",
            IsActive = false,
            RateLimit = 1000,
            ExpiresInDays = 60
        };

        var response = await _client.PutAsJsonAsync($"/v1/admin/api-keys/{apiKey.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ApiKeyResponse>();
        content.Should().NotBeNull();
        content!.Name.Should().Be("Updated Name");
        content.IsActive.Should().BeFalse();
        content.RateLimit.Should().Be(1000);
    }

    [Fact]
    public async Task DeleteApiKey_ShouldDeleteKey_WhenExists()
    {
        var apiKey = await CreateTestApiKey();

        var response = await _client.DeleteAsync($"/v1/admin/api-keys/{apiKey.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify it's deleted
        var getResponse = await _client.GetAsync($"/v1/admin/api-keys/{apiKey.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ============ Provider Management Tests ============

    [Fact]
    public async Task CreateProvider_ShouldReturnCreatedProvider()
    {
        var request = new CreateProviderRequest
        {
            Name = "Integration OpenAI",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.openai.com",
            ApiKey = "sk-test123",
            Priority = 10,
            Weight = 1.5,
            Timeout = 60,
            MaxRetries = 3,
            RetryDelay = 2,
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

        var response = await _client.PostAsJsonAsync("/v1/admin/providers", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var content = await response.Content.ReadFromJsonAsync<ProviderResponse>();
        content.Should().NotBeNull();
        content!.Name.Should().Be("Integration OpenAI");
        content.Type.Should().Be(ProviderType.OpenAI);
        content.BaseUrl.Should().Be("https://api.openai.com");
        content.Models.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateProvider_ShouldReturnBadRequest_WhenInvalidType()
    {
        var request = new CreateProviderRequest
        {
            Name = "Invalid Provider",
            Type = (ProviderType)999, // Invalid type
            BaseUrl = "https://api.test.com"
        };

        var response = await _client.PostAsJsonAsync("/v1/admin/providers", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetProviders_ShouldReturnAllProviders()
    {
        await CreateTestProviders();

        var response = await _client.GetAsync("/v1/admin/providers");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<List<ProviderResponse>>();
        content.Should().NotBeNull();
        content!.Should().HaveCountGreaterOrEqualTo(2);
    }

    [Fact]
    public async Task GetProvider_ShouldReturnProvider_WhenExists()
    {
        var provider = await CreateTestProvider();

        var response = await _client.GetAsync($"/v1/admin/providers/{provider.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ProviderResponse>();
        content.Should().NotBeNull();
        content!.Id.Should().Be(provider.Id);
    }

    [Fact]
    public async Task UpdateProvider_ShouldUpdateProvider_WhenExists()
    {
        var provider = await CreateTestProvider();

        var request = new UpdateProviderRequest
        {
            Name = "Updated Provider Name",
            BaseUrl = "https://api.updated.com",
            IsEnabled = false,
            Priority = 20,
            Weight = 2.0,
            Timeout = 45,
            MaxRetries = 5,
            RetryDelay = 1
        };

        var response = await _client.PutAsJsonAsync($"/v1/admin/providers/{provider.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ProviderResponse>();
        content.Should().NotBeNull();
        content!.Name.Should().Be("Updated Provider Name");
        content.BaseUrl.Should().Be("https://api.updated.com");
        content.IsEnabled.Should().BeFalse();
        content.Priority.Should().Be(20);
    }

    [Fact]
    public async Task DeleteProvider_ShouldDeleteProviderAndModels_WhenExists()
    {
        var provider = await CreateTestProvider();

        var response = await _client.DeleteAsync($"/v1/admin/providers/{provider.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var getResponse = await _client.GetAsync($"/v1/admin/providers/{provider.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ValidateProvider_ShouldReturnValidationResult()
    {
        var provider = await CreateTestProvider();

        var response = await _client.PostAsync($"/v1/admin/providers/{provider.Id}/validate", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ProviderValidationResponse>();
        content.Should().NotBeNull();
        content!.ProviderId.Should().Be(provider.Id);
    }

    [Fact]
    public async Task RefreshProviderModels_ShouldRefreshModels()
    {
        var provider = await CreateTestProvider();

        var response = await _client.PostAsync($"/v1/admin/providers/{provider.Id}/refresh-models", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<List<ModelResponse>>();
        content.Should().NotBeNull();
    }

    // ============ Routing Rule Management Tests ============

    [Fact]
    public async Task CreateRoutingRule_ShouldReturnCreatedRule()
    {
        var provider = await CreateTestProvider();
        var model = await CreateTestModel(provider.Id);

        var request = new CreateRoutingRuleRequest
        {
            Name = "GPT-4 Priority Rule",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = model.Id
        };

        var response = await _client.PostAsJsonAsync("/v1/admin/routing-rules", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        
        var content = await response.Content.ReadFromJsonAsync<RoutingRuleResponse>();
        content.Should().NotBeNull();
        content!.Name.Should().Be("GPT-4 Priority Rule");
        content.Strategy.Should().Be(RoutingStrategy.Priority);
        content.Priority.Should().Be(100);
        content.TargetProviderId.Should().Be(provider.Id);
    }

    [Fact]
    public async Task GetRoutingRules_ShouldReturnAllRules()
    {
        await CreateTestRoutingRules();

        var response = await _client.GetAsync("/v1/admin/routing-rules");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<List<RoutingRuleResponse>>();
        content.Should().NotBeNull();
        content!.Should().HaveCountGreaterOrEqualTo(1);
    }

    // ============ Settings Management Tests ============

    [Fact]
    public async Task GetSettings_ShouldReturnAllSettings()
    {
        await CreateTestSettings();

        var response = await _client.GetAsync("/v1/admin/settings");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<List<SettingsResponse>>();
        content.Should().NotBeNull();
        content!.Should().HaveCountGreaterOrEqualTo(1);
    }

    [Fact]
    public async Task GetSetting_ShouldReturnSetting_WhenExists()
    {
        await _client.PostAsJsonAsync("/v1/admin/settings", new { key = "test-setting", value = "test-value", description = "Test" });

        var response = await _client.GetAsync("/v1/admin/settings/test-setting");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<SettingsResponse>();
        content.Should().NotBeNull();
        content!.Key.Should().Be("test-setting");
        content.Value.Should().Be("test-value");
    }

    [Fact]
    public async Task SetSetting_ShouldCreateOrUpdateSetting()
    {
        var request = new
        {
            key = "new-setting",
            value = "new-value",
            description = "New setting"
        };

        var response = await _client.PostAsJsonAsync("/v1/admin/settings", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<SettingsResponse>();
        content.Should().NotBeNull();
        content!.Key.Should().Be("new-setting");
        content.Value.Should().Be("new-value");
    }

    // ============ Request Logs Tests ============

    [Fact]
    public async Task GetRequestLogs_ShouldReturnLogs()
    {
        await CreateTestRequestLogs();

        var response = await _client.GetAsync("/v1/admin/request-logs");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<RequestLogsResponse>();
        content.Should().NotBeNull();
        content!.Logs.Should().HaveCountGreaterOrEqualTo(1);
    }

    [Fact]
    public async Task GetRequestLogs_ShouldFilterByDateRange()
    {
        await CreateTestRequestLogs();

        var from = DateTime.UtcNow.AddHours(-2);
        var to = DateTime.UtcNow;

        var response = await _client.GetAsync($"/v1/admin/request-logs?from={from:O}&to={to:O}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<RequestLogsResponse>();
        content.Should().NotBeNull();
    }

    // ============ Health Check Tests ============

    [Fact]
    public async Task HealthCheck_ShouldReturnHealthy_WhenServiceRunning()
    {
        var response = await _client.GetAsync("/v1/admin/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<HealthResponse>();
        content.Should().NotBeNull();
        content!.Status.Should().Be("Healthy");
    }

    // Helper methods

    private async Task<ApiKey> CreateTestApiKey()
    {
        var cryptoService = new CryptoService();
        var apiKey = new ApiKey
        {
            Name = "Test Key",
            KeyHash = "test-hash-" + Guid.NewGuid().ToString("N")[..8],
            EncryptedKey = cryptoService.Encrypt("test-value"),
            RateLimit = 100,
            IsActive = true
        };
        
        _context.ApiKeys.Add(apiKey);
        await _context.SaveChangesAsync();
        
        return apiKey;
    }

    private async Task CreateTestApiKeys()
    {
        var cryptoService = new CryptoService();
        for (int i = 0; i < 3; i++)
        {
            var apiKey = new ApiKey
            {
                Name = $"Test Key {i}",
                KeyHash = "test-hash-" + Guid.NewGuid().ToString("N")[..8],
                EncryptedKey = cryptoService.Encrypt("test-value"),
                RateLimit = 100,
                IsActive = true
            };
            _context.ApiKeys.Add(apiKey);
        }
        await _context.SaveChangesAsync();
    }

    private async Task<Provider> CreateTestProvider()
    {
        var provider = new Provider
        {
            Name = "Test Provider",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.test.com",
            IsEnabled = true,
            Priority = 10
        };
        
        _context.Providers.Add(provider);
        await _context.SaveChangesAsync();
        
        return provider;
    }

    private async Task CreateTestProviders()
    {
        var providers = new List<Provider>
        {
            new Provider { Name = "Provider 1", Type = ProviderType.OpenAI, BaseUrl = "https://api1.com", IsEnabled = true, Priority = 10 },
            new Provider { Name = "Provider 2", Type = ProviderType.Gemini, BaseUrl = "https://api2.com", IsEnabled = true, Priority = 5 }
        };
        
        _context.Providers.AddRange(providers);
        await _context.SaveChangesAsync();
    }

    private async Task<Model> CreateTestModel(Guid providerId)
    {
        var model = new Model
        {
            ProviderId = providerId,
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
        
        _context.Models.Add(model);
        await _context.SaveChangesAsync();
        
        return model;
    }

    private async Task CreateTestRoutingRules()
    {
        var provider = await CreateTestProvider();
        var model = await CreateTestModel(provider.Id);

        var rule = new RoutingRule
        {
            Name = "Test Rule",
            Strategy = RoutingStrategy.Priority,
            Priority = 100,
            IsEnabled = true,
            ModelTypeFilter = "gpt-4*",
            TargetProviderId = provider.Id,
            TargetModelId = model.Id
        };
        
        _context.RoutingRules.Add(rule);
        await _context.SaveChangesAsync();
    }

    private async Task CreateTestSettings()
    {
        var settings = new Settings
        {
            Key = "test-setting",
            Value = "test-value",
            Description = "Test"
        };
        
        _context.Settings.Add(settings);
        await _context.SaveChangesAsync();
    }

    private async Task CreateTestRequestLogs()
    {
        var apiKey = await CreateTestApiKey();
        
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
                TotalTokens = 30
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
                TotalTokens = 40
            }
        };
        
        _context.RequestLogs.AddRange(logs);
        await _context.SaveChangesAsync();
    }
}

// Response DTOs
public class ApiKeyResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Key { get; set; } = "";
    public int RateLimit { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateApiKeyRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int RateLimit { get; set; }
    public int? ExpiresInDays { get; set; }
}

public class UpdateApiKeyRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
    public int? RateLimit { get; set; }
    public int? ExpiresInDays { get; set; }
}

public class ProviderResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public ProviderType Type { get; set; }
    public string BaseUrl { get; set; } = "";
    public bool IsEnabled { get; set; }
    public int Priority { get; set; }
    public double Weight { get; set; }
    public int Timeout { get; set; }
    public int MaxRetries { get; set; }
    public int RetryDelay { get; set; }
    public List<ModelResponse> Models { get; set; } = new();
}

public class CreateProviderRequest
{
    public string Name { get; set; } = "";
    public ProviderType Type { get; set; }
    public string BaseUrl { get; set; } = "";
    public string? ApiKey { get; set; }
    public int Priority { get; set; }
    public double Weight { get; set; }
    public int Timeout { get; set; }
    public int MaxRetries { get; set; }
    public int RetryDelay { get; set; }
    public Dictionary<string, string>? CustomHeaders { get; set; }
    public Dictionary<string, object>? CustomParameters { get; set; }
    public List<CreateModelRequest>? Models { get; set; }
}

public class UpdateProviderRequest
{
    public string? Name { get; set; }
    public string? BaseUrl { get; set; }
    public bool? IsEnabled { get; set; }
    public int? Priority { get; set; }
    public double? Weight { get; set; }
    public int? Timeout { get; set; }
    public int? MaxRetries { get; set; }
    public int? RetryDelay { get; set; }
    public Dictionary<string, string>? CustomHeaders { get; set; }
    public Dictionary<string, object>? CustomParameters { get; set; }
    public string? ApiKey { get; set; }
}

public class CreateModelRequest
{
    public string Name { get; set; } = "";
    public string ModelId { get; set; } = "";
    public ModelType Type { get; set; }
    public int ContextWindow { get; set; }
    public int MaxOutputTokens { get; set; }
    public bool SupportsStreaming { get; set; }
    public bool SupportsFunctions { get; set; }
    public bool SupportsVision { get; set; }
    public bool SupportsJsonMode { get; set; }
    public bool IsDefault { get; set; }
}

public class ModelResponse
{
    public Guid Id { get; set; }
    public Guid ProviderId { get; set; }
    public string ModelId { get; set; } = "";
    public string Name { get; set; } = "";
    public ModelType Type { get; set; }
    public int ContextWindow { get; set; }
    public int MaxOutputTokens { get; set; }
    public bool SupportsStreaming { get; set; }
    public bool SupportsFunctions { get; set; }
    public bool SupportsVision { get; set; }
    public bool SupportsJsonMode { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsDefault { get; set; }
}

public class RoutingRuleResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public RoutingStrategy Strategy { get; set; }
    public int Priority { get; set; }
    public bool IsEnabled { get; set; }
    public string? ModelTypeFilter { get; set; }
    public Guid? TargetProviderId { get; set; }
    public Guid? TargetModelId { get; set; }
    public Dictionary<string, object>? Parameters { get; set; }
}

public class CreateRoutingRuleRequest
{
    public string Name { get; set; } = "";
    public RoutingStrategy Strategy { get; set; }
    public int Priority { get; set; }
    public string? ModelTypeFilter { get; set; }
    public Guid? TargetProviderId { get; set; }
    public Guid? TargetModelId { get; set; }
    public Dictionary<string, object>? Parameters { get; set; }
}

public class ProviderValidationResponse
{
    public Guid ProviderId { get; set; }
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public string[]? AvailableModels { get; set; }
    public TimeSpan Latency { get; set; }
}

public class SettingsResponse
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public string? Description { get; set; }
}

public class RequestLogsResponse
{
    public List<RequestLogResponse> Logs { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class RequestLogResponse
{
    public Guid Id { get; set; }
    public Guid ApiKeyId { get; set; }
    public string RequestId { get; set; } = "";
    public string Model { get; set; } = "";
    public int StatusCode { get; set; }
    public long LatencyMs { get; set; }
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens { get; set; }
    public DateTime Timestamp { get; set; }
}

public class HealthResponse
{
    public string Status { get; set; } = "";
    public DateTime Timestamp { get; set; }
    public Dictionary<string, object>? Details { get; set; }
}