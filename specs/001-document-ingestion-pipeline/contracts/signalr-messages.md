# SignalR Messages: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [../plan.md](../plan.md)

## Overview

Real-time message contracts for the `documentProcessing` SignalR hub. Clients connect via the negotiate endpoint and receive push notifications for document processing events.

**Hub Name**: `documentProcessing`

**Connection URL**: `https://{signalr-service}.service.signalr.net/client/?hub=documentProcessing`

## Connection Flow

```
1. Client calls POST /api/negotiate with Bearer token
2. Server returns SignalR URL + access token
3. Client connects to SignalR hub
4. Server sends user-scoped messages via UserId claim
5. Client receives messages on subscribed methods
```

## Message Types

### 1. JobStarted

Sent when document processing begins.

**Method**: `jobStarted`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "filename": "annual-report-2026.pdf",
  "timestamp": "2026-12-30T10:15:02Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `jobId` | string | Processing job ID |
| `documentId` | string | Document being processed |
| `filename` | string | Original filename |
| `timestamp` | ISO 8601 | Event timestamp (UTC) |

### 2. StageChanged

Sent when processing moves to a new stage.

**Method**: `stageChanged`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "previousStage": "Extracting",
  "currentStage": "DetectingPii",
  "progress": 15,
  "timestamp": "2026-12-30T10:15:08Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `jobId` | string | Processing job ID |
| `documentId` | string | Document being processed |
| `previousStage` | string | Completed stage |
| `currentStage` | string | Now-active stage |
| `progress` | int | Overall progress percentage (0-100) |
| `timestamp` | ISO 8601 | Event timestamp (UTC) |

**Stage Values & Progress**:
| Stage | Progress Range | Description |
|-------|---------------|-------------|
| `Extracting` | 0-10% | Text extraction |
| `DetectingPii` | 10-20% | PII detection |
| `RedactingPii` | 20-25% | PII redaction |
| `ScanningContent` | 25-35% | Prompt shield scan |
| `Chunking` | 35-45% | Text chunking |
| `Embedding` | 45-85% | Vector generation (bulk of time) |
| `Indexing` | 85-95% | Search index write |
| `InvalidatingCache` | 95-98% | Cache cleanup |
| `Finalizing` | 98-100% | Job completion |

### 3. EmbeddingProgress

Sent periodically during embedding stage (fan-out).

**Method**: `embeddingProgress`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "chunksProcessed": 142,
  "totalChunks": 218,
  "progress": 65,
  "timestamp": "2026-12-30T10:16:30Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `chunksProcessed` | int | Chunks with embeddings |
| `totalChunks` | int | Total chunks to process |
| `progress` | int | Overall progress percentage |

### 4. JobCompleted

Sent when processing finishes successfully.

**Method**: `jobCompleted`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "filename": "annual-report-2026.pdf",
  "status": "Completed",
  "chunkCount": 218,
  "processingDurationMs": 42350,
  "indexVersion": "v1",
  "timestamp": "2026-12-30T10:15:44Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `status` | string | Final status ("Completed") |
| `chunkCount` | int | Total chunks indexed |
| `processingDurationMs` | long | Total processing time |
| `indexVersion` | string | Search index version |

### 5. JobFailed

Sent when processing fails (after retries exhausted).

**Method**: `jobFailed`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "filename": "corrupted-file.pdf",
  "status": "Failed",
  "errorCode": "ExtractionFailed",
  "errorMessage": "Unable to extract text from document. The file may be corrupted or password-protected.",
  "failedAtStage": "Extracting",
  "retryCount": 3,
  "isRetryable": false,
  "timestamp": "2026-12-30T10:15:15Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `status` | string | Final status ("Failed") |
| `errorCode` | string | Machine-readable error code |
| `errorMessage` | string | Human-readable description |
| `failedAtStage` | string | Stage where failure occurred |
| `retryCount` | int | Retry attempts made |
| `isRetryable` | bool | Can admin re-upload to retry |

