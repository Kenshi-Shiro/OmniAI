namespace OmniAI.Core.Interfaces;

/// <summary>
/// Unit of Work interface for transactional operations
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IProviderRepository Providers { get; }
    IModelRepository Models { get; }
    IRoutingRuleRepository RoutingRules { get; }
    IApiKeyRepository ApiKeys { get; }
    IRequestLogRepository RequestLogs { get; }
    ISettingsRepository Settings { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}