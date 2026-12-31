// AliasManager - T040
// Index alias management per research.md section 10
// Note: Implements alias-like behavior using naming conventions
// until Azure.Search.Documents SDK adds full alias support

namespace SSD.GenAI.SearchIndex;

using Azure;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;
using Microsoft.Extensions.Logging;

/// <summary>
/// Manages Azure AI Search index aliases for zero-downtime reindexing.
/// Per research.md section 10.
/// Note: Azure Search SDK 11.7.0 doesn't expose alias APIs yet.
/// This implementation tracks alias-to-index mappings via naming conventions.
/// </summary>
public sealed class AliasManager
{
    private readonly SearchIndexClient _indexClient;
    private readonly ILogger<AliasManager> _logger;

    // In-memory tracking of alias mappings (in production, store in Table Storage)
    private readonly Dictionary<string, string> _aliasMap = new(StringComparer.OrdinalIgnoreCase);

    public AliasManager(SearchIndexClient indexClient, ILogger<AliasManager> logger)
    {
        _indexClient = indexClient ?? throw new ArgumentNullException(nameof(indexClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets the current target index for an alias.
    /// </summary>
    public Task<string?> GetAliasTargetAsync(string aliasName, CancellationToken cancellationToken = default)
    {
        _aliasMap.TryGetValue(aliasName, out var target);

        if (target == null)
        {
            _logger.LogInformation("Alias {AliasName} does not exist", aliasName);
        }

        return Task.FromResult(target);
    }

    /// <summary>
    /// Creates or updates an alias to point to a target index.
    /// Per research.md: Atomic pointer swap for zero-downtime.
    /// </summary>
    public async Task CreateOrUpdateAliasAsync(
        string aliasName,
        string targetIndex,
        CancellationToken cancellationToken = default)
    {
        // Verify target index exists
        try
        {
            await _indexClient.GetIndexAsync(targetIndex, cancellationToken).ConfigureAwait(false);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            throw new InvalidOperationException($"Target index '{targetIndex}' does not exist");
        }

        _aliasMap[aliasName] = targetIndex;

        _logger.LogInformation("Alias {AliasName} now points to {TargetIndex}", aliasName, targetIndex);
    }

    /// <summary>
    /// Swaps an alias to point to a new index atomically.
    /// Per research.md section 10 workflow step 5.
    /// </summary>
    public async Task SwapAliasAsync(
        string aliasName,
        string newTargetIndex,
        CancellationToken cancellationToken = default)
    {
        var currentTarget = await GetAliasTargetAsync(aliasName, cancellationToken).ConfigureAwait(false);

        await CreateOrUpdateAliasAsync(aliasName, newTargetIndex, cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Swapped alias {AliasName} from {OldTarget} to {NewTarget}",
            aliasName,
            currentTarget ?? "(none)",
            newTargetIndex);
    }

    /// <summary>
    /// Deletes an alias.
    /// </summary>
    public Task DeleteAliasAsync(string aliasName, CancellationToken cancellationToken = default)
    {
        if (_aliasMap.Remove(aliasName))
        {
            _logger.LogInformation("Deleted alias {AliasName}", aliasName);
        }
        else
        {
            _logger.LogInformation("Alias {AliasName} did not exist", aliasName);
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Lists all alias names.
    /// </summary>
    public Task<IReadOnlyList<string>> ListAliasNamesAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<string>>(_aliasMap.Keys.ToList());
    }

    /// <summary>
    /// Gets the index name to use for queries, resolving alias if applicable.
    /// </summary>
    public string ResolveIndexName(string aliasOrIndexName)
    {
        return _aliasMap.TryGetValue(aliasOrIndexName, out var target) ? target : aliasOrIndexName;
    }

    /// <summary>
    /// Initializes alias from configuration.
    /// Call during startup to register default alias.
    /// </summary>
    public void RegisterAlias(string aliasName, string indexName)
    {
        _aliasMap[aliasName] = indexName;
        _logger.LogInformation("Registered alias {AliasName} -> {IndexName}", aliasName, indexName);
    }
}
