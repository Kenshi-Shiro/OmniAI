using System.Collections.Generic;
using System.Threading.Tasks;
using OmniAI.Core.Enums;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Service interface for AI provider management
/// </summary>
public interface IProviderService
{
    Task<Provider> CreateProviderAsync(CreateProviderRequest request, CancellationToken cancellationToken = default);
    Task<Provider?> GetProviderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Provider>> GetAllProvidersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Provider>> GetEnabledProvidersAsync(CancellationToken cancellationToken = default);
    Task<Provider?> UpdateProviderAsync(Guid id, UpdateProviderRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteProviderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProviderValidationResult> ValidateProviderAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> RefreshProviderModelsAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> GetProviderModelsAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<ProviderHealthStatus> GetProviderHealthAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Request to create a new provider
/// </summary>
public record CreateProviderRequest
{
    public string Name { get; init; } = string.Empty;
    public Enums.ProviderType Type { get; init; }
    public string BaseUrl { get; init; } = string.Empty;
    public string? ApiVersion { get; init; }
    public string? ApiKey { get; init; }
    public int Priority { get; init; } = 0;
    public double Weight { get; init; } = 1.0;
    public TimeSpan? Timeout { get; init; }
    public int? MaxRetries { get; init; }
    public TimeSpan? RetryDelay { get; init; }
    public Dictionary<string, string> CustomHeaders { get; init; } = new();
    public Dictionary<string, object> CustomParameters { get; init; } = new();
    public List<CreateModelRequest>? Models { get; init; }
}

/// <summary>
/// Request to update a provider
/// </summary>
public record UpdateProviderRequest
{
    public string? Name { get; init; }
    public string? BaseUrl { get; init; }
    public string? ApiVersion { get; init; }
    public string? ApiKey { get; init; }
    public bool? IsEnabled { get; init; }
    public int? Priority { get; init; }
    public double? Weight { get; init; }
    public TimeSpan? Timeout { get; init; }
    public int? MaxRetries { get; init; }
    public TimeSpan? RetryDelay { get; init; }
    public Dictionary<string, string>? CustomHeaders { get; init; }
    public Dictionary<string, object>? CustomParameters { get; init; }
}

/// <summary>
/// Request to create a model for a provider
/// </summary>
public record CreateModelRequest
{
    public string Name { get; init; } = string.Empty;
    public string ModelId { get; init; } = string.Empty;
    public ModelType Type { get; init; } = ModelType.Chat;
    public string? Description { get; init; }
    public int ContextWindow { get; init; } = 4096;
    public int MaxOutputTokens { get; init; } = 4096;
    public bool SupportsStreaming { get; init; } = true;
    public bool SupportsFunctions { get; init; } = false;
    public bool SupportsVision { get; init; } = false;
    public bool SupportsJsonMode { get; init; } = false;
    public bool IsDefault { get; init; } = false;
    public decimal? InputPricePerMillion { get; init; }
    public decimal? OutputPricePerMillion { get; init; }
    public decimal? EmbeddingPricePerMillion { get; init; }
    public Dictionary<string, object> Capabilities { get; init; } = new();
}

/// <summary>
/// Provider health status
/// </summary>
public record ProviderHealthStatus
{
    public Guid ProviderId { get; init; }
    public string ProviderName { get; init; } = string.Empty;
    public bool IsHealthy { get; init; }
    public DateTime CheckedAt { get; init; }
    public string? ErrorMessage { get; init; }
}