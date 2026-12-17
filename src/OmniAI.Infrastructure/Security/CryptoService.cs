using System.Security.Cryptography;
using Microsoft.Win32;
using OmniAI.Core.Interfaces;

namespace OmniAI.Infrastructure.Security;

/// <summary>
/// Windows DPAPI-based cryptographic service for secure key storage
/// </summary>
public class CryptoService : ICryptoService
{
    private const string DefaultEntropy = "OmniAI.Gateway.v1";
    private const string KeyPrefix = "omni";

    public string Encrypt(string plaintext, string? entropy = null)
    {
        if (string.IsNullOrEmpty(plaintext))
            return string.Empty;

        var entropyBytes = string.IsNullOrEmpty(entropy) 
            ? System.Text.Encoding.UTF8.GetBytes(DefaultEntropy) 
            : System.Text.Encoding.UTF8.GetBytes(entropy);
        
        var plainBytes = System.Text.Encoding.UTF8.GetBytes(plaintext);
        
        try
        {
            var encryptedBytes = System.Security.Cryptography.ProtectedData.Protect(plainBytes, entropyBytes, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encryptedBytes);
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException("Failed to encrypt data. DPAPI may not be available on this platform.", ex);
        }
    }

    public string Decrypt(string ciphertext, string? entropy = null)
    {
        if (string.IsNullOrEmpty(ciphertext))
            return string.Empty;

        var entropyBytes = string.IsNullOrEmpty(entropy) 
            ? System.Text.Encoding.UTF8.GetBytes(DefaultEntropy) 
            : System.Text.Encoding.UTF8.GetBytes(entropy);
        
        try
        {
            var cipherBytes = Convert.FromBase64String(ciphertext);
            var plainBytes = System.Security.Cryptography.ProtectedData.Unprotect(cipherBytes, entropyBytes, DataProtectionScope.CurrentUser);
            return System.Text.Encoding.UTF8.GetString(plainBytes);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Invalid base64 ciphertext format");
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException("Failed to decrypt data. The data may have been corrupted or encrypted by another user.", ex);
        }
    }

    public string Hash(string input)
    {
        if (string.IsNullOrEmpty(input))
            return string.Empty;

        using var sha256 = SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    public bool VerifyHash(string input, string hash)
    {
        if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(hash))
            return false;

        var computedHash = Hash(input);
        return CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(computedHash),
            System.Text.Encoding.UTF8.GetBytes(hash));
    }

    public string GenerateApiKey(string prefix = KeyPrefix)
    {
        var randomBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        
        var keyPart = Convert.ToBase64String(randomBytes)
            .Replace("+", "")
            .Replace("/", "")
            .Replace("=", "")
            .Substring(0, 32);
        
        return $"{prefix}_{keyPart}";
    }

    public string GenerateRandomString(int length = 32)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        var randomBytes = new byte[length];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        
        var result = new char[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = chars[randomBytes[i] % chars.Length];
        }
        return new string(result);
    }
}