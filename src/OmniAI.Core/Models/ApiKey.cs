using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OmniAI.Core.Models;

/// <summary>
/// Represents an API key for accessing the local gateway
/// </summary>
public class ApiKey
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string KeyHash { get; set; } = string.Empty;

    [MaxLength(20)]
    public string KeyPrefix { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsEnabled { get; set; } = true;

    public DateTime? ExpiresAt { get; set; }

    public DateTime? LastUsedAt { get; set; }

    public long RequestCount { get; set; } = 0;

    public long TotalTokensUsed { get; set; } = 0;

    public List<string> AllowedModels { get; set; } = new();

    public List<string> AllowedProviders { get; set; } = new();

    public Dictionary<string, object> RateLimits { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RevokedAt { get; set; }

    [NotMapped]
    public string? PlainKey { get; set; }
}