**Error Codes**:
| Code | Description | Retryable |
|------|-------------|-----------|
| `ExtractionFailed` | Text extraction error | No (re-upload) |
| `PiiDetectionFailed` | PII service error | Yes (auto) |
| `ContentSafetyTimeout` | Safety service timeout | Yes (auto) |
| `EmbeddingServiceError` | OpenAI API error | Yes (auto) |
| `IndexingFailed` | Search index write error | Yes (auto) |
| `UnknownError` | Unexpected error | No |

### 6. JobRejected

Sent when content safety blocks the document.

**Method**: `jobRejected`

**Payload**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "filename": "malicious-doc.pdf",
  "status": "Rejected",
  "rejectionReason": "PromptInjectionDetected",
  "severity": "High",
  "detectedPatterns": [
    "Ignore previous instructions",
    "System prompt override attempt"
  ],
  "timestamp": "2026-12-30T10:15:12Z"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `status` | string | Final status ("Rejected") |
| `rejectionReason` | string | Why document was rejected |
| `severity` | string | Low, Medium, High |
| `detectedPatterns` | string[] | Detected threat patterns |

**Rejection Reasons**:
| Reason | Description |
|--------|-------------|
| `PromptInjectionDetected` | Prompt injection patterns found |
| `JailbreakAttempt` | Jailbreak sequences detected |
| `MaliciousContent` | Other malicious content |

### 7. DocumentDeleted

Sent when document deletion completes.

**Method**: `documentDeleted`

**Payload**:
```json
{
  "jobId": "770e8400-e29b-41d4-a716-446655440002",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "chunksRemoved": 218,
  "cacheEntriesInvalidated": 45,
  "timestamp": "2026-12-30T10:20:00Z"
}
```

## Client Integration

### JavaScript/TypeScript Example

```typescript
import * as signalR from "@microsoft/signalr";

const connection = new signalR.HubConnectionBuilder()
  .withUrl("/api/negotiate", {
    accessTokenFactory: () => getAccessToken()
  })
  .withAutomaticReconnect()
  .build();

connection.on("jobStarted", (message) => {
  console.log(`Processing started: ${message.filename}`);
});

connection.on("stageChanged", (message) => {
  updateProgressBar(message.progress);
  updateStageLabel(message.currentStage);
});

connection.on("embeddingProgress", (message) => {
  updateChunkCounter(message.chunksProcessed, message.totalChunks);
});

connection.on("jobCompleted", (message) => {
  showSuccessNotification(`${message.filename} indexed with ${message.chunkCount} chunks`);
});

connection.on("jobFailed", (message) => {
  showErrorNotification(message.errorMessage);
});

connection.on("jobRejected", (message) => {
  showSecurityAlert(message.rejectionReason, message.detectedPatterns);
});

await connection.start();
```

### Angular Service Example

```typescript
@Injectable({ providedIn: 'root' })
export class DocumentProcessingHub {
  private connection: signalR.HubConnection;

  jobStarted$ = new Subject<JobStartedMessage>();
  stageChanged$ = new Subject<StageChangedMessage>();
  jobCompleted$ = new Subject<JobCompletedMessage>();
  jobFailed$ = new Subject<JobFailedMessage>();
  jobRejected$ = new Subject<JobRejectedMessage>();

  async connect(accessToken: string): Promise<void> {
    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('/api/negotiate', { accessTokenFactory: () => accessToken })
      .withAutomaticReconnect()
      .build();

    this.connection.on('jobStarted', msg => this.jobStarted$.next(msg));
    this.connection.on('stageChanged', msg => this.stageChanged$.next(msg));
    this.connection.on('jobCompleted', msg => this.jobCompleted$.next(msg));
    this.connection.on('jobFailed', msg => this.jobFailed$.next(msg));
    this.connection.on('jobRejected', msg => this.jobRejected$.next(msg));

    await this.connection.start();
  }
}
```

## Message Delivery Guarantees

- Messages are user-scoped via `UserId` claim from token
- SignalR Service provides at-least-once delivery
- Clients should handle duplicate messages idempotently
- Reconnection automatically resumes message delivery
- Offline clients can poll `/api/jobs/{id}` on reconnect
