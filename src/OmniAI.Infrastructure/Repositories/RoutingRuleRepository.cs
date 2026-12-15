using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// Routing rule repository implementation
/// </summary>
public class RoutingRuleRepository : Repository<RoutingRule>, IRoutingRuleRepository
{
    public RoutingRuleRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<RoutingRule>> GetEnabledAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.Where(r => r.IsEnabled).OrderByDescending(r => r.Priority).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RoutingRule>> GetByPriorityAsync(CancellationToken cancellationToken = default)
    {
        return await _dbSet.OrderByDescending(r => r.Priority).ToListAsync(cancellationToken);
    }

    public async Task<RoutingRule?> GetMatchingRuleAsync(string? modelType, string? providerType, string? requestPath, CancellationToken cancellationToken = default)
    {
        var rules = await _dbSet
            .Where(r => r.IsEnabled)
            .OrderByDescending(r => r.Priority)
            .ToListAsync(cancellationToken);

        foreach (var rule in rules)
        {
            if (MatchesRule(rule, modelType, providerType, requestPath))
            {
                return rule;
            }
        }

        return null;
    }

    private static bool MatchesRule(RoutingRule rule, string? modelType, string? providerType, string? requestPath)
    {
        if (!string.IsNullOrEmpty(rule.ModelTypeFilter) && rule.ModelTypeFilter != modelType)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(rule.ProviderTypeFilter) && rule.ProviderTypeFilter != providerType)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(rule.RequestPathFilter) && requestPath != null)
        {
            if (!requestPath.StartsWith(rule.RequestPathFilter.TrimEnd('*'), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        // Custom conditions matching would be implemented here
        // For now, we just check the basic filters

        return true;
    }
}