using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Repository interface for RequestLog entities
/// </summary>
public interface IRequestLogRepository : IRepository<RequestLog>
{
    Task<IReadOnlyList<RequestLog>> GetByApiKeyAsync(Guid apiKeyId, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RequestLog>> GetByProviderAsync(string providerName, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RequestLog>> GetByModelAsync(string modelName, DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RequestLog>> GetErrorsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<long> GetTotalRequestsAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<long> GetTotalTokensAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<decimal> GetTotalCostAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task<double> GetAverageLatencyAsync(DateTime? from = null, DateTime? to = null, CancellationToken cancellationToken = default);
    Task DeleteOlderThanAsync(DateTime cutoff, CancellationToken cancellationToken = default);
}