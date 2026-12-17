using System;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Enums;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Providers.Providers;
using OmniAI.Infrastructure.Security;

namespace OmniAI.UnitTests;

public class ProviderFactoryTests
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ProviderFactory _factory;
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;
    private readonly Mock<ICryptoService> _cryptoServiceMock;

    public ProviderFactoryTests()
    {
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
        _cryptoServiceMock = new Mock<ICryptoService>();

        var services = new ServiceCollection();
        services.AddSingleton(_httpClientFactoryMock.Object);
        services.AddSingleton(_cryptoServiceMock.Object);
        
        _serviceProvider = services.BuildServiceProvider();
        _factory = new ProviderFactory(_serviceProvider);
    }

    [Fact]
    public void CreateProvider_ShouldReturnOpenAIProvider_WhenProviderTypeIsOpenAI()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "OpenAI",
            Type = ProviderType.OpenAI,
            BaseUrl = "https://api.openai.com",
            IsEnabled = true
        };

        var httpClient = new HttpClient();
        _httpClientFactoryMock.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

        var result = _factory.CreateProvider(provider);

        result.Should().NotBeNull();
        result.Should().BeOfType<OpenAIProvider>();
        result.ProviderType.Should().Be(ProviderType.OpenAI);
    }

    [Fact]
    public void CreateProvider_ShouldReturnGeminiProvider_WhenProviderTypeIsGemini()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Gemini",
            Type = ProviderType.Gemini,
            BaseUrl = "https://generativelanguage.googleapis.com",
            IsEnabled = true
        };

        var httpClient = new HttpClient();
        _httpClientFactoryMock.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

        var result = _factory.CreateProvider(provider);

        result.Should().NotBeNull();
        result.Should().BeOfType<GeminiProvider>();
        result.ProviderType.Should().Be(ProviderType.Gemini);
    }

    [Fact]
    public void CreateProvider_ShouldReturnAnthropicProvider_WhenProviderTypeIsAnthropic()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Anthropic",
            Type = ProviderType.Anthropic,
            BaseUrl = "https://api.anthropic.com",
            IsEnabled = true
        };

        var httpClient = new HttpClient();
        _httpClientFactoryMock.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

        var result = _factory.CreateProvider(provider);

        result.Should().NotBeNull();
        result.Should().BeOfType<AnthropicProvider>();
        result.ProviderType.Should().Be(ProviderType.Anthropic);
    }

    [Fact]
    public void CreateProvider_ShouldReturnCustomProvider_WhenProviderTypeIsCustom()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Custom API",
            Type = ProviderType.Custom,
            BaseUrl = "https://custom-api.example.com",
            IsEnabled = true,
            CustomHeaders = new Dictionary<string, string> { { "X-Custom", "value" } }
        };

        var httpClient = new HttpClient();
        _httpClientFactoryMock.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

        var result = _factory.CreateProvider(provider);

        result.Should().NotBeNull();
        result.Should().BeOfType<CustomProvider>();
        result.ProviderType.Should().Be(ProviderType.Custom);
    }

    [Fact]
    public void CreateProvider_ShouldThrow_WhenProviderTypeIsUnknown()
    {
        var provider = new Provider
        {
            Id = Guid.NewGuid(),
            Name = "Unknown",
            Type = (ProviderType)999, // Invalid type
            BaseUrl = "https://api.unknown.com",
            IsEnabled = true
        };

        var httpClient = new HttpClient();
        _httpClientFactoryMock.Setup(x => x.CreateClient(It.IsAny<string>()))
            .Returns(httpClient);

        _factory.Invoking(f => f.CreateProvider(provider))
            .Should().Throw<ArgumentException>()
            .WithMessage("Unknown provider type*");
    }

    [Fact]
    public void GetProviderType_ShouldReturnCorrectType()
    {
        var openAIProvider = new Provider { Type = ProviderType.OpenAI };
        var geminiProvider = new Provider { Type = ProviderType.Gemini };
        var anthropicProvider = new Provider { Type = ProviderType.Anthropic };
        var customProvider = new Provider { Type = ProviderType.Custom };

        _factory.GetProviderType(openAIProvider).Should().Be(ProviderType.OpenAI);
        _factory.GetProviderType(geminiProvider).Should().Be(ProviderType.Gemini);
        _factory.GetProviderType(anthropicProvider).Should().Be(ProviderType.Anthropic);
        _factory.GetProviderType(customProvider).Should().Be(ProviderType.Custom);
    }

    [Fact]
    public void IsProviderSupported_ShouldReturnTrue_ForSupportedTypes()
    {
        _factory.IsProviderSupported(ProviderType.OpenAI).Should().BeTrue();
        _factory.IsProviderSupported(ProviderType.Gemini).Should().BeTrue();
        _factory.IsProviderSupported(ProviderType.Anthropic).Should().BeTrue();
        _factory.IsProviderSupported(ProviderType.Custom).Should().BeTrue();
    }

    [Fact]
    public void IsProviderSupported_ShouldReturnFalse_ForUnsupportedTypes()
    {
        _factory.IsProviderSupported((ProviderType)999).Should().BeFalse();
    }

    [Fact]
    public void GetSupportedProviderTypes_ShouldReturnAllSupportedTypes()
    {
        var types = _factory.GetSupportedProviderTypes();

        types.Should().HaveCount(4);
        types.Should().Contain(ProviderType.OpenAI);
        types.Should().Contain(ProviderType.Gemini);
        types.Should().Contain(ProviderType.Anthropic);
        types.Should().Contain(ProviderType.Custom);
    }
}