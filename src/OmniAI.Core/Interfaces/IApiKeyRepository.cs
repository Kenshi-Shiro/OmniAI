using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for ApiKey entities
/// </summary>
public interface IApiKeyRepository : IRepository<ApiKey>
{
    Task<ApiKey?> GetByKeyHashAsync(string keyHash, CancellationToken cancellationToken = default);
    Task<ApiKey?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiKey>> GetEnabledAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiKey>> GetActiveKeysAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApiKey>> GetExpiredAsync(CancellationToken cancellationToken = default);
    Task UpdateUsageAsync(Guid id, long tokensUsed, CancellationToken cancellationToken = default);
    Task UpdateLastUsedAsync(Guid id, CancellationToken cancellationToken = default);
}