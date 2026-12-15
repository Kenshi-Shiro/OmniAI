using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using OmniAI.Core.Enums;

namespace OmniAI.Core.Models;

/// <summary>
/// Represents a routing rule for directing requests to specific models/providers
/// </summary>
public class RoutingRule
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public RoutingStrategy Strategy { get; set; } = RoutingStrategy.Priority;

    public int Priority { get; set; } = 0;

    public bool IsEnabled { get; set; } = true;

    // Conditions for matching this rule
    [MaxLength(100)]
    public string? ModelTypeFilter { get; set; }

    [MaxLength(100)]
    public string? ProviderTypeFilter { get; set; }

    [MaxLength(500)]
    public string? RequestPathFilter { get; set; }

    [MaxLength(500)]
    public string? HeaderFilter { get; set; }

    public Dictionary<string, object> CustomConditions { get; set; } = new();

    // Target configuration
    public Guid? TargetProviderId { get; set; }

    public Guid? TargetModelId { get; set; }

    public List<Guid> FallbackProviderIds { get; set; } = new();

    public List<Guid> FallbackModelIds { get; set; } = new();

    public int MaxFailoverAttempts { get; set; } = 3;

    public TimeSpan FailoverTimeout { get; set; } = TimeSpan.FromSeconds(5);

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey(nameof(TargetProviderId))]
    public virtual Provider? TargetProvider { get; set; }

    [ForeignKey(nameof(TargetModelId))]
    public virtual Model? TargetModel { get; set; }
}