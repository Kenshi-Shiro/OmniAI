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

public class ChatControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly OmniAIDbContext _context;

    public ChatControllerTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("IntegrationTestDb");
                });
            });
        });

        _client = _factory.CreateClient();
        
        var scope = _factory.Services.CreateScope();
        _context = scope.ServiceProvider.GetRequiredService<OmniAIDbContext>();
        _context.Database.EnsureCreated();
    }

    [Fact]
    public async Task CreateChatCompletion_ShouldReturnUnauthorized_WhenNoApiKey()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            }
        };

        var response = await _client.PostAsJsonAsync("/v1/chat/completions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateChatCompletion_ShouldReturnUnauthorized_WhenInvalidApiKey()
    {
        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            }
        };

        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "omni_invalid_key");

        var response = await _client.PostAsJsonAsync("/v1/chat/completions", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateChatCompletion_ShouldReturnError_WhenNoProviderConfigured()
    {
        // Setup valid API key
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var request = new ChatCompletionRequest
        {
            Model = "gpt-4",
            Messages = new List<ChatMessage>
            {
                new ChatMessage { Role = "user", Content = "Hello" }
            }
        };

        var response = await _client.PostAsJsonAsync("/v1/chat/completions", request);

        // Should fail because no providers are configured
        response.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.InternalServerError);
    }

    [Fact]
    public async Task CreateChatCompletion_ShouldReturnBadRequest_WhenRequestInvalid()
    {
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var request = new ChatCompletionRequest
        {
            Model = "", // Invalid - empty model
            Messages = new List<ChatMessage>() // Invalid - no messages
        };

        var response = await _client.PostAsJsonAsync("/v1/chat/completions", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<string> CreateTestApiKey()
    {
        var cryptoService = new CryptoService();
        var apiKey = new ApiKey
        {
            Name = "Test Integration Key",
            KeyHash = "test-hash",
            EncryptedKey = cryptoService.Encrypt("test-api-key-value"),
            RateLimit = 1000,
            IsActive = true
        };
        
        _context.ApiKeys.Add(apiKey);
        await _context.SaveChangesAsync();
        
        return "omni_testkey"; // This matches the hash format used in validation
    }
}

public class ModelsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly OmniAIDbContext _context;

    public ModelsControllerTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("IntegrationTestDb_Models");
                });
            });
        });

        _client = _factory.CreateClient();
        
        var scope = _factory.Services.CreateScope();
        _context = scope.ServiceProvider.GetRequiredService<OmniAIDbContext>();
        _context.Database.EnsureCreated();
    }

    [Fact]
    public async Task ListModels_ShouldReturnUnauthorized_WhenNoApiKey()
    {
        var response = await _client.GetAsync("/v1/models");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ListModels_ShouldReturnModels_WhenProvidersConfigured()
    {
        // Setup provider and model
        await SetupTestProvider();
        
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _client.GetAsync("/v1/models");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ModelsListResponse>();
        content.Should().NotBeNull();
        content!.Data.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetModel_ShouldReturnModel_WhenExists()
    {
        await SetupTestProvider();
        
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _client.GetAsync("/v1/models/gpt-4");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadFromJsonAsync<ModelResponse>();
        content.Should().NotBeNull();
        content!.Id.Should().Be("gpt-4");
    }

    [Fact]
    public async Task GetModel_ShouldReturnNotFound_WhenModelDoesNotExist()
    {
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var response = await _client.GetAsync("/v1/models/non-existent-model");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private async Task SetupTestProvider()
    {
        var provider = new Provider
        {
            Name = "Test OpenAI",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.openai.com",
            IsEnabled = true,
            Priority = 10
        };
        
        _context.Providers.Add(provider);
        await _context.SaveChangesAsync();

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
        
        _context.Models.Add(model);
        await _context.SaveChangesAsync();
    }

    private async Task<string> CreateTestApiKey()
    {
        var cryptoService = new CryptoService();
        var apiKey = new ApiKey
        {
            Name = "Test Integration Key",
            KeyHash = "test-hash",
            EncryptedKey = cryptoService.Encrypt("test-api-key-value"),
            RateLimit = 1000,
            IsActive = true
        };
        
        _context.ApiKeys.Add(apiKey);
        await _context.SaveChangesAsync();
        
        return "omni_testkey";
    }
}

public class EmbeddingsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly OmniAIDbContext _context;

    public EmbeddingsControllerTests(WebApplicationFactory<Program> factory)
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
                    options.UseInMemoryDatabase("IntegrationTestDb_Embeddings");
                });
            });
        });

        _client = _factory.CreateClient();
        
        var scope = _factory.Services.CreateScope();
        _context = scope.ServiceProvider.GetRequiredService<OmniAIDbContext>();
        _context.Database.EnsureCreated();
    }

    [Fact]
    public async Task CreateEmbeddings_ShouldReturnUnauthorized_WhenNoApiKey()
    {
        var request = new EmbeddingRequest
        {
            Model = "text-embedding-ada-002",
            Input = new List<string> { "Hello world" }
        };

        var response = await _client.PostAsJsonAsync("/v1/embeddings", request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateEmbeddings_ShouldReturnBadRequest_WhenInvalidRequest()
    {
        var apiKey = await CreateTestApiKey();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var request = new EmbeddingRequest
        {
            Model = "", // Invalid
            Input = new List<string>() // Invalid - empty
        };

        var response = await _client.PostAsJsonAsync("/v1/embeddings", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<string> CreateTestApiKey()
    {
        var cryptoService = new CryptoService();
        var apiKey = new ApiKey
        {
            Name = "Test Integration Key",
            KeyHash = "test-hash",
            EncryptedKey = cryptoService.Encrypt("test-api-key-value"),
            RateLimit = 1000,
            IsActive = true
        };
        
        _context.ApiKeys.Add(apiKey);
        await _context.SaveChangesAsync();
        
        return "omni_testkey";
    }
}

// Response DTOs for testing
public class ModelsListResponse
{
    public string Object { get; set; } = "list";
    public List<IntegrationModelResponse> Data { get; set; } = new();
}

public class IntegrationModelResponse
{
    public string Id { get; set; } = "";
    public string Object { get; set; } = "model";
    public long Created { get; set; }
    public string OwnedBy { get; set; } = "";
}

public class ChatCompletionRequest
{
    public string Model { get; set; } = "";
    public List<ChatMessage> Messages { get; set; } = new();
    public double? Temperature { get; set; }
    public int? MaxTokens { get; set; }
    public bool Stream { get; set; }
}

public class ChatMessage
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
}

public class EmbeddingRequest
{
    public string Model { get; set; } = "";
    public List<string> Input { get; set; } = new();
}