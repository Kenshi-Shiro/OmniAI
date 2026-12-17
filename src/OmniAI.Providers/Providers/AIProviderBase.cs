using System.Net.Http.Headers;
using System.Text.Json;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Providers.Providers;

/// <summary>
/// Base class for AI provider implementations
/// </summary>
public abstract class AIProviderBase : IAIProvider
{
    protected readonly HttpClient HttpClient;
    protected readonly Provider ProviderConfig;
    protected readonly ICryptoService CryptoService;

    public abstract ProviderType ProviderType { get; }
    public abstract string Name { get; }
    public abstract string BaseUrl { get; }

    protected AIProviderBase(HttpClient httpClient, Provider providerConfig, ICryptoService cryptoService)
    {
        HttpClient = httpClient;
        ProviderConfig = providerConfig;
        CryptoService = cryptoService;
        
        ConfigureHttpClient();
    }

    protected virtual void ConfigureHttpClient()
    {
        HttpClient.BaseAddress = new Uri(ProviderConfig.BaseUrl);
        HttpClient.Timeout = ProviderConfig.Timeout;
        
        // Clear default headers
        HttpClient.DefaultRequestHeaders.Clear();
        
        // Add custom headers
        foreach (var header in ProviderConfig.CustomHeaders)
        {
            HttpClient.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        }
    }

    protected virtual string GetApiKey()
    {
        if (!string.IsNullOrEmpty(ProviderConfig.ApiKey))
            return ProviderConfig.ApiKey;
            
        if (!string.IsNullOrEmpty(ProviderConfig.EncryptedApiKey))
            return CryptoService.Decrypt(ProviderConfig.EncryptedApiKey);
            
        return string.Empty;
    }

    protected virtual void AddAuthentication(HttpRequestMessage request)
    {
        var apiKey = GetApiKey();
        if (!string.IsNullOrEmpty(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }
    }

    public virtual async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await HttpClient.GetAsync("/health", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public abstract Task<IReadOnlyList<Model>> ListModelsAsync(CancellationToken cancellationToken = default);
    public abstract Task<ChatCompletionResponse> CreateChatCompletionAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);
    public abstract IAsyncEnumerable<ChatCompletionStreamResponse> CreateChatCompletionStreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);
    public virtual async Task<EmbeddingResponse> CreateEmbeddingsAsync(EmbeddingRequest request, CancellationToken cancellationToken = default)
    {
        // Default implementation - override in derived classes
        return new EmbeddingResponse
        {
            Object = "list",
            Data = Array.Empty<EmbeddingData>(),
            Model = request.Model
        };
    }

    public virtual async Task<ProviderValidationResult> ValidateConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var isHealthy = await IsHealthyAsync(cancellationToken);
            var models = await ListModelsAsync(cancellationToken);
            stopwatch.Stop();

            return new ProviderValidationResult
            {
                IsValid = isHealthy && models.Count > 0,
                ErrorMessage = isHealthy ? null : "Provider health check failed",
                AvailableModels = models.Select(m => m.ModelId).ToList(),
                Latency = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new ProviderValidationResult
            {
                IsValid = false,
                ErrorMessage = ex.Message,
                AvailableModels = Array.Empty<string>(),
                Latency = stopwatch.Elapsed
            };
        }
    }

    protected static JsonSerializerOptions JsonOptions => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };
}