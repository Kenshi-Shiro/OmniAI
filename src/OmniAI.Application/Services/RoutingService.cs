using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Application.Services;

/// <summary>
/// Service for routing requests to appropriate providers based on rules
/// </summary>
public class RoutingService : IRoutingService
{
    private readonly IProviderRepository _providerRepository;
    private readonly IModelRepository _modelRepository;
    private readonly IRoutingRuleRepository _routingRuleRepository;
    private readonly IProviderFactory _providerFactory;

    public RoutingService(
        IProviderRepository providerRepository,
        IModelRepository modelRepository,
        IRoutingRuleRepository routingRuleRepository,
        IProviderFactory providerFactory)
    {
        _providerRepository = providerRepository;
        _modelRepository = modelRepository;
        _routingRuleRepository = routingRuleRepository;
        _providerFactory = providerFactory;
    }

    public async Task<RoutingResult> RouteAsync(RoutingRequest request, CancellationToken cancellationToken = default)
    {
        // Get all enabled providers
        var providers = await _providerRepository.GetEnabledAsync(cancellationToken);
        if (!providers.Any())
        {
            return new RoutingResult
            {
                Success = false,
                ErrorMessage = "No enabled providers available"
            };
        }

        // Get routing rules ordered by priority
        var rules = await _routingRuleRepository.GetEnabledAsync(cancellationToken);
        var orderedRules = rules.OrderByDescending(r => r.Priority).ToList();

        // Apply routing rules
        foreach (var rule in orderedRules)
        {
            if (MatchesRule(request, rule))
            {
                if (rule.TargetProviderId.HasValue)
                {
                    var targetProvider = providers.FirstOrDefault(p => p.Id == rule.TargetProviderId.Value);
                    if (targetProvider != null && targetProvider.IsEnabled)
                    {
                        return new RoutingResult
                        {
                            Success = true,
                            ProviderId = targetProvider.Id,
                            Provider = targetProvider,
                            ModelId = rule.TargetModelId?.ToString() ?? request.Model,
                            Strategy = rule.Strategy,
                            MatchedRuleId = rule.Id
                        };
                    }
                }
            }
        }

        // No rule matched, use default strategy
        return await ApplyDefaultStrategyAsync(request, providers, cancellationToken);
    }

    public async Task<RoutingResult> RouteWithFallbackAsync(RoutingRequest request, CancellationToken cancellationToken = default)
    {
        var result = await RouteAsync(request, cancellationToken);
        
        if (!result.Success)
            return result;

        // Get all providers for fallback
        var providers = await _providerRepository.GetEnabledAsync(cancellationToken);
        
        // Try fallback providers based on priority/weight
        var fallbackProviders = providers
            .Where(p => p.Id != result.ProviderId)
            .OrderByDescending(p => p.Priority)
            .ThenByDescending(p => p.Weight)
            .Select(p => p.Id)
            .ToList();
        
        return result with { FallbackProviders = fallbackProviders };
    }

    private async Task<RoutingResult> ApplyDefaultStrategyAsync(RoutingRequest request, IReadOnlyList<Provider> providers, CancellationToken cancellationToken)
    {
        // Filter providers that support the requested model
        var modelProviders = new List<Provider>();
        
        foreach (var provider in providers)
        {
            var models = await _modelRepository.GetByProviderIdAsync(provider.Id, cancellationToken);
            if (models.Any(m => m.ModelId.Equals(request.Model, StringComparison.OrdinalIgnoreCase) && m.IsEnabled))
            {
                modelProviders.Add(provider);
            }
        }

        if (!modelProviders.Any())
        {
            return new RoutingResult
            {
                Success = false,
                ErrorMessage = $"No provider supports model: {request.Model}"
            };
        }

        // Apply weighted round-robin based on provider weights
        var totalWeight = modelProviders.Sum(p => p.Weight);
        var random = new Random();
        var randomValue = random.NextDouble() * totalWeight;
        
        var cumulativeWeight = 0.0;
        foreach (var provider in modelProviders.OrderByDescending(p => p.Priority))
        {
            cumulativeWeight += provider.Weight;
            if (randomValue <= cumulativeWeight)
            {
                return new RoutingResult
                {
                    Success = true,
                    ProviderId = provider.Id,
                    Provider = provider,
                    ModelId = request.Model,
                    Strategy = RoutingStrategy.Weighted
                };
            }
        }

        // Fallback to first provider
        var fallbackProvider = modelProviders.OrderByDescending(p => p.Priority).First();
        return new RoutingResult
        {
            Success = true,
            ProviderId = fallbackProvider.Id,
            Provider = fallbackProvider,
            ModelId = request.Model,
            Strategy = RoutingStrategy.Priority
        };
    }

    private bool MatchesRule(RoutingRequest request, RoutingRule rule)
    {
        // Check model type filter
        if (!string.IsNullOrEmpty(rule.ModelTypeFilter))
        {
            if (!MatchesPattern(request.Model, rule.ModelTypeFilter))
                return false;
        }

        // Check provider type filter
        if (!string.IsNullOrEmpty(rule.ProviderTypeFilter))
        {
            // We'd need to check the provider type, but we only have model name in request
            // This would need additional context
        }

        // Check custom conditions
        if (rule.CustomConditions != null && rule.CustomConditions.Any())
        {
            foreach (var condition in rule.CustomConditions)
            {
                if (!EvaluateCondition(request, condition.Key, condition.Value?.ToString() ?? ""))
                    return false;
            }
        }

        return true;
    }

    private bool MatchesPattern(string input, string pattern)
    {
        if (pattern == "*")
            return true;

        if (pattern.Contains('*'))
        {
            var regexPattern = "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*") + "$";
            return System.Text.RegularExpressions.Regex.IsMatch(input, regexPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        return input.Equals(pattern, StringComparison.OrdinalIgnoreCase);
    }

    private bool EvaluateCondition(RoutingRequest request, string key, string expectedValue)
    {
        var value = key.ToLowerInvariant() switch
        {
            "model" => request.Model,
            "userid" => request.UserId ?? "",
            "apikey" => request.ApiKeyId ?? "",
            "temperature" => request.Temperature?.ToString() ?? "",
            "maxtokens" => request.MaxTokens?.ToString() ?? "",
            _ => ""
        };

        // Simple equals check for now
        return value.Equals(expectedValue, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Interface for routing service
/// </summary>
public interface IRoutingService
{
    Task<RoutingResult> RouteAsync(RoutingRequest request, CancellationToken cancellationToken = default);
    Task<RoutingResult> RouteWithFallbackAsync(RoutingRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Routing request
/// </summary>
public record RoutingRequest
{
    public string Model { get; init; } = string.Empty;
    public string? UserId { get; init; }
    public string? ApiKeyId { get; init; }
    public double? Temperature { get; init; }
    public int? MaxTokens { get; init; }
    public Dictionary<string, object>? Metadata { get; init; }
}

/// <summary>
/// Routing result
/// </summary>
public record RoutingResult
{
    public bool Success { get; init; }
    public Guid? ProviderId { get; init; }
    public Provider? Provider { get; init; }
    public string? ModelId { get; init; }
    public RoutingStrategy Strategy { get; init; }
    public Guid? MatchedRuleId { get; init; }
    public List<Guid> FallbackProviders { get; init; } = new();
    public string? ErrorMessage { get; init; }
}