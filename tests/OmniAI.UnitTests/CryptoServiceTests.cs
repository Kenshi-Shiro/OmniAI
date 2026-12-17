using System.Security.Cryptography;
using Xunit;
using FluentAssertions;
using OmniAI.Infrastructure.Security;
using OmniAI.Core.Interfaces;

namespace OmniAI.UnitTests;

public class CryptoServiceTests
{
    private readonly ICryptoService _cryptoService;

    public CryptoServiceTests()
    {
        _cryptoService = new CryptoService();
    }

    [Fact]
    public void Encrypt_ShouldReturnEmptyString_WhenInputIsNull()
    {
        var result = _cryptoService.Encrypt(null!);
        result.Should().Be(string.Empty);
    }

    [Fact]
    public void Encrypt_ShouldReturnEmptyString_WhenInputIsEmpty()
    {
        var result = _cryptoService.Encrypt(string.Empty);
        result.Should().Be(string.Empty);
    }

    [Fact]
    public void Encrypt_ShouldReturnBase64String_WhenInputIsValid()
    {
        var plaintext = "sk-test-api-key-12345";
        var result = _cryptoService.Encrypt(plaintext);

        result.Should().NotBeNullOrEmpty();
        result.Should().NotBe(plaintext);
        
        // Should be valid base64
        Convert.FromBase64String(result);
    }

    [Fact]
    public void Encrypt_ShouldReturnDifferentValues_ForSameInputWithDifferentEntropy()
    {
        var plaintext = "sk-test-api-key-12345";
        var result1 = _cryptoService.Encrypt(plaintext, "entropy1");
        var result2 = _cryptoService.Encrypt(plaintext, "entropy2");

        result1.Should().NotBe(result2);
    }

    [Fact]
    public void Decrypt_ShouldReturnOriginalPlaintext_WhenUsingDefaultEntropy()
    {
        var plaintext = "sk-test-api-key-12345";
        var encrypted = _cryptoService.Encrypt(plaintext);

        var result = _cryptoService.Decrypt(encrypted);

        result.Should().Be(plaintext);
    }

    [Fact]
    public void Decrypt_ShouldReturnOriginalPlaintext_WhenUsingCustomEntropy()
    {
        var plaintext = "sk-test-api-key-12345";
        var entropy = "custom-entropy";
        var encrypted = _cryptoService.Encrypt(plaintext, entropy);

        var result = _cryptoService.Decrypt(encrypted, entropy);

        result.Should().Be(plaintext);
    }

    [Fact]
    public void Decrypt_ShouldReturnEmptyString_WhenInputIsNull()
    {
        var result = _cryptoService.Decrypt(null!);
        result.Should().Be(string.Empty);
    }

    [Fact]
    public void Decrypt_ShouldReturnEmptyString_WhenInputIsEmpty()
    {
        var result = _cryptoService.Decrypt(string.Empty);
        result.Should().Be(string.Empty);
    }

    [Fact]
    public void Decrypt_ShouldThrow_WhenWrongEntropyUsed()
    {
        var plaintext = "sk-test-api-key-12345";
        var encrypted = _cryptoService.Encrypt(plaintext, "correct-entropy");

        _cryptoService.Invoking(c => c.Decrypt(encrypted, "wrong-entropy"))
            .Should().Throw<CryptographicException>();
    }

    [Fact]
    public void Decrypt_ShouldThrow_WhenInvalidBase64()
    {
        _cryptoService.Invoking(c => c.Decrypt("not-valid-base64!"))
            .Should().Throw<FormatException>();
    }

    [Fact]
    public void Decrypt_ShouldThrow_WhenCorruptedData()
    {
        // Valid base64 but corrupted encrypted data
        var corrupted = Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5 });
        
        _cryptoService.Invoking(c => c.Decrypt(corrupted))
            .Should().Throw<CryptographicException>();
    }

    [Fact]
    public void RoundTrip_ShouldWork_WithVariousInputs()
    {
        var testCases = new[]
        {
            "simple-key",
            "sk-very-long-api-key-with-special-chars!@#$%^&*()",
            "key with spaces",
            "key\nwith\nnewlines",
            "key\twith\ttabs",
            "🔑emoji-key",
            "" // empty string is handled separately
        };

        foreach (var testCase in testCases)
        {
            if (string.IsNullOrEmpty(testCase))
                continue;

            var encrypted = _cryptoService.Encrypt(testCase);
            var decrypted = _cryptoService.Decrypt(encrypted);
            
            decrypted.Should().Be(testCase);
        }
    }

    [Fact]
    public void Encrypt_ShouldProduceDeterministicOutput_WithSameEntropy()
    {
        // Note: DPAPI with same entropy and same user context produces same output
        var plaintext = "test-key";
        var entropy = "test-entropy";

        var result1 = _cryptoService.Encrypt(plaintext, entropy);
        var result2 = _cryptoService.Encrypt(plaintext, entropy);

        result1.Should().Be(result2);
    }

    [Fact]
    public void MultipleEncryptDecrypt_ShouldWork_WithDifferentKeys()
    {
        var keys = new[]
        {
            "key1",
            "key2",
            "key3"
        };

        foreach (var key in keys)
        {
            var encrypted = _cryptoService.Encrypt(key);
            var decrypted = _cryptoService.Decrypt(encrypted);
            decrypted.Should().Be(key);
        }
    }
}