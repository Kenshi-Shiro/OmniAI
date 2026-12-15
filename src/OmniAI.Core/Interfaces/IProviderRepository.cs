using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for Provider entities
/// </summary>
public interface IProviderRepository : IRepository<Provider>
{
    Task<Provider?> GetByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Provider>> GetEnabledAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Provider>> GetByTypeAsync(Enums.ProviderType type, CancellationToken cancellationToken = default);
    Task<Provider?> GetWithModelsAsync(Guid id, CancellationToken cancellationToken = default);
}