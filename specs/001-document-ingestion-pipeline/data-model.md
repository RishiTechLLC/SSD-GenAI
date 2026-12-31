# Data Model: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [plan.md](./plan.md)

## Entity Overview

```
┌─────────────────┐       ┌─────────────────┐       ┌─────────────────┐
│    Document     │──────▶│  ProcessingJob  │──────▶│   IndexedChunk  │
│   (Blob Meta)   │  1:1  │   (Table Stor)  │  1:N  │   (AI Search)   │
└─────────────────┘       └─────────────────┘       └─────────────────┘
         │                        │
         │                        │
         ▼                        ▼
┌─────────────────┐       ┌─────────────────┐
│ IdempotencyRec  │       │   JobStatus     │
│  (Table Stor)   │       │   (SignalR)     │
└─────────────────┘       └─────────────────┘
```

## Entities

### 1. Document (Blob Metadata)

Represents an uploaded document file stored in Azure Blob Storage.

| Field | Type | Description | Constraints |
|-------|------|-------------|-------------|
| `documentId` | string | Unique identifier (GUID) | Required, immutable |
| `blobUri` | string | Full URI to blob in storage | Required |
| `containerName` | string | Blob container name | "documents" |
| `blobName` | string | Blob path within container | `{documentId}/{filename}` |
| `filename` | string | Original filename | Required, max 255 chars |
| `contentType` | string | MIME type | "application/pdf" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document" |
| `fileSizeBytes` | long | File size in bytes | Max 52,428,800 (50MB) |
| `contentHash` | string | SHA-256 hash of content | 64 hex chars |
| `allowedRoles` | string[] | Roles permitted to access | Required, min 1 role |
| `uploadedBy` | string | User ID of uploader | Required |
| `uploadedAt` | DateTimeOffset | Upload timestamp | UTC |

**Blob Metadata Properties** (stored as blob metadata):
```json
{
  "documentId": "550e8400-e29b-41d4-a716-446655440000",
  "allowedRoles": "Admin,ContentManager,Reviewer",
  "uploadedBy": "user@example.com",
  "contentHash": "a3f2b8c9d4e5f6..."
}
```

### 2. ProcessingJob (Azure Table Storage)

Tracks the lifecycle of document processing.

| Field | Type | Description | Constraints |
|-------|------|-------------|-------------|
| `PartitionKey` | string | Document ID prefix (first 8 chars) | Required |
| `RowKey` | string | Job ID (GUID) | Required, unique |
| `documentId` | string | Reference to document | Required |
| `status` | string | Current processing status | Enum: see below |
| `currentStage` | string | Active processing stage | Enum: see below |
| `chunkCount` | int | Number of chunks created | >= 0 |
| `errorCode` | string | Error code if failed | Nullable |
| `errorMessage` | string | Human-readable error | Nullable |
| `retryCount` | int | Number of retry attempts | 0-3 |
| `isTransientFailure` | bool | Can be auto-retried | Default false |
| `contentHash` | string | Document content hash | For idempotency |
| `indexVersion` | string | Target index version | "v1", "v2", etc. |
| `createdAt` | DateTimeOffset | Job creation time | UTC |
| `startedAt` | DateTimeOffset | Processing start time | Nullable, UTC |
| `completedAt` | DateTimeOffset | Processing end time | Nullable, UTC |
| `traceId` | string | OpenTelemetry trace ID | 32 hex chars |

**Status Values**:
- `Queued` - Job created, waiting to start
- `Processing` - Actively processing
- `Completed` - Successfully indexed
- `Failed` - Permanent failure
- `Rejected` - Content safety violation

**Stage Values**:
- `Extracting` - Text extraction in progress
- `DetectingPii` - PII detection running
- `RedactingPii` - PII redaction in progress
- `ScanningContent` - Prompt shield scan
- `Chunking` - Text chunking
- `Embedding` - Generating embeddings (fan-out)
- `Indexing` - Writing to search index
- `InvalidatingCache` - Cache cleanup
- `Finalizing` - Completing job

### 3. IndexedChunk (Azure AI Search)

Represents a text chunk stored in the search index.

| Field | Type | Search Type | Description |
|-------|------|-------------|-------------|
| `id` | string | Key | Unique chunk ID: `{documentId}_{sequence}_{indexVersion}` |
| `documentId` | string | Filterable | Parent document reference |
| `content` | string | Searchable | Plain text chunk content |
| `contentVector` | float[1536] | Vector (HNSW) | Embedding from text-embedding-3-small |
| `allowedRoles` | string[] | Filterable | Inherited from document |
| `sequence` | int | Sortable | Position in document (0-based) |
| `pageNumber` | int | Filterable | Source page (if applicable) |
| `indexVersion` | string | Filterable | Index version identifier |
| `contentHash` | string | Filterable | Document content hash |
| `processedAt` | DateTimeOffset | Sortable | Indexing timestamp |

