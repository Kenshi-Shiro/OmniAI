using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OmniAI.Core.Enums;

namespace OmniAI.Core.Models;

/// <summary>
/// Represents an AI model available through a provider
/// </summary>
public class Model
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ModelId { get; set; } = string.Empty;

    [Required]
    public Guid ProviderId { get; set; }

    public ModelType Type { get; set; } = ModelType.Chat;

    [MaxLength(500)]
    public string? Description { get; set; }

    public int ContextWindow { get; set; } = 4096;

    public int MaxOutputTokens { get; set; } = 4096;

    public bool SupportsStreaming { get; set; } = true;

    public bool SupportsFunctions { get; set; } = false;

    public bool SupportsVision { get; set; } = false;

    public bool SupportsJsonMode { get; set; } = false;

    public bool IsEnabled { get; set; } = true;

    public bool IsDefault { get; set; } = false;

    // Pricing (per 1M tokens)
    public decimal? InputPricePerMillion { get; set; }

    public decimal? OutputPricePerMillion { get; set; }

    public decimal? EmbeddingPricePerMillion { get; set; }

    public Dictionary<string, object> Capabilities { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(ProviderId))]
    public virtual Provider Provider { get; set; } = null!;

    public virtual ICollection<RoutingRule> RoutingRules { get; set; } = new List<RoutingRule>();
}