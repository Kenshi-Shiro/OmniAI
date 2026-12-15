using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OmniAI.Core.Models;

/// <summary>
/// Application settings stored in the database
/// </summary>
public class Settings
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    public string? Value { get; set; }

    [MaxLength(50)]
    public string Type { get; set; } = "string";

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsEncrypted { get; set; } = false;

    public bool IsReadOnly { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}