using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Infrastructure.Data;
using OmniAI.Infrastructure.Repositories;

namespace OmniAI.Infrastructure.Data;

/// <summary>
/// Unit of Work implementation
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly OmniAIDbContext _context;
    private IProviderRepository? _providers;
    private IModelRepository? _models;
    private IRoutingRuleRepository? _routingRules;
    private IApiKeyRepository? _apiKeys;
    private IRequestLogRepository? _requestLogs;
    private ISettingsRepository? _settings;

    public UnitOfWork(OmniAIDbContext context)
    {
        _context = context;
    }

    public IProviderRepository Providers => _providers ??= new ProviderRepository(_context);
    public IModelRepository Models => _models ??= new ModelRepository(_context);
    public IRoutingRuleRepository RoutingRules => _routingRules ??= new RoutingRuleRepository(_context);
    public IApiKeyRepository ApiKeys => _apiKeys ??= new ApiKeyRepository(_context);
    public IRequestLogRepository RequestLogs => _requestLogs ??= new RequestLogRepository(_context);
    public ISettingsRepository Settings => _settings ??= new SettingsRepository(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _context.Database.CommitTransactionAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _context.Database.RollbackTransactionAsync(cancellationToken);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}