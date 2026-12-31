// ContentHashTests - T043
// Unit tests for SHA-256 content hash generation per data-model.md

namespace SSD.GenAI.DocumentIngestion.Tests.Unit;

using SSD.GenAI.DocumentIngestion.Infrastructure;
using Xunit;

/// <summary>
/// Tests for content hash generation.
/// Per data-model.md Document.contentHash (64 hex chars SHA-256).
/// </summary>
public class ContentHashTests
{
    /// <summary>
    /// T043-1: Hash should be 64 hexadecimal characters.
    /// </summary>
    [Fact]
    public void ComputeHash_Returns64HexCharacters()
    {
        // Arrange
        var content = "Test document content"u8.ToArray();

        // Act
        var hash = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(64, hash.Length);
        Assert.True(IsHexadecimal(hash), "Hash should be hexadecimal");
    }

    /// <summary>
    /// T043-2: Same content produces same hash.
    /// </summary>
    [Fact]
    public void ComputeHash_SameContentProducesSameHash()
    {
        // Arrange
        var content = "Identical document content"u8.ToArray();

        // Act
        var hash1 = ContentHasher.ComputeHash(content);
        var hash2 = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(hash1, hash2);
    }

    /// <summary>
    /// T043-3: Different content produces different hash.
    /// </summary>
    [Fact]
    public void ComputeHash_DifferentContentProducesDifferentHash()
    {
        // Arrange
        var content1 = "Document version 1"u8.ToArray();
        var content2 = "Document version 2"u8.ToArray();

        // Act
        var hash1 = ContentHasher.ComputeHash(content1);
        var hash2 = ContentHasher.ComputeHash(content2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    /// <summary>
    /// T043-4: Hash is lowercase hexadecimal.
    /// </summary>
    [Fact]
    public void ComputeHash_ReturnsLowercaseHex()
    {
        // Arrange
        var content = "Some content"u8.ToArray();

        // Act
        var hash = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(hash, hash.ToLowerInvariant());
    }

    /// <summary>
    /// T043-5: Empty content produces valid hash.
    /// </summary>
    [Fact]
    public void ComputeHash_EmptyContentProducesValidHash()
    {
        // Arrange
        var content = Array.Empty<byte>();

        // Act
        var hash = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(64, hash.Length);
        // SHA-256 of empty input is known
        Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", hash);
    }

    /// <summary>
    /// T043-6: Hash from stream matches hash from bytes.
    /// </summary>
    [Fact]
    public async Task ComputeHashAsync_StreamMatchesByteArray()
    {
        // Arrange
        var content = "Stream content test"u8.ToArray();
        using var stream = new MemoryStream(content);

        // Act
        var byteHash = ContentHasher.ComputeHash(content);
        var streamHash = await ContentHasher.ComputeHashAsync(stream);

        // Assert
        Assert.Equal(byteHash, streamHash);
    }

    /// <summary>
    /// T043-7: Partition key is first 2 characters of hash.
    /// </summary>
    [Fact]
    public void GetPartitionKey_ReturnsFirst2Characters()
    {
        // Arrange
        var content = "Test content for partition key"u8.ToArray();
        var hash = ContentHasher.ComputeHash(content);

        // Act
        var partitionKey = ContentHasher.GetPartitionKey(hash);

        // Assert
        Assert.Equal(2, partitionKey.Length);
        Assert.Equal(hash[..2], partitionKey);
    }

    /// <summary>
    /// T043-8: Large content produces consistent hash.
    /// </summary>
    [Fact]
    public void ComputeHash_LargeContentProducesConsistentHash()
    {
        // Arrange - 10MB of data
        var content = new byte[10 * 1024 * 1024];
        Random.Shared.NextBytes(content);

        // Act
        var hash1 = ContentHasher.ComputeHash(content);
        var hash2 = ContentHasher.ComputeHash(content);

        // Assert
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, hash2);
    }

    /// <summary>
    /// T043-9: Known test vector produces expected hash.
    /// </summary>
    [Fact]
    public void ComputeHash_KnownTestVector()
    {
        // Arrange - Known SHA-256 test vector
        var content = "hello world"u8.ToArray();

        // Act
        var hash = ContentHasher.ComputeHash(content);

        // Assert
        // SHA-256("hello world") is a known value
        Assert.Equal("b94d27b9934d3e08a52e52d7da7dabfac484efe37a5380ee9088f7ace2efcde9", hash);
    }

    private static bool IsHexadecimal(string value)
    {
        return value.All(c => char.IsAsciiHexDigit(c));
    }
}
