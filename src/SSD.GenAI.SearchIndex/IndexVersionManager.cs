// IndexVersionManager - T041
// Index versioning for zero-downtime reindexing per research.md section 10

namespace SSD.GenAI.SearchIndex;

using Azure;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Manages index versions for zero-downtime reindexing.
/// Per research.md section 10 workflow.
/// </summary>
public sealed class IndexVersionManager
{
    private readonly SearchIndexClient _indexClient;
    private readonly AliasManager _aliasManager;
    private readonly ILogger<IndexVersionManager> _logger;

    /// <summary>
    /// Default alias name for the documents index.
    /// </summary>
    public const string DefaultAliasName = "documents";

    /// <summary>
    /// Index name prefix.
    /// </summary>
    public const string IndexPrefix = "documents-v";

    public IndexVersionManager(
        SearchIndexClient indexClient,
        AliasManager aliasManager,
        ILogger<IndexVersionManager> logger)
    {
        _indexClient = indexClient ?? throw new ArgumentNullException(nameof(indexClient));
        _aliasManager = aliasManager ?? throw new ArgumentNullException(nameof(aliasManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the current index version from the alias target.
    /// </summary>
    public async Task<string?> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        var targetIndex = await _aliasManager.GetAliasTargetAsync(DefaultAliasName, cancellationToken)
            .ConfigureAwait(false);

        if (targetIndex == null || !targetIndex.StartsWith(IndexPrefix))
        {
            return null;
        }

        return targetIndex[IndexPrefix.Length..];
    }

    /// <summary>
    /// Creates a new index version.
    /// Per research.md section 10 workflow step 2.
    /// </summary>
    public async Task<string> CreateNewVersionAsync(
        string version,
        CancellationToken cancellationToken = default)
    {
        var indexName = $"{IndexPrefix}{version}";
        var indexDefinition = IndexSchemaBuilder.CreateDocumentsIndex(indexName);

        await _indexClient.CreateOrUpdateIndexAsync(indexDefinition, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("Created index {IndexName}", indexName);
        return indexName;
    }

    /// <summary>
    /// Initializes the index with the first version and alias.
    /// </summary>
    public async Task<string> InitializeAsync(
        string initialVersion = "1",
        CancellationToken cancellationToken = default)
    {
        var indexName = await CreateNewVersionAsync(initialVersion, cancellationToken).ConfigureAwait(false);
        await _aliasManager.CreateOrUpdateAliasAsync(DefaultAliasName, indexName, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("Initialized index with version {Version}", initialVersion);
        return indexName;
    }

    /// <summary>
    /// Promotes a new index version by swapping the alias.
    /// Per research.md section 10 workflow step 5.
    /// </summary>
    public async Task PromoteVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        var indexName = $"{IndexPrefix}{version}";
        await _aliasManager.SwapAliasAsync(DefaultAliasName, indexName, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Promoted version {Version} to production", version);
    }

    /// <summary>
    /// Deletes an old index version.
    /// Per research.md section 10 workflow step 6.
    /// </summary>
    public async Task DeleteVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        var indexName = $"{IndexPrefix}{version}";

        // Safety check: Don't delete the current active index
        var currentTarget = await _aliasManager.GetAliasTargetAsync(DefaultAliasName, cancellationToken)
            .ConfigureAwait(false);

        if (currentTarget == indexName)
        {
            throw new InvalidOperationException($"Cannot delete index {indexName}: it is the current active index");
        }

        try
        {
            await _indexClient.DeleteIndexAsync(indexName, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Deleted index {IndexName}", indexName);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            _logger.LogInformation("Index {IndexName} did not exist", indexName);
        }
    }

    /// <summary>
    /// Lists all index versions.
    /// </summary>
    public async Task<IReadOnlyList<(string Version, string IndexName, bool IsActive)>> ListVersionsAsync(
        CancellationToken cancellationToken = default)
    {
        var versions = new List<(string, string, bool)>();
        var currentTarget = await _aliasManager.GetAliasTargetAsync(DefaultAliasName, cancellationToken)
            .ConfigureAwait(false);

        await foreach (var indexName in _indexClient.GetIndexNamesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (indexName.StartsWith(IndexPrefix))
            {
                var version = indexName[IndexPrefix.Length..];
                var isActive = indexName == currentTarget;
                versions.Add((version, indexName, isActive));
            }
        }

        return versions;
    }

    /// <summary>
    /// Generates the next version number.
    /// </summary>
    public async Task<string> GenerateNextVersionAsync(CancellationToken cancellationToken = default)
    {
        var versions = await ListVersionsAsync(cancellationToken).ConfigureAwait(false);

        if (versions.Count == 0)
        {
            return "1";
        }

        var maxVersion = versions
            .Select(v => int.TryParse(v.Version, out var n) ? n : 0)
            .Max();

        return (maxVersion + 1).ToString();
    }
}
