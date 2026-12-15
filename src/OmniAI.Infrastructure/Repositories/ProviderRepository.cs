using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// Provider repository implementation
/// </summary>
public class ProviderRepository : Repository<Provider>, IProviderRepository
{
    public ProviderRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<Provider?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(p => p.Name == name, cancellationToken);
    }

    public async Task<IReadOnlyList<Provider>> GetEnabledAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(p => p.IsEnabled).OrderByDescending(p => p.Priority).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Provider>> GetByTypeAsync(ProviderType type, CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(p => p.Type == type && p.IsEnabled).ToListAsync(cancellationToken);
    }

    public async Task<Provider?> GetWithModelsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(p => p.Models.Where(m => m.IsEnabled))
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}