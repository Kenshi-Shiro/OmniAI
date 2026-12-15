using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for RoutingRule entities
/// </summary>
public interface IRoutingRuleRepository : IRepository<RoutingRule>
{
    Task<IReadOnlyList<RoutingRule>> GetEnabledAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoutingRule>> GetByPriorityAsync(CancellationToken cancellationToken = default);
    Task<RoutingRule?> GetMatchingRuleAsync(string? modelType, string? providerType, string? requestPath, CancellationToken cancellationToken = default);
}