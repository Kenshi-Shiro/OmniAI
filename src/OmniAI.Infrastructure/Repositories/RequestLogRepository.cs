using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// Request log repository implementation
/// </summary>
public class RequestLogRepository : Repository<RequestLog>, IRequestLogRepository
{
    public RequestLogRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<RequestLog>> GetByApiKeyAsync(Guid apiKeyId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(r => r.ApiKeyId == apiKeyId);
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.OrderByDescending(r => r.Timestamp).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RequestLog>> GetByProviderAsync(string providerName, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(r => r.ProviderName == providerName);
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.OrderByDescending(r => r.Timestamp).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RequestLog>> GetByModelAsync(string modelName, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(r => r.Model == modelName);
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.OrderByDescending(r => r.Timestamp).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RequestLog>> GetErrorsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.Where(r => r.IsError);
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.OrderByDescending(r => r.Timestamp).ToListAsync(cancellationToken);
    }

    public async Task<long> GetTotalRequestsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.LongCountAsync(cancellationToken);
    }

    public async Task<long> GetTotalTokensAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.SumAsync(r => r.PromptTokens + r.CompletionTokens, cancellationToken);
    }

    public async Task<decimal> GetTotalCostAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        return await query.SumAsync(r => r.EstimatedCost ?? 0, cancellationToken);
    }

    public async Task<double> GetAverageLatencyAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default)
    {
        var query = _dbSet.AsQueryable();
        
        if (from.HasValue)
            query = query.Where(r => r.Timestamp >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.Timestamp <= to.Value);

        var avg = await query.AverageAsync(r => r.LatencyMs, cancellationToken);
        return avg;
    }

    public async Task DeleteOlderThanAsync(DateTime cutoff, CancellationToken cancellationToken = default)
    {
        var logs = await _dbSet.Where(r => r.Timestamp < cutoff).ToListAsync(cancellationToken);
        if (logs.Count > 0)
        {
            _dbSet.RemoveRange(logs);
        }
    }
}