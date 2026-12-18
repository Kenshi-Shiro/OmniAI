using Microsoft.AspNetCore.Mvc;
using OmniAI.Application.Services;
using OmniAI.Core.Models;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Enums;
using IApiKeyService = OmniAI.Core.Interfaces.IApiKeyService;
using IProviderService = OmniAI.Core.Interfaces.IProviderService;
using ProviderType = OmniAI.Core.Enums.ProviderType;
// Aliases to resolve ambiguous references between Core.Interfaces and Application.Services
using CoreCreateProviderRequest = OmniAI.Core.Interfaces.CreateProviderRequest;
using CoreUpdateProviderRequest = OmniAI.Core.Interfaces.UpdateProviderRequest;
using CoreProviderHealthStatus = OmniAI.Core.Interfaces.ProviderHealthStatus;
using CoreApiKeyUsageStats = OmniAI.Core.Interfaces.ApiKeyUsageStats;
using CreateApiKeyRequest = OmniAI.Core.Interfaces.CreateApiKeyRequest;
using UpdateApiKeyRequest = OmniAI.Core.Interfaces.UpdateApiKeyRequest;

namespace OmniAI.Gateway.Controllers;

/// <summary>
/// Admin API controller for managing API keys, providers, and models
/// </summary>
[ApiController]
[Route("v1/admin")]
public class AdminController : ControllerBase
{
    private readonly IApiKeyService _apiKeyService;
    private readonly IProviderService _providerService;

    public AdminController(IApiKeyService apiKeyService, IProviderService providerService)
    {
        _apiKeyService = apiKeyService;
        _providerService = providerService;
    }

    // ============ API Key Management ============

