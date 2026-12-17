using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OmniAI.Core.Models;

/// <summary>
/// Represents a request log entry for analytics and monitoring
/// </summary>
public class RequestLog
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ApiKeyId { get; set; }

    [Required]
    [MaxLength(100)]
    public string RequestId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ProviderName { get; set; }

    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Endpoint { get; set; }

    [MaxLength(20)]
    public string? HttpMethod { get; set; }

    public int StatusCode { get; set; }

    public long PromptTokens { get; set; } = 0;

    public long CompletionTokens { get; set; } = 0;

    public long TotalTokens { get; set; } = 0;

    public decimal? EstimatedCost { get; set; }

    public long LatencyMs { get; set; } = 0;

    public bool IsStreaming { get; set; } = false;

    public bool IsError { get; set; } = false;

    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    [MaxLength(100)]
    public string? ErrorCode { get; set; }

    public int RetryCount { get; set; } = 0;

    public Guid? RoutingRuleId { get; set; }

    public string? RequestHeaders { get; set; }

    public string? RequestBody { get; set; }

    public string? ResponseBody { get; set; }

    public string? ClientIp { get; set; }

    public string? UserAgent { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(ApiKeyId))]
    public virtual ApiKey? ApiKey { get; set; }
}