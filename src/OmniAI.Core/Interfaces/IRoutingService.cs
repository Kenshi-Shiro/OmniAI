using OmniAI.Core.Enums;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Routing service interface for intelligent request routing
/// </summary>
public interface IRoutingService
{
    /// <summary>
    /// Resolves the best provider and model for a request
    /// </summary>
    Task<RoutingResult> ResolveAsync(RoutingContext context, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all available routing rules
    /// </summary>
    Task<IReadOnlyList<RoutingRule>> GetRulesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a new routing rule
    /// </summary>
    Task<RoutingRule> CreateRuleAsync(RoutingRule rule, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing routing rule
    /// </summary>
    Task<RoutingRule> UpdateRuleAsync(RoutingRule rule, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a routing rule
    /// </summary>
    Task DeleteRuleAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reorders routing rules by priority
    /// </summary>
    Task ReorderRulesAsync(IReadOnlyList<Guid> ruleIds, CancellationToken cancellationToken = default);
}

/// <summary>
/// Routing context for request resolution
/// </summary>
public class RoutingContext
{
    public string? RequestPath { get; set; }
    public string? ModelType { get; set; }
    public string? ProviderType { get; set; }
    public string? ModelName { get; set; }
    public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<string, object>? CustomConditions { get; set; }
    public Guid? ApiKeyId { get; set; }
}

/// <summary>
/// Routing resolution result
/// </summary>
public class RoutingResult
{
    public bool Success { get; set; }
    public Guid? ProviderId { get; set; }
    public Guid? ModelId { get; set; }
    public string? ProviderName { get; set; }
    public string? ModelName { get; set; }
    public IReadOnlyList<FailoverOption> FailoverOptions { get; set; } = Array.Empty<FailoverOption>();
    public string? ErrorMessage { get; set; }
    public RoutingStrategy StrategyUsed { get; set; }
}

/// <summary>
/// Failover option for routing
/// </summary>
public class FailoverOption
{
    public Guid ProviderId { get; set; }
    public Guid ModelId { get; set; }
    public string ProviderName { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public int Priority { get; set; }
}