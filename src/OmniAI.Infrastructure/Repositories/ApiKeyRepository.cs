using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// API key repository implementation
/// </summary>
public class ApiKeyRepository : Repository<ApiKey>, IApiKeyRepository
{
    public ApiKeyRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<ApiKey?> GetByKeyHashAsync(string keyHash, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(k => k.KeyHash == keyHash, cancellationToken);
    }

    public async Task<ApiKey?> GetByKeyPrefixAsync(string keyPrefix, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(k => k.KeyPrefix == keyPrefix, cancellationToken);
    }

    public async Task<IReadOnlyList<ApiKey>> GetEnabledAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(k => k.IsEnabled && (k.ExpiresAt == null || k.ExpiresAt > DateTime.UtcNow)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApiKey>> GetActiveKeysAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(k => k.IsEnabled && (k.ExpiresAt == null || k.ExpiresAt > DateTime.UtcNow)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApiKey>> GetExpiredAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(k => k.ExpiresAt != null && k.ExpiresAt <= DateTime.UtcNow).ToListAsync(cancellationToken);
    }

    public async Task UpdateUsageAsync(Guid id, long tokensUsed, CancellationToken cancellationToken = default)
    {
        var apiKey = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (apiKey != null)
        {
            apiKey.TotalTokensUsed += tokensUsed;
            apiKey.RequestCount++;
            _dbSet.Update(apiKey);
        }
    }

    public async Task UpdateLastUsedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var apiKey = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (apiKey != null)
        {
            apiKey.LastUsedAt = DateTime.UtcNow;
            _dbSet.Update(apiKey);
        }
    }
}