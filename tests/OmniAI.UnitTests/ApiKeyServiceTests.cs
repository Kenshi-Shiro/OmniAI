using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Xunit;
using FluentAssertions;
using OmniAI.Core.Interfaces;
using OmniAI.Core.Models;
using OmniAI.Application.Services;

namespace OmniAI.UnitTests;

public class ApiKeyServiceTests
{
    private readonly Mock<IApiKeyRepository> _apiKeyRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<ICryptoService> _cryptoServiceMock;
    private readonly ApiKeyService _apiKeyService;

    public ApiKeyServiceTests()
    {
        _apiKeyRepositoryMock = new Mock<IApiKeyRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _cryptoServiceMock = new Mock<ICryptoService>();

        _apiKeyService = new ApiKeyService(
            _apiKeyRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cryptoServiceMock.Object);
    }

    [Fact]
    public async Task CreateApiKeyAsync_ShouldCreateAndReturnApiKey()
    {
        var request = new CreateApiKeyRequest
        {
            Name = "Test API Key",
            Description = "Test description",
            RateLimit = 1000,
            ExpiresInDays = 30
        };

        _apiKeyRepositoryMock.Setup(x => x.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _cryptoServiceMock.Setup(x => x.Encrypt(It.IsAny<string>(), It.IsAny<string>()))
            .Returns("encrypted-key");

        var result = await _apiKeyService.CreateApiKeyAsync(request);

        result.Should().NotBeNull();
        result.Name.Should().Be("Test API Key");
        result.Description.Should().Be("Test description");
        result.RateLimit.Should().Be(1000);
        result.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(30), TimeSpan.FromSeconds(5));
        result.Key.Should().NotBeNullOrEmpty();
        result.Key.Should().StartWith("omni_");

        _apiKeyRepositoryMock.Verify(x => x.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateApiKeyAsync_ShouldNotSetExpiresAt_WhenExpiresInDaysIsNull()
    {
        var request = new CreateApiKeyRequest
        {
            Name = "Test API Key",
            ExpiresInDays = null
        };

        _apiKeyRepositoryMock.Setup(x => x.AddAsync(It.IsAny<ApiKey>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _cryptoServiceMock.Setup(x => x.Encrypt(It.IsAny<string>(), It.IsAny<string>()))
            .Returns("encrypted-key");

        var result = await _apiKeyService.CreateApiKeyAsync(request);

        result.Should().NotBeNull();
        result.ExpiresAt.Should().BeNull();
    }

    [Fact]
    public async Task GetApiKeyAsync_ShouldReturnApiKey_WhenExists()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        _cryptoServiceMock.Setup(x => x.Decrypt("encrypted-key", It.IsAny<string>()))
            .Returns("decrypted-key");

        var result = await _apiKeyService.GetApiKeyAsync(apiKeyId);

        result.Should().NotBeNull();
        result!.Id.Should().Be(apiKeyId);
        result.Name.Should().Be("Test Key");
        result.Key.Should().Be("decrypted-key");
    }

    [Fact]
    public async Task GetApiKeyAsync_ShouldReturnNull_WhenNotExists()
    {
        var apiKeyId = Guid.NewGuid();
        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        var result = await _apiKeyService.GetApiKeyAsync(apiKeyId);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllApiKeysAsync_ShouldReturnAllKeys()
    {
        var keys = new List<ApiKey>
        {
            new ApiKey { Id = Guid.NewGuid(), Name = "Key 1", KeyHash = "hash1", EncryptedKey = "enc1", RateLimit = 100, IsActive = true },
            new ApiKey { Id = Guid.NewGuid(), Name = "Key 2", KeyHash = "hash2", EncryptedKey = "enc2", RateLimit = 200, IsActive = true }
        };

        _apiKeyRepositoryMock.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(keys);

        _cryptoServiceMock.Setup(x => x.Decrypt("enc1", It.IsAny<string>()))
            .Returns("key1");
        _cryptoServiceMock.Setup(x => x.Decrypt("enc2", It.IsAny<string>()))
            .Returns("key2");

        var result = await _apiKeyService.GetAllApiKeysAsync();

        result.Should().HaveCount(2);
        result.Should().Contain(k => k.Name == "Key 1" && k.Key == "key1");
        result.Should().Contain(k => k.Name == "Key 2" && k.Key == "key2");
    }

    [Fact]
    public async Task ValidateApiKeyAsync_ShouldReturnValid_WhenKeyExistsAndActive()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByKeyHashAsync("hashed-key", It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        _cryptoServiceMock.Setup(x => x.Decrypt("encrypted-key", It.IsAny<string>()))
            .Returns("decrypted-key");

        var result = await _apiKeyService.ValidateApiKeyAsync("omni_testkey");

        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.ApiKeyId.Should().Be(apiKeyId);
        result.RateLimit.Should().Be(100);
    }

    [Fact]
    public async Task ValidateApiKeyAsync_ShouldReturnInvalid_WhenKeyNotFound()
    {
        _apiKeyRepositoryMock.Setup(x => x.GetByKeyHashAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        var result = await _apiKeyService.ValidateApiKeyAsync("omni_invalidkey");

        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("Invalid API key");
    }

    [Fact]
    public async Task ValidateApiKeyAsync_ShouldReturnInvalid_WhenKeyInactive()
    {
        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = false
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByKeyHashAsync("hashed-key", It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        var result = await _apiKeyService.ValidateApiKeyAsync("omni_testkey");

        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("API key is disabled");
    }

    [Fact]
    public async Task ValidateApiKeyAsync_ShouldReturnInvalid_WhenKeyExpired()
    {
        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByKeyHashAsync("hashed-key", It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        var result = await _apiKeyService.ValidateApiKeyAsync("omni_testkey");

        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("API key has expired");
    }

    [Fact]
    public async Task UpdateApiKeyAsync_ShouldUpdateKey_WhenExists()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Original Name",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true
        };

        var request = new UpdateApiKeyRequest
        {
            Name = "Updated Name",
            IsActive = false,
            RateLimit = 200,
            ExpiresInDays = 60
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);
        _apiKeyRepositoryMock.Setup(x => x.Update(It.IsAny<ApiKey>()));
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _apiKeyService.UpdateApiKeyAsync(apiKeyId, request);

        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Name");
        result.IsActive.Should().BeFalse();
        result.RateLimit.Should().Be(200);
        result.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(60), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task UpdateApiKeyAsync_ShouldReturnNull_WhenNotExists()
    {
        var apiKeyId = Guid.NewGuid();
        var request = new UpdateApiKeyRequest { Name = "Updated" };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        var result = await _apiKeyService.UpdateApiKeyAsync(apiKeyId, request);

        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteApiKeyAsync_ShouldDeleteKey_WhenExists()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);
        _apiKeyRepositoryMock.Setup(x => x.Remove(It.IsAny<ApiKey>()));
        _unitOfWorkMock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _apiKeyService.DeleteApiKeyAsync(apiKeyId);

        result.Should().BeTrue();
        _apiKeyRepositoryMock.Verify(x => x.Remove(It.IsAny<ApiKey>()), Times.Once);
    }

    [Fact]
    public async Task DeleteApiKeyAsync_ShouldReturnFalse_WhenNotExists()
    {
        var apiKeyId = Guid.NewGuid();
        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApiKey?)null);

        var result = await _apiKeyService.DeleteApiKeyAsync(apiKeyId);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task CheckRateLimitAsync_ShouldReturnAllowed_WhenUnderLimit()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 100,
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        // Mock rate limit tracking - simplified for unit test
        var result = await _apiKeyService.CheckRateLimitAsync(apiKeyId);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task CheckRateLimitAsync_ShouldReturnDenied_WhenOverLimit()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 0, // No limit allowed
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        var result = await _apiKeyService.CheckRateLimitAsync(apiKeyId);

        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetUsageStatsAsync_ShouldReturnStats()
    {
        var apiKeyId = Guid.NewGuid();
        var apiKey = new ApiKey
        {
            Id = apiKeyId,
            Name = "Test Key",
            KeyHash = "hashed-key",
            EncryptedKey = "encrypted-key",
            RateLimit = 1000,
            IsActive = true
        };

        _apiKeyRepositoryMock.Setup(x => x.GetByIdAsync(apiKeyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(apiKey);

        var result = await _apiKeyService.GetUsageStatsAsync(apiKeyId);

        result.Should().NotBeNull();
        result.ApiKeyId.Should().Be(apiKeyId);
        result.RateLimit.Should().Be(1000);
        result.CurrentUsage.Should().BeGreaterOrEqualTo(0);
    }
}