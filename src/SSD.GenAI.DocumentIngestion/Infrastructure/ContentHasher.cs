// ContentHasher - supporting T043, T057
// SHA-256 content hashing per data-model.md

namespace SSD.GenAI.DocumentIngestion.Infrastructure;

using System.Security.Cryptography;

/// <summary>
/// Content hashing utilities for idempotency.
/// Per data-model.md Document.contentHash (64 hex chars SHA-256).
/// </summary>
public static class ContentHasher
{
    /// <summary>
    /// Computes SHA-256 hash of content.
    /// </summary>
    /// <param name="content">Content bytes.</param>
    /// <returns>64-character lowercase hexadecimal hash.</returns>
    public static string ComputeHash(byte[] content)
    {
        var hashBytes = SHA256.HashData(content);
        return Convert.ToHexStringLower(hashBytes);
    }

    /// <summary>
    /// Computes SHA-256 hash of content stream.
    /// </summary>
    /// <param name="stream">Content stream.</param>
    /// <returns>64-character lowercase hexadecimal hash.</returns>
    public static async Task<string> ComputeHashAsync(Stream stream)
    {
        var hashBytes = await SHA256.HashDataAsync(stream).ConfigureAwait(false);
        return Convert.ToHexStringLower(hashBytes);
    }

    /// <summary>
    /// Gets the partition key from a hash (first 2 characters).
    /// Per data-model.md IdempotencyRecord.PartitionKey.
    /// </summary>
    /// <param name="hash">Full SHA-256 hash.</param>
    /// <returns>First 2 characters of hash.</returns>
    public static string GetPartitionKey(string hash)
    {
        ArgumentException.ThrowIfNullOrEmpty(hash);
        return hash[..Math.Min(2, hash.Length)];
    }
}