**Index Schema** (see [contracts/search-index-schema.md](./contracts/search-index-schema.md))

### 4. IdempotencyRecord (Azure Table Storage)

Prevents duplicate processing of identical documents.

| Field | Type | Description | Constraints |
|-------|------|-------------|-------------|
| `PartitionKey` | string | First 2 chars of content hash | Distribution key |
| `RowKey` | string | Full SHA-256 content hash | 64 hex chars |
| `documentId` | string | Associated document ID | Required |
| `chunkIds` | string | JSON array of chunk IDs | Required on success |
| `indexVersion` | string | Index version used | Required |
| `jobId` | string | Processing job ID | Required |
| `processedAt` | DateTimeOffset | Processing timestamp | UTC |
| `expiresAt` | DateTimeOffset | TTL for cleanup | 90 days from processed |

### 5. JobStatusMessage (SignalR DTO)

Real-time status update pushed to clients.

| Field | Type | Description |
|-------|------|-------------|
| `jobId` | string | Processing job ID |
| `documentId` | string | Document being processed |
| `status` | string | Current status |
| `stage` | string | Current processing stage |
| `progress` | int | Percentage complete (0-100) |
| `chunkCount` | int | Chunks processed so far |
| `errorMessage` | string | Error if failed |
| `timestamp` | DateTimeOffset | Message timestamp |

## State Transitions

### ProcessingJob State Machine

```
                    ┌──────────────────────────────────────┐
                    │                                      │
                    ▼                                      │
┌────────┐    ┌────────────┐    ┌───────────┐    ┌────────┴───┐
│ Queued │───▶│ Processing │───▶│ Completed │    │   Failed   │
└────────┘    └────────────┘    └───────────┘    └────────────┘
                    │                                   ▲
                    │           ┌──────────┐           │
                    └──────────▶│ Rejected │           │
                    │           └──────────┘           │
                    │                                   │
                    └───────────────────────────────────┘
                           (transient retry exhausted)
```

### Stage Progression

```
Extracting → DetectingPii → RedactingPii → ScanningContent → Chunking → Embedding → Indexing → InvalidatingCache → Finalizing
     │              │              │              │
     │              │              │              └──▶ Rejected (prompt injection)
     │              │              │
     │              │              └──────────────────▶ Failed (redaction error)
     │              │
     │              └────────────────────────────────▶ Failed (PII detection error)
     │
     └──────────────────────────────────────────────▶ Failed (extraction error)
```

## Validation Rules

### Document Upload

| Rule | Validation |
|------|------------|
| File size | `fileSizeBytes <= 52,428,800` (50MB) |
| Content type | Must be PDF or DOCX MIME type |
| Filename | Max 255 characters, no path traversal |
| Allowed roles | At least one role specified |
| Authentication | Valid admin token required |

### Chunk Generation

| Rule | Validation |
|------|------------|
| Token count | 400-600 tokens per chunk (target 500) |
| Overlap | 45-55 tokens overlap (target 50, 10%) |
| Minimum content | At least 10 tokens to create chunk |
| Sequence | Monotonically increasing, 0-based |

### Content Safety

| Rule | Action |
|------|--------|
| Prompt injection detected | Reject document, status = Rejected |
| PII detected | Redact with category placeholders |
| Jailbreak attempt | Reject document, status = Rejected |

## Relationships

### Document → ProcessingJob (1:1)
- Each document upload creates exactly one processing job
- Job references document via `documentId`
- Reprocessing (update) creates new job, invalidates previous chunks

### ProcessingJob → IndexedChunk (1:N)
- One job produces N chunks (N depends on document size)
- Average: ~200 chunks for 50MB document
- All chunks share same `documentId` and `indexVersion`

### Document → IdempotencyRecord (1:1)
- Content hash uniquely identifies document content
- Same content uploaded twice returns existing job ID
- Hash changes on document update

## Data Lifecycle

### Retention Policies

| Entity | Retention | Cleanup Method |
|--------|-----------|----------------|
| Document (Blob) | Until deleted | Admin deletion or update |
| ProcessingJob | 90 days | TTL-based Table Storage cleanup |
| IndexedChunk | Until document deleted | Cascading delete on document removal |
| IdempotencyRecord | 90 days | TTL-based Table Storage cleanup |

### Cascading Operations

**Document Delete**:
1. Delete all IndexedChunks where `documentId` matches
2. Invalidate Redis cache entries for `documentId`
3. Mark ProcessingJob as superseded (optional)
4. Delete IdempotencyRecord for content hash
5. Delete Blob from storage

**Document Update**:
1. Create new ProcessingJob
2. Process new content (extract → index)
3. Delete old IndexedChunks atomically with new insert
4. Invalidate Redis cache
5. Update IdempotencyRecord with new hash
