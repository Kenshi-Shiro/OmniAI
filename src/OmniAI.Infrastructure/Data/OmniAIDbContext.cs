using Microsoft.EntityFrameworkCore;
using OmniAI.Core.Models;

namespace OmniAI.Infrastructure.Data;

/// <summary>
/// Entity Framework Core DbContext for OmniAI
/// </summary>
public class OmniAIDbContext : DbContext
{
    public OmniAIDbContext(DbContextOptions<OmniAIDbContext> options) : base(options)
    {
    }

    public DbSet<Provider> Providers { get; set; } = null!;
    public DbSet<Model> Models { get; set; } = null!;
    public DbSet<RoutingRule> RoutingRules { get; set; } = null!;
    public DbSet<ApiKey> ApiKeys { get; set; } = null!;
    public DbSet<RequestLog> RequestLogs { get; set; } = null!;
    public DbSet<Settings> Settings { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Provider configuration
        modelBuilder.Entity<Provider>(entity =>
        {
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasIndex(e => e.Type);
            entity.Property(e => e.CustomHeaders).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, string>());
            entity.Property(e => e.CustomParameters).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, object>());
        });

        // Model configuration
        modelBuilder.Entity<Model>(entity =>
        {
            entity.HasIndex(e => new { e.ProviderId, e.ModelId }).IsUnique();
            entity.HasIndex(e => e.ProviderId);
            entity.HasIndex(e => e.IsEnabled);
            entity.Property(e => e.Capabilities).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, object>());
        });

        // RoutingRule configuration
        modelBuilder.Entity<RoutingRule>(entity =>
        {
            entity.HasIndex(e => e.Priority);
            entity.HasIndex(e => e.IsEnabled);
            entity.Property(e => e.CustomConditions).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, object>());
            entity.Property(e => e.FallbackProviderIds).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<Guid>());
            entity.Property(e => e.FallbackModelIds).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<Guid>());
        });

        // ApiKey configuration
        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasIndex(e => e.KeyHash).IsUnique();
            entity.HasIndex(e => e.KeyPrefix);
            entity.HasIndex(e => e.IsEnabled);
            entity.Property(e => e.AllowedModels).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>());
            entity.Property(e => e.AllowedProviders).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>());
            entity.Property(e => e.RateLimits).HasConversion(
                v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                v => System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new Dictionary<string, object>());
        });

        // RequestLog configuration
        modelBuilder.Entity<RequestLog>(entity =>
        {
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.ApiKeyId);
            entity.HasIndex(e => e.ProviderName);
            entity.HasIndex(e => e.ModelName);
            entity.HasIndex(e => e.IsError);
            entity.HasIndex(e => new { e.Timestamp, e.ApiKeyId });
        });

        // Settings configuration
        modelBuilder.Entity<Settings>(entity =>
        {
            entity.HasIndex(e => e.Key).IsUnique();
        });

        // Seed default settings
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Settings>().HasData(
            new Settings
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Key = "Gateway.Port",
                Value = "7860",
                Type = "int",
                Description = "Port for the local API gateway"
            },
            new Settings
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Key = "Gateway.Host",
                Value = "127.0.0.1",
                Type = "string",
                Description = "Host for the local API gateway"
            },
            new Settings
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Key = "Gateway.EnableCors",
                Value = "true",
                Type = "bool",
                Description = "Enable CORS for the gateway"
            },
            new Settings
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Key = "Gateway.EnableSwagger",
                Value = "true",
                Type = "bool",
                Description = "Enable Swagger UI for the gateway"
            },
            new Settings
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                Key = "Security.RequireApiKey",
                Value = "true",
                Type = "bool",
                Description = "Require API key for gateway access"
            },
            new Settings
            {
                Id = Guid.Parse("66666666-6666-6666-6666-666666666666"),
                Key = "Logging.Level",
                Value = "Information",
                Type = "string",
                Description = "Minimum log level"
            },
            new Settings
            {
                Id = Guid.Parse("77777777-7777-7777-7777-777777777777"),
                Key = "Logging.RetentionDays",
                Value = "30",
                Type = "int",
                Description = "Log retention in days"
            },
            new Settings
            {
                Id = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                Key = "Routing.DefaultStrategy",
                Value = "Priority",
                Type = "string",
                Description = "Default routing strategy"
            }
        );
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is Provider || e.Entity is Model || e.Entity is RoutingRule || 
                       e.Entity is ApiKey || e.Entity is Settings)
            .Select(e => e.Entity);

        foreach (var entity in entries)
        {
            if (entity is Provider p)
            {
                p.UpdatedAt = DateTime.UtcNow;
            }
            else if (entity is Model m)
            {
                m.UpdatedAt = DateTime.UtcNow;
            }
            else if (entity is RoutingRule r)
            {
                r.UpdatedAt = DateTime.UtcNow;
            }
            else if (entity is ApiKey a)
            {
                a.UpdatedAt = DateTime.UtcNow;
            }
            else if (entity is Settings s)
            {
                s.UpdatedAt = DateTime.UtcNow;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}