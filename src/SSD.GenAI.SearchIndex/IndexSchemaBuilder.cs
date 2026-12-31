// IndexSchemaBuilder - T039
// Azure AI Search index schema builder per research.md section 3

namespace SSD.GenAI.SearchIndex;

using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;

/// <summary>
/// Builds Azure AI Search index definitions.
/// Per research.md section 3: HNSW with cosine similarity.
/// </summary>
public static class IndexSchemaBuilder
{
    /// <summary>
    /// Vector dimensions for text-embedding-3-small.
    /// </summary>
    public const int VectorDimensions = 1536;

    /// <summary>
    /// Default vector profile name.
    /// </summary>
    public const string DefaultVectorProfileName = "default-vector-profile";

    /// <summary>
    /// Default HNSW algorithm configuration name.
    /// </summary>
    public const string DefaultHnswConfigName = "default-hnsw";

    /// <summary>
    /// Creates the search index definition for document chunks.
    /// Per contracts/search-index-schema.md.
    /// </summary>
    public static SearchIndex CreateDocumentsIndex(string indexName)
    {
        var vectorSearch = new VectorSearch
        {
            Profiles =
            {
                new VectorSearchProfile(DefaultVectorProfileName, DefaultHnswConfigName)
            },
            Algorithms =
            {
                new HnswAlgorithmConfiguration(DefaultHnswConfigName)
                {
                    Parameters = new HnswParameters
                    {
                        // Per research.md section 3
                        Metric = VectorSearchAlgorithmMetric.Cosine,
                        EfConstruction = 400, // Build quality
                        EfSearch = 500,       // Query quality
                        M = 4                 // Connections per node
                    }
                }
            }
        };

        var index = new SearchIndex(indexName)
        {
            VectorSearch = vectorSearch,
            Fields =
            {
                // Key field
                new SimpleField("id", SearchFieldDataType.String)
                {
                    IsKey = true
                },
                // Document reference
                new SimpleField("documentId", SearchFieldDataType.String)
                {
                    IsFilterable = true
                },
                // Searchable content
                new SearchableField("content")
                {
                    AnalyzerName = LexicalAnalyzerName.EnMicrosoft
                },
                // Vector field
                new VectorSearchField("contentVector", VectorDimensions, DefaultVectorProfileName),
                // Role-based filtering
                new SimpleField("allowedRoles", SearchFieldDataType.Collection(SearchFieldDataType.String))
                {
                    IsFilterable = true
                },
                // Chunk position
                new SimpleField("sequence", SearchFieldDataType.Int32)
                {
                    IsSortable = true
                },
                // Page number
                new SimpleField("pageNumber", SearchFieldDataType.Int32)
                {
                    IsFilterable = true,
                    IsSortable = true
                },
                // Index version
                new SimpleField("indexVersion", SearchFieldDataType.String)
                {
                    IsFilterable = true
                },
                // Content hash for idempotency
                new SimpleField("contentHash", SearchFieldDataType.String)
                {
                    IsFilterable = true
                },
                // Timestamp
                new SimpleField("processedAt", SearchFieldDataType.DateTimeOffset)
                {
                    IsFilterable = true,
                    IsSortable = true
                }
            }
        };

        return index;
    }

    /// <summary>
    /// Gets the security filter for role-based access control.
    /// </summary>
    public static string GetSecurityFilter(string[] userRoles)
    {
        if (userRoles.Length == 0)
        {
            return "allowedRoles/any()"; // No roles = no access
        }

        var roleFilters = userRoles.Select(role => $"allowedRoles/any(r: r eq '{EscapeODataValue(role)}')");
        return string.Join(" or ", roleFilters);
    }

    /// <summary>
    /// Escapes a value for use in OData filter expressions.
    /// </summary>
    private static string EscapeODataValue(string value)
    {
        return value.Replace("'", "''");
    }
}
