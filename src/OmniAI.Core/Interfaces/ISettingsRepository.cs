using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for Settings entities
/// </summary>
public interface ISettingsRepository : IRepository<Settings>
{
    Task<Settings?> GetByKeyAsync(string key, CancellationToken cancellationToken = default);
    Task<T?> GetValueAsync<T>(string key, T? defaultValue = default, CancellationToken cancellationToken = default);
    Task SetValueAsync<T>(string key, T value, string? description = null, bool isEncrypted = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Settings>> GetAllAsync(CancellationToken cancellationToken = default);
}