using System.Collections.Generic;
using System.Threading.Tasks;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Service interface for API key management
/// </summary>
public interface IApiKeyService
{
    Task<ApiKey> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken cancellationToken = default);
    Task<ApiKey?> GetApiKeyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiKey>> GetAllApiKeysAsync(CancellationToken cancellationToken = default);
    Task<ApiKey?> UpdateApiKeyAsync(Guid id, UpdateApiKeyRequest request, CancellationToken cancellationToken = default);
    Task<bool> RevokeApiKeyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> DeleteApiKeyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApiKey?> ValidateApiKeyAsync(string apiKey, CancellationToken cancellationToken = default);
    Task<bool> IsModelAllowedAsync(Guid apiKeyId, string modelId, CancellationToken cancellationToken = default);
    Task<bool> IsProviderAllowedAsync(Guid apiKeyId, string providerName, CancellationToken cancellationToken = default);
    Task<ApiKeyUsageStats> GetUsageStatsAsync(Guid apiKeyId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiKey>> GetExpiredApiKeysAsync(CancellationToken cancellationToken = default);
    Task<int> CleanupExpiredApiKeysAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Request to create a new API key
/// </summary>
public record CreateApiKeyRequest
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public List<string> AllowedModels { get; init; } = new();
    public List<string> AllowedProviders { get; init; } = new();
    public Dictionary<string, object> RateLimits { get; init; } = new();
}

/// <summary>
/// Request to update an API key
/// </summary>
public record UpdateApiKeyRequest
{
    public string? Name { get; init; }
    public string? Description { get; init; }
    public bool? IsEnabled { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public List<string>? AllowedModels { get; init; }
    public List<string>? AllowedProviders { get; init; }
    public Dictionary<string, object>? RateLimits { get; init; }
}

/// <summary>
/// API key usage statistics
/// </summary>
public record ApiKeyUsageStats
{
    public Guid ApiKeyId { get; init; }
    public string Name { get; init; } = string.Empty;
    public long RequestCount { get; init; }
    public long TotalTokensUsed { get; init; }
    public DateTime? LastUsedAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool IsEnabled { get; init; }
    public DateTime? ExpiresAt { get; init; }
}