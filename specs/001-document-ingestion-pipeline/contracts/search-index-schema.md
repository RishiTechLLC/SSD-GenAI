# Search Index Schema: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [../plan.md](../plan.md)

## Overview

Azure AI Search index schema for storing document chunks with vector embeddings and role-based access control.

**Index Alias**: `documents`
**Index Names**: `documents-v1`, `documents-v2`, etc. (versioned)

## Index Definition

```json
{
  "name": "documents-v1",
  "fields": [
    {
      "name": "id",
      "type": "Edm.String",
      "key": true,
      "searchable": false,
      "filterable": false,
      "sortable": false,
      "facetable": false
    },
    {
      "name": "documentId",
      "type": "Edm.String",
      "searchable": false,
      "filterable": true,
      "sortable": false,
      "facetable": false
    },
    {
      "name": "content",
      "type": "Edm.String",
      "searchable": true,
      "filterable": false,
      "sortable": false,
      "facetable": false,
      "analyzer": "en.microsoft"
    },
    {
      "name": "contentVector",
      "type": "Collection(Edm.Single)",
      "searchable": true,
      "filterable": false,
      "sortable": false,
      "facetable": false,
      "dimensions": 1536,
      "vectorSearchProfile": "default-vector-profile"
    },
    {
      "name": "allowedRoles",
      "type": "Collection(Edm.String)",
      "searchable": false,
      "filterable": true,
      "sortable": false,
      "facetable": false
    },
    {
      "name": "sequence",
      "type": "Edm.Int32",
      "searchable": false,
      "filterable": false,
      "sortable": true,
      "facetable": false
    },
    {
      "name": "pageNumber",
      "type": "Edm.Int32",
      "searchable": false,
      "filterable": true,
      "sortable": true,
      "facetable": false
    },
    {
      "name": "indexVersion",
      "type": "Edm.String",
      "searchable": false,
      "filterable": true,
      "sortable": false,
      "facetable": false
    },
    {
      "name": "contentHash",
      "type": "Edm.String",
      "searchable": false,
      "filterable": true,
      "sortable": false,
      "facetable": false
    },
    {
      "name": "processedAt",
      "type": "Edm.DateTimeOffset",
      "searchable": false,
      "filterable": true,
      "sortable": true,
      "facetable": false
    }
  ],
  "vectorSearch": {
    "algorithms": [
      {
        "name": "hnsw-algorithm",
        "kind": "hnsw",
        "hnswParameters": {
          "m": 4,
          "efConstruction": 400,
          "efSearch": 500,
          "metric": "cosine"
        }
      }
    ],
    "profiles": [
      {
        "name": "default-vector-profile",
        "algorithm": "hnsw-algorithm"
      }
    ]
  },
  "semantic": {
    "configurations": [
      {
        "name": "default-semantic-config",
        "prioritizedFields": {
          "contentFields": [
            { "fieldName": "content" }
          ]
        }
      }
    ]
  }
}
```

## Field Descriptions

| Field | Type | Purpose |
|-------|------|---------|
| `id` | String (Key) | Unique chunk identifier: `{documentId}_{sequence}_{indexVersion}` |
| `documentId` | String | Parent document reference for filtering/deletion |
| `content` | String | Plain text chunk content (searchable with English analyzer) |
| `contentVector` | Vector[1536] | Embedding from text-embedding-3-small |
| `allowedRoles` | String[] | Role-based access control list |
| `sequence` | Int32 | Chunk position within document (0-based) |
| `pageNumber` | Int32 | Source page number (if applicable) |
| `indexVersion` | String | Index version for reindexing operations |
| `contentHash` | String | Document content hash for idempotency |
| `processedAt` | DateTimeOffset | Indexing timestamp |

## Vector Search Configuration

### HNSW Parameters

| Parameter | Value | Description |
|-----------|-------|-------------|
| `m` | 4 | Connections per node (memory/quality tradeoff) |
| `efConstruction` | 400 | Build-time exploration factor (higher = better quality) |
| `efSearch` | 500 | Query-time exploration factor (higher = more accurate) |
| `metric` | cosine | Distance metric for similarity |

**Rationale**:
- `m=4` balances memory usage with recall quality for ~300K chunks
- `efConstruction=400` ensures high-quality graph during indexing
- `efSearch=500` provides >95% recall at reasonable latency
- Cosine similarity matches text-embedding-3-small training

## Security Filtering

### Role-Based Access Control

All queries MUST include a security filter to enforce role-based access:

```csharp
// Server-side: Get user roles from SQL
var userRoles = await _roleService.GetUserRolesAsync(userId);

// Build OData filter for allowedRoles
var roleFilter = string.Join(" or ",
    userRoles.Select(r => $"allowedRoles/any(role: role eq '{r}')"));

var searchOptions = new SearchOptions
{
    Filter = roleFilter,
    VectorSearch = new VectorSearchOptions
    {
        Queries = { new VectorizedQuery(queryVector) { KNearestNeighborsCount = 10 } }
    }
};

var results = await _searchClient.SearchAsync<IndexedChunk>(queryText, searchOptions);
```

