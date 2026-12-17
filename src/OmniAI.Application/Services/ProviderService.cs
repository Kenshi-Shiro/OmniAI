using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Application.Services;

/// <summary>
/// Service for managing AI providers
/// </summary>
public class ProviderService : IProviderService
{
    private readonly IProviderRepository _providerRepository;
    private readonly IModelRepository _modelRepository;
    private readonly IProviderFactory _providerFactory;
    private readonly IUnitOfWork _unitOfWork;

    public ProviderService(
        IProviderRepository providerRepository,
        IModelRepository modelRepository,
        IProviderFactory providerFactory,
        IUnitOfWork unitOfWork)
    {
        _providerRepository = providerRepository;
        _modelRepository = modelRepository;
        _providerFactory = providerFactory;
        _unitOfWork = unitOfWork;
    }

    public async Task<Provider> CreateProviderAsync(CreateProviderRequest request, CancellationToken cancellationToken = default)
    {
        var provider = new Provider
        {
            Name = request.Name,
            Type = request.Type,
            BaseUrl = request.BaseUrl,
            ApiVersion = request.ApiVersion,
            IsEnabled = true,
            Priority = request.Priority,
            Weight = request.Weight,
            Timeout = request.Timeout ?? TimeSpan.FromSeconds(30),
            MaxRetries = request.MaxRetries ?? 3,
            RetryDelay = request.RetryDelay ?? TimeSpan.FromSeconds(1),
            CustomHeaders = request.CustomHeaders ?? new Dictionary<string, string>(),
            CustomParameters = request.CustomParameters ?? new Dictionary<string, object>()
        };

        // Encrypt API key if provided
        if (!string.IsNullOrEmpty(request.ApiKey))
        {
            // The encryption will be handled by the repository or a crypto service
            // For now, store as-is (will be encrypted by infrastructure)
            provider.ApiKey = request.ApiKey;
        }

        await _providerRepository.AddAsync(provider, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // If models are provided, create them
        if (request.Models != null && request.Models.Any())
        {
            foreach (var modelRequest in request.Models)
            {
                var model = new Model
                {
                    Name = modelRequest.Name,
                    ModelId = modelRequest.ModelId,
                    ProviderId = provider.Id,
                    Type = modelRequest.Type,
                    Description = modelRequest.Description,
                    ContextWindow = modelRequest.ContextWindow,
                    MaxOutputTokens = modelRequest.MaxOutputTokens,
                    SupportsStreaming = modelRequest.SupportsStreaming,
                    SupportsFunctions = modelRequest.SupportsFunctions,
                    SupportsVision = modelRequest.SupportsVision,
                    SupportsJsonMode = modelRequest.SupportsJsonMode,
                    IsEnabled = true,
                    IsDefault = modelRequest.IsDefault,
                    InputPricePerMillion = modelRequest.InputPricePerMillion,
                    OutputPricePerMillion = modelRequest.OutputPricePerMillion,
                    EmbeddingPricePerMillion = modelRequest.EmbeddingPricePerMillion,
                    Capabilities = modelRequest.Capabilities ?? new Dictionary<string, object>()
                };

                await _modelRepository.AddAsync(model, cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return provider;
    }

    public async Task<Provider?> GetProviderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _providerRepository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<Provider>> GetAllProvidersAsync(CancellationToken cancellationToken = default)
    {
        return await _providerRepository.GetAllAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Provider>> GetEnabledProvidersAsync(CancellationToken cancellationToken = default)
    {
        return await _providerRepository.GetEnabledAsync(cancellationToken);
    }

    public async Task<Provider?> UpdateProviderAsync(Guid id, UpdateProviderRequest request, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepository.GetByIdAsync(id, cancellationToken);
        if (provider == null)
            return null;

        if (!string.IsNullOrEmpty(request.Name))
            provider.Name = request.Name;

        if (!string.IsNullOrEmpty(request.BaseUrl))
            provider.BaseUrl = request.BaseUrl;

        if (request.ApiVersion != null)
            provider.ApiVersion = request.ApiVersion;

        if (request.IsEnabled.HasValue)
            provider.IsEnabled = request.IsEnabled.Value;

        if (request.Priority.HasValue)
            provider.Priority = request.Priority.Value;

        if (request.Weight.HasValue)
            provider.Weight = request.Weight.Value;

        if (request.Timeout.HasValue)
            provider.Timeout = request.Timeout.Value;

        if (request.MaxRetries.HasValue)
            provider.MaxRetries = request.MaxRetries.Value;

        if (request.RetryDelay.HasValue)
            provider.RetryDelay = request.RetryDelay.Value;

        if (request.CustomHeaders != null)
            provider.CustomHeaders = request.CustomHeaders;

        if (request.CustomParameters != null)
            provider.CustomParameters = request.CustomParameters;

        // Handle API key update
        if (!string.IsNullOrEmpty(request.ApiKey))
        {
            provider.ApiKey = request.ApiKey;
        }

        provider.UpdatedAt = DateTime.UtcNow;

        _providerRepository.Update(provider);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return provider;
    }

    public async Task<bool> DeleteProviderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepository.GetByIdAsync(id, cancellationToken);
        if (provider == null)
            return false;

        // Delete associated models first
        var models = await _modelRepository.GetByProviderIdAsync(id, cancellationToken);
        foreach (var model in models)
        {
            _modelRepository.Remove(model);
        }

        _providerRepository.Remove(provider);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<ProviderValidationResult> ValidateProviderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepository.GetByIdAsync(id, cancellationToken);
        if (provider == null)
        {
            return new ProviderValidationResult
            {
                IsValid = false,
                ErrorMessage = "Provider not found"
            };
        }

        var aiProvider = _providerFactory.CreateProvider(provider);
        return await aiProvider.ValidateConfigurationAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Model>> RefreshProviderModelsAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepository.GetByIdAsync(providerId, cancellationToken);
        if (provider == null)
            throw new ArgumentException("Provider not found");

        var aiProvider = _providerFactory.CreateProvider(provider);
        var models = await aiProvider.ListModelsAsync(cancellationToken);

        // Update or create models in database
        var existingModels = await _modelRepository.GetByProviderIdAsync(providerId, cancellationToken);
        var existingModelDict = existingModels.ToDictionary(m => m.ModelId, m => m);

        foreach (var model in models)
        {
            if (existingModelDict.TryGetValue(model.ModelId, out var existingModel))
            {
                // Update existing model
                existingModel.Name = model.Name;
                existingModel.Type = model.Type;
                existingModel.ContextWindow = model.ContextWindow;
                existingModel.MaxOutputTokens = model.MaxOutputTokens;
                existingModel.SupportsStreaming = model.SupportsStreaming;
                existingModel.SupportsFunctions = model.SupportsFunctions;
                existingModel.SupportsVision = model.SupportsVision;
                existingModel.SupportsJsonMode = model.SupportsJsonMode;
                existingModel.Capabilities = model.Capabilities;
                existingModel.UpdatedAt = DateTime.UtcNow;
                _modelRepository.Update(existingModel);
            }
            else
            {
                // Add new model
                model.ProviderId = providerId;
                model.CreatedAt = DateTime.UtcNow;
                model.UpdatedAt = DateTime.UtcNow;
                await _modelRepository.AddAsync(model, cancellationToken);
            }
        }

        // Optionally disable models that no longer exist in provider
        var fetchedModelIds = models.Select(m => m.ModelId).ToHashSet();
        foreach (var existingModel in existingModels)
        {
            if (!fetchedModelIds.Contains(existingModel.ModelId))
            {
                existingModel.IsEnabled = false;
                existingModel.UpdatedAt = DateTime.UtcNow;
                _modelRepository.Update(existingModel);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return models;
    }

    public async Task<IReadOnlyList<Model>> GetProviderModelsAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _modelRepository.GetByProviderIdAsync(providerId, cancellationToken);
    }

    public async Task<ProviderHealthStatus> GetProviderHealthAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var provider = await _providerRepository.GetByIdAsync(id, cancellationToken);
        if (provider == null)
        {
            return new ProviderHealthStatus
            {
                ProviderId = id,
                IsHealthy = false,
                ErrorMessage = "Provider not found"
            };
        }

        var aiProvider = _providerFactory.CreateProvider(provider);
        var isHealthy = await aiProvider.IsHealthyAsync(cancellationToken);

        return new ProviderHealthStatus
        {
            ProviderId = id,
            ProviderName = provider.Name,
            IsHealthy = isHealthy,
            CheckedAt = DateTime.UtcNow,
            ErrorMessage = isHealthy ? null : "Health check failed"
        };
    }
}

/// <summary>
/// Interface for provider service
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
    public ProviderType Type { get; init; }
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