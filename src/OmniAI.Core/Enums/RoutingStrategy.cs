namespace OmniAI.Core.Enums;

/// <summary>
/// Request routing strategies
/// </summary>
public enum RoutingStrategy
{
    Priority = 1,
    RoundRobin = 2,
    LatencyBased = 3,
    CostOptimized = 4,
    Failover = 5,
    Weighted = 6
}