**Example Filter**:
```
allowedRoles/any(role: role eq 'Admin') or allowedRoles/any(role: role eq 'ContentManager')
```

### Pre-filter vs Post-filter

Azure AI Search applies filters as **pre-filters** for vector search, meaning:
1. Filter narrows candidate set by `allowedRoles`
2. Vector search runs on filtered set only
3. No unauthorized chunks ever returned

This is critical for security - unauthorized chunks are excluded from vector similarity computation.

## Query Patterns

### 1. Hybrid Search (Vector + Keyword)

```json
{
  "search": "quarterly revenue growth",
  "vectorQueries": [
    {
      "kind": "vector",
      "vector": [0.123, -0.456, ...],
      "k": 10,
      "fields": "contentVector"
    }
  ],
  "filter": "allowedRoles/any(role: role eq 'Admin')",
  "select": "id, documentId, content, sequence, pageNumber",
  "top": 10
}
```

### 2. Pure Vector Search

```json
{
  "vectorQueries": [
    {
      "kind": "vector",
      "vector": [0.123, -0.456, ...],
      "k": 10,
      "fields": "contentVector"
    }
  ],
  "filter": "allowedRoles/any(role: role eq 'Admin')",
  "select": "id, documentId, content, sequence",
  "top": 10
}
```

### 3. Document Chunk Retrieval

```json
{
  "search": "*",
  "filter": "documentId eq '550e8400-e29b-41d4-a716-446655440000'",
  "orderby": "sequence asc",
  "select": "id, content, sequence, pageNumber",
  "top": 1000
}
```

### 4. Delete Document Chunks

```csharp
// Batch delete all chunks for a document
var chunksToDelete = await _searchClient.SearchAsync<IndexedChunk>(
    "*",
    new SearchOptions
    {
        Filter = $"documentId eq '{documentId}'",
        Select = { "id" }
    });

var batch = IndexDocumentsBatch.Delete("id",
    chunksToDelete.Value.GetResults().Select(r => r.Document.Id));

await _searchIndexClient.IndexDocumentsAsync(batch);
```

## Index Alias Management

### Create Alias

```csharp
var aliasDefinition = new SearchAlias("documents", new[] { "documents-v1" });
await _searchIndexClient.CreateOrUpdateAliasAsync(aliasDefinition);
```

### Swap Alias (Zero-Downtime Reindex)

```csharp
// Atomic swap from v1 to v2
var aliasDefinition = new SearchAlias("documents", new[] { "documents-v2" });
await _searchIndexClient.CreateOrUpdateAliasAsync(aliasDefinition);

// Old index can now be deleted (after validation)
await _searchIndexClient.DeleteIndexAsync("documents-v1");
```

## Index Statistics (Expected)

| Metric | Expected Value | Notes |
|--------|----------------|-------|
| Document count | 1,250 | Based on 100 docs/day × 2 weeks |
| Chunk count | 275,000 | ~220 chunks/document average |
| Index size | ~1.5 GB | Primarily vector data |
| Query latency (p50) | <100ms | With HNSW and filters |
| Query latency (p99) | <500ms | Complex hybrid queries |

## Bicep Definition

```bicep
resource searchIndex 'Microsoft.Search/searchServices/indexes@2023-11-01' = {
  parent: searchService
  name: 'documents-v1'
  properties: {
    fields: [
      { name: 'id', type: 'Edm.String', key: true }
      { name: 'documentId', type: 'Edm.String', filterable: true }
      { name: 'content', type: 'Edm.String', searchable: true, analyzer: 'en.microsoft' }
      {
        name: 'contentVector'
        type: 'Collection(Edm.Single)'
        searchable: true
        dimensions: 1536
        vectorSearchProfile: 'default-vector-profile'
      }
      { name: 'allowedRoles', type: 'Collection(Edm.String)', filterable: true }
      { name: 'sequence', type: 'Edm.Int32', sortable: true }
      { name: 'pageNumber', type: 'Edm.Int32', filterable: true, sortable: true }
      { name: 'indexVersion', type: 'Edm.String', filterable: true }
      { name: 'contentHash', type: 'Edm.String', filterable: true }
      { name: 'processedAt', type: 'Edm.DateTimeOffset', filterable: true, sortable: true }
    ]
    vectorSearch: {
      algorithms: [
        {
          name: 'hnsw-algorithm'
          kind: 'hnsw'
          hnswParameters: {
            m: 4
            efConstruction: 400
            efSearch: 500
            metric: 'cosine'
          }
        }
      ]
      profiles: [
        {
          name: 'default-vector-profile'
          algorithm: 'hnsw-algorithm'
        }
      ]
    }
  }
}

resource searchAlias 'Microsoft.Search/searchServices/aliases@2023-11-01' = {
  parent: searchService
  name: 'documents'
  properties: {
    indexes: [ searchIndex.name ]
  }
}
```
