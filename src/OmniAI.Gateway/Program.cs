using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi.Models;
using Microsoft.EntityFrameworkCore;
using OmniAI.Application.Services;
using OmniAI.Core.Interfaces;
using OmniAI.Gateway.Services;
using OmniAI.Infrastructure.Data;
using OmniAI.Infrastructure.Repositories;
using OmniAI.Infrastructure.Security;
using OmniAI.Providers.Providers;

// Use namespace aliases to resolve ambiguous interface references
using AppIApiKeyService = OmniAI.Application.Services.IApiKeyService;
using AppIProviderService = OmniAI.Application.Services.IProviderService;
using AppIRoutingService = OmniAI.Application.Services.IRoutingService;

var builder = WebApplication.CreateBuilder(args);

// Add configuration
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

// Add HttpClient with resilience
builder.Services.AddHttpClient("provider-default");
builder.Services.ConfigureHttpClientDefaults(http =>
{
    http.AddStandardResilienceHandler();
});

// Add health checks
builder.Services.AddHealthChecks();

// Add Authorization
builder.Services.AddAuthorization();

// Add Controllers
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    });

// Add Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "OmniAI Gateway API",
        Version = "v1",
        Description = "Unified AI Gateway - OpenAI compatible API for multiple providers"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "API Key authentication. Example: \"Bearer omni_xxxxxxxxxxxxxxxx\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Register Infrastructure services
builder.Services.AddDbContext<OmniAIDbContext>(options =>
    options.UseSqlite("Data Source=omniai_gateway.db"));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Register Repositories
builder.Services.AddScoped<IApiKeyRepository, ApiKeyRepository>();
builder.Services.AddScoped<IProviderRepository, ProviderRepository>();
builder.Services.AddScoped<IModelRepository, ModelRepository>();
builder.Services.AddScoped<IRoutingRuleRepository, RoutingRuleRepository>();
builder.Services.AddScoped<IRequestLogRepository, RequestLogRepository>();
builder.Services.AddScoped<ISettingsRepository, SettingsRepository>();

// Register Security
builder.Services.AddSingleton<ICryptoService, CryptoService>();

// Register Application Services
builder.Services.AddScoped<AppIApiKeyService, ApiKeyService>();
builder.Services.AddScoped<AppIProviderService, ProviderService>();
builder.Services.AddScoped<AppIRoutingService, RoutingService>();

// Also register Core interface mappings to Application Services so services can resolve them
builder.Services.AddScoped<OmniAI.Core.Interfaces.IApiKeyService>(sp => (OmniAI.Core.Interfaces.IApiKeyService)sp.GetRequiredService<AppIApiKeyService>());
builder.Services.AddScoped<OmniAI.Core.Interfaces.IProviderService>(sp => (OmniAI.Core.Interfaces.IProviderService)sp.GetRequiredService<AppIProviderService>());
// Note: IRoutingService from Core.Interfaces has different signature than Application.Services, so we don't register it here

// Register Provider Factory
builder.Services.AddScoped<IProviderFactory, ProviderFactory>();

// Register Gateway Service
builder.Services.AddScoped<GatewayService>();
builder.Services.AddScoped<IGatewayService>(sp => sp.GetRequiredService<GatewayService>());

// Register Gateway Settings
builder.Services.Configure<GatewaySettings>(builder.Configuration.GetSection("Gateway"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<GatewaySettings>>().Value);

// Build app
var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "OmniAI Gateway API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AllowAll");
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

// Initialize database and start gateway
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OmniAIDbContext>();
    await dbContext.Database.EnsureCreatedAsync();

    var gatewayService = scope.ServiceProvider.GetRequiredService<GatewayService>();
    await gatewayService.StartAsync();
}

// Graceful shutdown
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(async () =>
{
    using var scope = app.Services.CreateScope();
    var gatewayService = scope.ServiceProvider.GetRequiredService<GatewayService>();
    await gatewayService.StopAsync();
});

app.Run();

// Make Program class visible for testing
public partial class Program { }