using System.Collections.Generic;
using System.Threading.Tasks;
using OmniAI.Core.Models;

namespace OmniAI.Core.Interfaces;

/// <summary>
/// Gateway service interface for the local API gateway
/// </summary>
public interface IGatewayService
{
    /// <summary>
    /// Starts the gateway server
    /// </summary>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops the gateway server
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the gateway is running
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Gets the gateway base URL
    /// </summary>
    string BaseUrl { get; }

    /// <summary>
    /// Gets the gateway port
    /// </summary>
    int Port { get; }

    /// <summary>
    /// Reloads gateway configuration
    /// </summary>
    Task ReloadConfigurationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets gateway statistics
    /// </summary>
    Task<GatewayStats> GetStatsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Gateway statistics
/// </summary>
public class GatewayStats
{
    public bool IsRunning { get; set; }
    public int Port { get; set; }
    public string Host { get; set; } = string.Empty;
    public long TotalRequests { get; set; }
    public long SuccessfulRequests { get; set; }
    public long FailedRequests { get; set; }
    public long TotalTokens { get; set; }
    public double AverageLatencyMs { get; set; }
    public int ActiveConnections { get; set; }
    public DateTime StartedAt { get; set; }
    public IReadOnlyDictionary<string, long> RequestsByProvider { get; set; } = new Dictionary<string, long>();
    public IReadOnlyDictionary<string, long> RequestsByModel { get; set; } = new Dictionary<string, long>();
    public IReadOnlyDictionary<int, long> RequestsByStatusCode { get; set; } = new Dictionary<int, long>();
}