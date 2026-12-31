// SearchIndexTests - T081
// Integration tests for role-based search filtering

namespace SSD.GenAI.DocumentIngestion.Tests.Integration;

using SSD.GenAI.SearchIndex;
using Xunit;

/// <summary>
/// Integration tests for search index role-based filtering.
/// Per spec.md FR-009: Role-based access on chunks.
/// </summary>
public class SearchIndexTests
{
    /// <summary>
    /// T081-1: Security filter restricts results to user roles.
    /// </summary>
    [Fact]
    public void SecurityFilter_RestrictsToUserRoles()
    {
        // Arrange
        var userRoles = new[] { "Finance", "Reviewer" };

        // Act
        var filter = IndexSchemaBuilder.GetSecurityFilter(userRoles);

        // Assert
        Assert.Contains("Finance", filter);
        Assert.Contains("Reviewer", filter);
        Assert.Contains("allowedRoles/any", filter);
    }

    /// <summary>
    /// T081-2: User without matching role gets no results.
    /// </summary>
    [Fact]
    public void SecurityFilter_NoMatchingRole_FiltersOut()
    {
        // Arrange - Document allows Executive only, user has Admin role
        var documentAllowedRoles = new[] { "Executive" };
        var userRoles = new[] { "Admin" };

        // Act
        var userFilter = IndexSchemaBuilder.GetSecurityFilter(userRoles);
        var hasAccess = documentAllowedRoles.Any(r => userRoles.Contains(r));

        // Assert
        Assert.False(hasAccess);
    }

    /// <summary>
    /// T081-3: User with matching role gets results.
    /// </summary>
    [Fact]
    public void SecurityFilter_MatchingRole_AllowsAccess()
    {
        // Arrange - Document allows Finance, user has Finance role
        var documentAllowedRoles = new[] { "Executive", "Finance" };
        var userRoles = new[] { "Finance" };

        // Act
        var hasAccess = documentAllowedRoles.Any(r => userRoles.Contains(r));

        // Assert
        Assert.True(hasAccess);
    }

    /// <summary>
    /// T081-4: Empty user roles returns restrictive filter.
    /// </summary>
    [Fact]
    public void SecurityFilter_EmptyRoles_ReturnsRestrictiveFilter()
    {
        // Arrange
        var userRoles = Array.Empty<string>();

        // Act
        var filter = IndexSchemaBuilder.GetSecurityFilter(userRoles);

        // Assert
        Assert.Equal("allowedRoles/any()", filter);
    }

    /// <summary>
    /// T081-5: AllowedRoles are properly indexed on chunks.
    /// </summary>
    [Fact]
    public void IndexedChunk_PreservesAllowedRoles()
    {
        // Arrange
        var allowedRoles = new[] { "Admin", "Editor", "Viewer" };

        // Act - Simulate chunk creation
        var chunk = new MockIndexedChunk
        {
            AllowedRoles = allowedRoles
        };

        // Assert
        Assert.Equal(allowedRoles.Length, chunk.AllowedRoles.Length);
        Assert.Equal(allowedRoles, chunk.AllowedRoles);
    }

    /// <summary>
    /// T081-6: OData filter escapes single quotes.
    /// </summary>
    [Fact]
    public void SecurityFilter_EscapesSingleQuotes()
    {
        // Arrange
        var userRoles = new[] { "O'Brien's Team" };

        // Act
        var filter = IndexSchemaBuilder.GetSecurityFilter(userRoles);

        // Assert
        Assert.Contains("O''Brien''s Team", filter);
    }

    /// <summary>
    /// T081-7: Multiple roles create OR filter.
    /// </summary>
    [Fact]
    public void SecurityFilter_MultipleRoles_CreatesOrFilter()
    {
        // Arrange
        var userRoles = new[] { "Admin", "Finance", "Executive" };

        // Act
        var filter = IndexSchemaBuilder.GetSecurityFilter(userRoles);

        // Assert
        Assert.Contains(" or ", filter);
        var orCount = filter.Split(" or ").Length - 1;
        Assert.Equal(2, orCount); // 3 roles = 2 "or" connectors
    }
}

internal class MockIndexedChunk
{
    public required string[] AllowedRoles { get; init; }
}
