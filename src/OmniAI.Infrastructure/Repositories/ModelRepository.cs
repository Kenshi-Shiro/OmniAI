using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// Model repository implementation
/// </summary>
public class ModelRepository : Repository<Model>, IModelRepository
{
    public ModelRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Model>> GetByProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(m => m.ProviderId == providerId && m.IsEnabled).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> GetByProviderIdAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(m => m.ProviderId == providerId).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> GetEnabledByProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(m => m.ProviderId == providerId && m.IsEnabled).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> GetEnabledAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(m => m.IsEnabled).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> GetByTypeAsync(ModelType type, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(m => m.Type == type && m.IsEnabled).ToListAsync(cancellationToken);
    }

    public async Task<Model?> GetByModelIdAsync(Guid providerId, string modelId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(m => m.ProviderId == providerId && m.ModelId == modelId, cancellationToken);
    }

    public async Task<Model?> GetByModelIdAsync(string modelId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(m => m.ModelId == modelId, cancellationToken);
    }

    public async Task<Model?> GetDefaultModelAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(m => m.ProviderId == providerId && m.IsDefault && m.IsEnabled, cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var lowerQuery = query.ToLowerInvariant();
        return await _dbSet
            .Where(m => m.IsEnabled && (m.Name.ToLower().Contains(lowerQuery) || m.ModelId.ToLower().Contains(lowerQuery) || (m.Description != null && m.Description.ToLower().Contains(lowerQuery))))
            .ToListAsync(cancellationToken);
    }
}