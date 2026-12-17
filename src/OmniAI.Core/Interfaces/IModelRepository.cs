using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for Model entities
/// </summary>
public interface IModelRepository : IRepository<Model>
{
    Task<IReadOnlyList<Model>> GetByProviderAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> GetByProviderIdAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> GetEnabledAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> GetEnabledByProviderAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> GetByTypeAsync(Enums.ModelType type, CancellationToken cancellationToken = default);
    Task<Model?> GetByModelIdAsync(Guid providerId, string modelId, CancellationToken cancellationToken = default);
    Task<Model?> GetByModelIdAsync(string modelId, CancellationToken cancellationToken = default);
    Task<Model?> GetDefaultModelAsync(Guid providerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Model>> SearchAsync(string query, CancellationToken cancellationToken = default);
}