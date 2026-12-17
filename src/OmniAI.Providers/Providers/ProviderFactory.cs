using Microsoft.Extensions.DependencyInjection;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;

namespace OmniAI.Providers.Providers;

/// <summary>
/// Factory for creating AI provider instances
/// </summary>
public class ProviderFactory : IProviderFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ICryptoService _cryptoService;

    public ProviderFactory(IServiceProvider serviceProvider, ICryptoService cryptoService)
    {
        _serviceProvider = serviceProvider;
        _cryptoService = cryptoService;
    }

    public IAIProvider CreateProvider(Provider providerConfig)
    {
        var httpClient = _serviceProvider.GetRequiredService<IHttpClientFactory>().CreateClient($"provider-{providerConfig.Id}");
        ConfigureHttpClient(httpClient, providerConfig);

        return providerConfig.Type switch
        {
            ProviderType.OpenAI => new OpenAIProvider(httpClient, providerConfig, _cryptoService),
            ProviderType.Gemini => new GoogleProvider(httpClient, providerConfig, _cryptoService),
            ProviderType.Anthropic => new AnthropicProvider(httpClient, providerConfig, _cryptoService),
            ProviderType.Groq => new OpenAIProvider(httpClient, providerConfig, _cryptoService), // Groq is OpenAI-compatible
            ProviderType.DeepSeek => new OpenAIProvider(httpClient, providerConfig, _cryptoService), // DeepSeek is OpenAI-compatible
            ProviderType.OpenRouter => new OpenAIProvider(httpClient, providerConfig, _cryptoService), // OpenRouter is OpenAI-compatible
            ProviderType.Mistral => new OpenAIProvider(httpClient, providerConfig, _cryptoService), // Mistral is OpenAI-compatible
            ProviderType.Custom => new CustomProvider(httpClient, providerConfig, _cryptoService),
            _ => throw new NotSupportedException($"Provider type {providerConfig.Type} is not supported")
        };
    }

    private void ConfigureHttpClient(HttpClient httpClient, Provider providerConfig)
    {
        httpClient.BaseAddress = new Uri(providerConfig.BaseUrl);
        httpClient.Timeout = providerConfig.Timeout;

        // Clear default headers
        httpClient.DefaultRequestHeaders.Clear();

        // Add custom headers
        foreach (var header in providerConfig.CustomHeaders)
        {
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation(header.Key, header.Value);
        }
    }
}

/// <summary>
/// Provider factory extensions for DI registration
/// </summary>
public static class ProviderFactoryExtensions
{
    public static IServiceCollection AddAIProviders(this IServiceCollection services)
    {
        services.AddHttpClient("provider-default");

        services.AddScoped<ProviderFactory>();
        return services;
    }
}
