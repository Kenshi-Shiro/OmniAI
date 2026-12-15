using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OmniAI.Core.Enums;

namespace OmniAI.Core.Models;

/// <summary>
/// Represents an AI provider configuration
/// </summary>
public class Provider
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public ProviderType Type { get; set; }

    [Required]
    [MaxLength(500)]
    public string BaseUrl { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? ApiVersion { get; set; }

    public bool IsEnabled { get; set; } = true;

    public int Priority { get; set; } = 0;

    public double Weight { get; set; } = 1.0;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    public int MaxRetries { get; set; } = 3;

    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);

    // Encrypted API key (stored via DPAPI)
    public string? EncryptedApiKey { get; set; }

    [NotMapped]
    public string? ApiKey { get; set; }

    public Dictionary<string, string> CustomHeaders { get; set; } = new();

    public Dictionary<string, object> CustomParameters { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual ICollection<Model> Models { get; set; } = new List<Model>();
    public virtual ICollection<RoutingRule> RoutingRules { get; set; } = new List<RoutingRule>();
}