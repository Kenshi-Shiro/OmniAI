using System.Security.Cryptography;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Application.Services;

/// <summary>
/// Service for managing API keys for the gateway
/// </summary>
public class ApiKeyService : IApiKeyService
{
    private readonly IApiKeyRepository _apiKeyRepository;
    private readonly ICryptoService _cryptoService;
    private readonly IUnitOfWork _unitOfWork;

    public ApiKeyService(
        IApiKeyRepository apiKeyRepository,
        ICryptoService cryptoService,
        IUnitOfWork unitOfWork)
    {
        _apiKeyRepository = apiKeyRepository;
        _cryptoService = cryptoService;
        _unitOfWork = unitOfWork;
    }

    public async Task<ApiKey> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken cancellationToken = default)
    {
        // Generate a new API key
        var plainKey = _cryptoService.GenerateApiKey("omni");
        var keyHash = _cryptoService.Hash(plainKey);
        var keyPrefix = plainKey.Substring(0, Math.Min(8, plainKey.Length));

        var apiKey = new ApiKey
        {
            Name = request.Name,
            Description = request.Description,
            KeyHash = keyHash,
            KeyPrefix = keyPrefix,
            IsEnabled = true,
            ExpiresAt = request.ExpiresAt,
            AllowedModels = request.AllowedModels ?? new List<string>(),
            AllowedProviders = request.AllowedProviders ?? new List<string>(),
            RateLimits = request.RateLimits ?? new Dictionary<string, object>(),
            PlainKey = plainKey // Only returned once on creation
        };

        await _apiKeyRepository.AddAsync(apiKey, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return apiKey;
    }

    public async Task<ApiKey?> GetApiKeyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _apiKeyRepository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ApiKey>> GetAllApiKeysAsync(CancellationToken cancellationToken = default)
    {
        return await _apiKeyRepository.GetAllAsync(cancellationToken);
    }

    public async Task<ApiKey?> UpdateApiKeyAsync(Guid id, UpdateApiKeyRequest request, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(id, cancellationToken);
        if (apiKey == null)
            return null;

        if (!string.IsNullOrEmpty(request.Name))
            apiKey.Name = request.Name;

        if (request.Description != null)
            apiKey.Description = request.Description;

        if (request.IsEnabled.HasValue)
            apiKey.IsEnabled = request.IsEnabled.Value;

        if (request.ExpiresAt.HasValue)
            apiKey.ExpiresAt = request.ExpiresAt.Value;

        if (request.AllowedModels != null)
            apiKey.AllowedModels = request.AllowedModels;

        if (request.AllowedProviders != null)
            apiKey.AllowedProviders = request.AllowedProviders;

        if (request.RateLimits != null)
            apiKey.RateLimits = request.RateLimits;

        apiKey.UpdatedAt = DateTime.UtcNow;

        _apiKeyRepository.Update(apiKey);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return apiKey;
    }

    public async Task<bool> RevokeApiKeyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(id, cancellationToken);
        if (apiKey == null)
            return false;

        apiKey.IsEnabled = false;
        apiKey.RevokedAt = DateTime.UtcNow;
        apiKey.UpdatedAt = DateTime.UtcNow;

        _apiKeyRepository.Update(apiKey);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteApiKeyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(id, cancellationToken);
        if (apiKey == null)
            return false;

        _apiKeyRepository.Remove(apiKey);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<ApiKey?> ValidateApiKeyAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(apiKey))
            return null;

        // Extract prefix (first 8 chars)
        var prefix = apiKey.Length >= 8 ? apiKey.Substring(0, 8) : apiKey;
        
        // Find by prefix first (faster)
        var candidate = await _apiKeyRepository.GetByKeyPrefixAsync(prefix, cancellationToken);
        if (candidate == null)
            return null;

        // Verify full hash
        var hash = _cryptoService.Hash(apiKey);
        if (!_cryptoService.VerifyHash(apiKey, candidate.KeyHash))
            return null;

        // Check if enabled and not expired
        if (!candidate.IsEnabled)
            return null;

        if (candidate.ExpiresAt.HasValue && candidate.ExpiresAt.Value <= DateTime.UtcNow)
            return null;

        if (candidate.RevokedAt.HasValue)
            return null;

        // Update usage stats
        await _apiKeyRepository.UpdateLastUsedAsync(candidate.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return candidate;
    }

    public async Task<bool> IsModelAllowedAsync(Guid apiKeyId, string modelId, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(apiKeyId, cancellationToken);
        if (apiKey == null)
            return false;

        // If no restrictions, allow all
        if (apiKey.AllowedModels.Count == 0)
            return true;

        return apiKey.AllowedModels.Contains(modelId, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<bool> IsProviderAllowedAsync(Guid apiKeyId, string providerName, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(apiKeyId, cancellationToken);
        if (apiKey == null)
            return false;

        // If no restrictions, allow all
        if (apiKey.AllowedProviders.Count == 0)
            return true;

        return apiKey.AllowedProviders.Contains(providerName, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<ApiKeyUsageStats> GetUsageStatsAsync(Guid apiKeyId, CancellationToken cancellationToken = default)
    {
        var apiKey = await _apiKeyRepository.GetByIdAsync(apiKeyId, cancellationToken);
        if (apiKey == null)
            throw new ArgumentException("API key not found");

        return new ApiKeyUsageStats
        {
            ApiKeyId = apiKey.Id,
            Name = apiKey.Name,
            RequestCount = apiKey.RequestCount,
            TotalTokensUsed = apiKey.TotalTokensUsed,
            LastUsedAt = apiKey.LastUsedAt,
            CreatedAt = apiKey.CreatedAt,
            IsEnabled = apiKey.IsEnabled,
            ExpiresAt = apiKey.ExpiresAt
        };
    }

    public async Task<IReadOnlyList<ApiKey>> GetExpiredApiKeysAsync(CancellationToken cancellationToken = default)
    {
        return await _apiKeyRepository.GetExpiredAsync(cancellationToken);
    }

    public async Task<int> CleanupExpiredApiKeysAsync(CancellationToken cancellationToken = default)
    {
        var expiredKeys = await _apiKeyRepository.GetExpiredAsync(cancellationToken);
        var count = 0;

        foreach (var key in expiredKeys)
        {
            key.IsEnabled = false;
            key.RevokedAt = DateTime.UtcNow;
            _apiKeyRepository.Update(key);
            count++;
        }

        if (count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return count;
    }
}

/// <summary>
/// Interface for API key service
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