    /// <summary>
    /// Create a new API key
    /// </summary>
    [HttpPost("api-keys")]
    public async Task<ActionResult<ApiKeyResponse>> CreateApiKey(
        [FromBody] CreateApiKeyRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKey = await _apiKeyService.CreateApiKeyAsync(request, cancellationToken);
            return Ok(new ApiKeyResponse
            {
                Id = apiKey.Id,
                Name = apiKey.Name,
                Description = apiKey.Description,
                KeyPrefix = apiKey.KeyPrefix,
                PlainKey = apiKey.PlainKey, // Only returned once!
                IsEnabled = apiKey.IsEnabled,
                ExpiresAt = apiKey.ExpiresAt,
                AllowedModels = apiKey.AllowedModels,
                AllowedProviders = apiKey.AllowedProviders,
                RateLimits = apiKey.RateLimits,
                CreatedAt = apiKey.CreatedAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// List all API keys (without plain keys)
    /// </summary>
    [HttpGet("api-keys")]
    public async Task<ActionResult<List<ApiKeyListResponse>>> ListApiKeys(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKeys = await _apiKeyService.GetAllApiKeysAsync(cancellationToken);
            return Ok(apiKeys.Select(k => new ApiKeyListResponse
            {
                Id = k.Id,
                Name = k.Name,
                Description = k.Description,
                KeyPrefix = k.KeyPrefix,
                IsEnabled = k.IsEnabled,
                ExpiresAt = k.ExpiresAt,
                LastUsedAt = k.LastUsedAt,
                RequestCount = k.RequestCount,
                TotalTokensUsed = k.TotalTokensUsed,
                CreatedAt = k.CreatedAt,
                AllowedModels = k.AllowedModels,
                AllowedProviders = k.AllowedProviders
            }).ToList());
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Get API key details (without plain key)
    /// </summary>
    [HttpGet("api-keys/{id}")]
    public async Task<ActionResult<ApiKeyListResponse>> GetApiKey(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKey = await _apiKeyService.GetApiKeyAsync(id, cancellationToken);
            if (apiKey == null)
                return NotFound(new { error = new { message = "API key not found", type = "invalid_request_error" } });

            return Ok(new ApiKeyListResponse
            {
                Id = apiKey.Id,
                Name = apiKey.Name,
                Description = apiKey.Description,
                KeyPrefix = apiKey.KeyPrefix,
                IsEnabled = apiKey.IsEnabled,
                ExpiresAt = apiKey.ExpiresAt,
                LastUsedAt = apiKey.LastUsedAt,
                RequestCount = apiKey.RequestCount,
                TotalTokensUsed = apiKey.TotalTokensUsed,
                CreatedAt = apiKey.CreatedAt,
                AllowedModels = apiKey.AllowedModels,
                AllowedProviders = apiKey.AllowedProviders
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Update an API key
    /// </summary>
    [HttpPatch("api-keys/{id}")]
    public async Task<ActionResult<ApiKeyListResponse>> UpdateApiKey(
        Guid id,
        [FromBody] UpdateApiKeyRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var apiKey = await _apiKeyService.UpdateApiKeyAsync(id, request, cancellationToken);
            if (apiKey == null)
                return NotFound(new { error = new { message = "API key not found", type = "invalid_request_error" } });

            return Ok(new ApiKeyListResponse
            {
                Id = apiKey.Id,
                Name = apiKey.Name,
                Description = apiKey.Description,
                KeyPrefix = apiKey.KeyPrefix,
                IsEnabled = apiKey.IsEnabled,
                ExpiresAt = apiKey.ExpiresAt,
                LastUsedAt = apiKey.LastUsedAt,
                RequestCount = apiKey.RequestCount,
                TotalTokensUsed = apiKey.TotalTokensUsed,
                CreatedAt = apiKey.CreatedAt,
                AllowedModels = apiKey.AllowedModels,
                AllowedProviders = apiKey.AllowedProviders
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Revoke (disable) an API key
    /// </summary>
    [HttpPost("api-keys/{id}/revoke")]
    public async Task<ActionResult> RevokeApiKey(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _apiKeyService.RevokeApiKeyAsync(id, cancellationToken);
            if (!result)
                return NotFound(new { error = new { message = "API key not found", type = "invalid_request_error" } });

            return Ok(new { message = "API key revoked successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Delete an API key
    /// </summary>
    [HttpDelete("api-keys/{id}")]
    public async Task<ActionResult> DeleteApiKey(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _apiKeyService.DeleteApiKeyAsync(id, cancellationToken);
            if (!result)
                return NotFound(new { error = new { message = "API key not found", type = "invalid_request_error" } });

            return Ok(new { message = "API key deleted successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Get API key usage statistics
    /// </summary>
    [HttpGet("api-keys/{id}/usage")]
    public async Task<ActionResult<CoreApiKeyUsageStats>> GetApiKeyUsage(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var stats = await _apiKeyService.GetUsageStatsAsync(id, cancellationToken);
            return Ok(stats);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { error = new { message = ex.Message, type = "invalid_request_error" } });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Cleanup expired API keys
    /// </summary>
    [HttpPost("api-keys/cleanup")]
    public async Task<ActionResult> CleanupExpiredApiKeys(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var count = await _apiKeyService.CleanupExpiredApiKeysAsync(cancellationToken);
            return Ok(new { message = $"Cleaned up {count} expired API keys", count });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    // ============ Provider Management ============

    /// <summary>
    /// Create a new provider
    /// </summary>
    [HttpPost("providers")]
    public async Task<ActionResult<ProviderResponse>> CreateProvider(
        [FromBody] CoreCreateProviderRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var provider = await _providerService.CreateProviderAsync(request, cancellationToken);
            return Ok(new ProviderResponse
            {
                Id = provider.Id,
                Name = provider.Name,
                Type = provider.Type,
                BaseUrl = provider.BaseUrl,
                ApiVersion = provider.ApiVersion,
                IsEnabled = provider.IsEnabled,
                Priority = provider.Priority,
                Weight = provider.Weight,
                Timeout = provider.Timeout,
                MaxRetries = provider.MaxRetries,
                RetryDelay = provider.RetryDelay,
                CreatedAt = provider.CreatedAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// List all providers
    /// </summary>
    [HttpGet("providers")]
    public async Task<ActionResult<List<ProviderResponse>>> ListProviders(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var providers = await _providerService.GetAllProvidersAsync(cancellationToken);
            return Ok(providers.Select(p => new ProviderResponse
            {
                Id = p.Id,
                Name = p.Name,
                Type = p.Type,
                BaseUrl = p.BaseUrl,
                ApiVersion = p.ApiVersion,
                IsEnabled = p.IsEnabled,
                Priority = p.Priority,
                Weight = p.Weight,
                Timeout = p.Timeout,
                MaxRetries = p.MaxRetries,
                RetryDelay = p.RetryDelay,
                CreatedAt = p.CreatedAt
            }).ToList());
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Get provider details
    /// </summary>
    [HttpGet("providers/{id}")]
    public async Task<ActionResult<ProviderResponse>> GetProvider(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var provider = await _providerService.GetProviderAsync(id, cancellationToken);
            if (provider == null)
                return NotFound(new { error = new { message = "Provider not found", type = "invalid_request_error" } });

            return Ok(new ProviderResponse
            {
                Id = provider.Id,
                Name = provider.Name,
                Type = provider.Type,
                BaseUrl = provider.BaseUrl,
                ApiVersion = provider.ApiVersion,
                IsEnabled = provider.IsEnabled,
                Priority = provider.Priority,
                Weight = provider.Weight,
                Timeout = provider.Timeout,
                MaxRetries = provider.MaxRetries,
                RetryDelay = provider.RetryDelay,
                CreatedAt = provider.CreatedAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Update a provider
    /// </summary>
    [HttpPatch("providers/{id}")]
    public async Task<ActionResult<ProviderResponse>> UpdateProvider(
        Guid id,
        [FromBody] CoreUpdateProviderRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var provider = await _providerService.UpdateProviderAsync(id, request, cancellationToken);
            if (provider == null)
                return NotFound(new { error = new { message = "Provider not found", type = "invalid_request_error" } });

            return Ok(new ProviderResponse
            {
                Id = provider.Id,
                Name = provider.Name,
                Type = provider.Type,
                BaseUrl = provider.BaseUrl,
                ApiVersion = provider.ApiVersion,
                IsEnabled = provider.IsEnabled,
                Priority = provider.Priority,
                Weight = provider.Weight,
                Timeout = provider.Timeout,
                MaxRetries = provider.MaxRetries,
                RetryDelay = provider.RetryDelay,
                CreatedAt = provider.CreatedAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Delete a provider
    /// </summary>
    [HttpDelete("providers/{id}")]
    public async Task<ActionResult> DeleteProvider(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _providerService.DeleteProviderAsync(id, cancellationToken);
            if (!result)
                return NotFound(new { error = new { message = "Provider not found", type = "invalid_request_error" } });

            return Ok(new { message = "Provider deleted successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Validate a provider configuration
    /// </summary>
    [HttpPost("providers/{id}/validate")]
    public async Task<ActionResult<ProviderValidationResult>> ValidateProvider(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _providerService.ValidateProviderAsync(id, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Refresh models from a provider
    /// </summary>
    [HttpPost("providers/{id}/models/refresh")]
    public async Task<ActionResult<List<ModelResponse>>> RefreshProviderModels(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var models = await _providerService.RefreshProviderModelsAsync(id, cancellationToken);
            return Ok(models.Select(m => new ModelResponse
            {
                Id = m.Id,
                Name = m.Name,
                ModelId = m.ModelId,
                ProviderId = m.ProviderId,
                Type = m.Type,
                ContextWindow = m.ContextWindow,
                MaxOutputTokens = m.MaxOutputTokens,
                SupportsStreaming = m.SupportsStreaming,
                SupportsFunctions = m.SupportsFunctions,
                SupportsVision = m.SupportsVision,
                SupportsJsonMode = m.SupportsJsonMode,
                IsEnabled = m.IsEnabled,
                IsDefault = m.IsDefault,
                InputPricePerMillion = m.InputPricePerMillion,
                OutputPricePerMillion = m.OutputPricePerMillion,
                CreatedAt = m.CreatedAt
            }).ToList());
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Get provider models
    /// </summary>
    [HttpGet("providers/{id}/models")]
    public async Task<ActionResult<List<ModelResponse>>> GetProviderModels(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var models = await _providerService.GetProviderModelsAsync(id, cancellationToken);
            return Ok(models.Select(m => new ModelResponse
            {
                Id = m.Id,
                Name = m.Name,
                ModelId = m.ModelId,
                ProviderId = m.ProviderId,
                Type = m.Type,
                ContextWindow = m.ContextWindow,
                MaxOutputTokens = m.MaxOutputTokens,
                SupportsStreaming = m.SupportsStreaming,
                SupportsFunctions = m.SupportsFunctions,
                SupportsVision = m.SupportsVision,
                SupportsJsonMode = m.SupportsJsonMode,
                IsEnabled = m.IsEnabled,
                IsDefault = m.IsDefault,
                InputPricePerMillion = m.InputPricePerMillion,
                OutputPricePerMillion = m.OutputPricePerMillion,
                CreatedAt = m.CreatedAt
            }).ToList());
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }

    /// <summary>
    /// Get provider health status
    /// </summary>
    [HttpGet("providers/{id}/health")]
    public async Task<ActionResult<CoreProviderHealthStatus>> GetProviderHealth(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var health = await _providerService.GetProviderHealthAsync(id, cancellationToken);
            return Ok(health);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = new { message = ex.Message, type = "internal_error" } });
        }
    }
}

// Response DTOs
public record ApiKeyResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string KeyPrefix { get; init; } = string.Empty;
    public string? PlainKey { get; init; }
    public bool IsEnabled { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public List<string> AllowedModels { get; init; } = new();
    public List<string> AllowedProviders { get; init; } = new();
    public Dictionary<string, object> RateLimits { get; init; } = new();
    public DateTime CreatedAt { get; init; }
}

public record ApiKeyListResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public string KeyPrefix { get; init; } = string.Empty;
    public bool IsEnabled { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public DateTime? LastUsedAt { get; init; }
    public long RequestCount { get; init; }
    public long TotalTokensUsed { get; init; }
    public DateTime CreatedAt { get; init; }
    public List<string> AllowedModels { get; init; } = new();
    public List<string> AllowedProviders { get; init; } = new();
}

public record ProviderResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public ProviderType Type { get; init; }
    public string BaseUrl { get; init; } = string.Empty;
    public string? ApiVersion { get; init; }
    public bool IsEnabled { get; init; }
    public int Priority { get; init; }
    public double Weight { get; init; }
    public TimeSpan Timeout { get; init; }
    public int MaxRetries { get; init; }
    public TimeSpan RetryDelay { get; init; }
    public DateTime CreatedAt { get; init; }
}

public record ModelResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string ModelId { get; init; } = string.Empty;
    public Guid ProviderId { get; init; }
    public ModelType Type { get; init; }
    public int ContextWindow { get; init; }
    public int MaxOutputTokens { get; init; }
    public bool SupportsStreaming { get; init; }
    public bool SupportsFunctions { get; init; }
    public bool SupportsVision { get; init; }
    public bool SupportsJsonMode { get; init; }
    public bool IsEnabled { get; init; }
    public bool IsDefault { get; init; }
    public decimal? InputPricePerMillion { get; init; }
    public decimal? OutputPricePerMillion { get; init; }
    public DateTime CreatedAt { get; init; }
}