using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;

namespace OmniAI.Infrastructure.Repositories;

/// <summary>
/// Settings repository implementation
/// </summary>
public class SettingsRepository : Repository<Settings>, ISettingsRepository
{
    public SettingsRepository(OmniAIDbContext context) : base(context)
    {
    }

    public async Task<Settings?> GetByKeyAsync(string key, CancellationToken cancellationToken = default)
    {
        return await _dbSet.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
    }

    public async Task<T?> GetValueAsync<T>(string key, T? defaultValue = default, CancellationToken cancellationToken = default)
    {
        var setting = await GetByKeyAsync(key, cancellationToken);
        if (setting == null || string.IsNullOrEmpty(setting.Value))
        {
            return defaultValue;
        }

        try
        {
            return (T)Convert.ChangeType(setting.Value, typeof(T));
        }
        catch
        {
            return defaultValue;
        }
    }

    public async Task SetValueAsync<T>(string key, T value, string? description = null, bool isEncrypted = false, CancellationToken cancellationToken = default)
    {
        var setting = await GetByKeyAsync(key, cancellationToken);
        var stringValue = value?.ToString() ?? string.Empty;

        if (setting == null)
        {
            setting = new Settings
            {
                Key = key,
                Value = stringValue,
                Type = typeof(T).Name.ToLower(),
                Description = description,
                IsEncrypted = isEncrypted
            };
            await _dbSet.AddAsync(setting, cancellationToken);
        }
        else
        {
            setting.Value = stringValue;
            setting.Description = description ?? setting.Description;
            setting.IsEncrypted = isEncrypted;
            _dbSet.Update(setting);
        }
    }
}