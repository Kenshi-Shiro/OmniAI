namespace OmniAI.Core.Interfaces;

/// <summary>
/// Cryptographic service interface for secure key storage
/// </summary>
public interface ICryptoService
{
    /// <summary>
    /// Encrypts a plaintext string using Windows DPAPI
    /// </summary>
    /// <param name="plaintext">The plaintext to encrypt</param>
    /// <param name="entropy">Optional entropy for additional security</param>
    /// <returns>Base64-encoded encrypted data</returns>
    string Encrypt(string plaintext, string? entropy = null);

    /// <summary>
    /// Decrypts a DPAPI-encrypted string
    /// </summary>
    /// <param name="ciphertext">Base64-encoded encrypted data</param>
    /// <param name="entropy">Optional entropy used during encryption</param>
    /// <returns>The decrypted plaintext</returns>
    string Decrypt(string ciphertext, string? entropy = null);

    /// <summary>
    /// Hashes a string using a secure hash algorithm
    /// </summary>
    /// <param name="input">The input string to hash</param>
    /// <returns>Base64-encoded hash</returns>
    string Hash(string input);

    /// <summary>
    /// Verifies a hash against an input
    /// </summary>
    /// <param name="input">The input to verify</param>
    /// <param name="hash">The hash to verify against</param>
    /// <returns>True if the hash matches</returns>
    bool VerifyHash(string input, string hash);

    /// <summary>
    /// Generates a secure random API key
    /// </summary>
    /// <param name="prefix">Optional prefix for the key</param>
    /// <returns>A new API key with prefix</returns>
    string GenerateApiKey(string prefix = "omni");

    /// <summary>
    /// Generates a secure random string
    /// </summary>
    /// <param name="length">Length of the random string</param>
    /// <returns>Random string</returns>
    string GenerateRandomString(int length = 32);
}