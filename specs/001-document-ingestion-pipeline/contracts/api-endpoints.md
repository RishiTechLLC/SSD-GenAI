# API Endpoints: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [../plan.md](../plan.md)

## Overview

HTTP endpoints exposed by the Azure Functions app for document management and job status.

**Base URL**: `https://{function-app}.azurewebsites.net/api`

**Authentication**: All endpoints require Bearer token (Entra ID) with Admin role.

## Endpoints

### 1. Get Job Status

Retrieve the current status of a processing job.

```http
GET /jobs/{jobId}
Authorization: Bearer {token}
```

**Path Parameters**:
| Parameter | Type | Description |
|-----------|------|-------------|
| `jobId` | string (GUID) | Processing job identifier |

**Response 200 OK**:
```json
{
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "filename": "annual-report-2026.pdf",
  "status": "Processing",
  "stage": "Embedding",
  "progress": 65,
  "chunkCount": 142,
  "totalChunks": 218,
  "createdAt": "2026-12-30T10:15:00Z",
  "startedAt": "2026-12-30T10:15:02Z",
  "completedAt": null,
  "errorMessage": null,
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

**Response 404 Not Found**:
```json
{
  "error": "JobNotFound",
  "message": "No job found with ID: 550e8400-e29b-41d4-a716-446655440000"
}
```

**Status Values**:
- `Queued` - Waiting to start
- `Processing` - In progress (check `stage` for details)
- `Completed` - Successfully indexed
- `Failed` - Permanent failure (check `errorMessage`)
- `Rejected` - Content safety violation

### 2. Delete Document

Remove a document and all associated chunks from the system.

```http
DELETE /documents/{documentId}
Authorization: Bearer {token}
```

**Path Parameters**:
| Parameter | Type | Description |
|-----------|------|-------------|
| `documentId` | string (GUID) | Document identifier |

**Response 202 Accepted**:
```json
{
  "jobId": "770e8400-e29b-41d4-a716-446655440002",
  "documentId": "660e8400-e29b-41d4-a716-446655440001",
  "status": "Queued",
  "message": "Document deletion queued. Monitor via SignalR or poll job status."
}
```

**Response 404 Not Found**:
```json
{
  "error": "DocumentNotFound",
  "message": "No document found with ID: 660e8400-e29b-41d4-a716-446655440001"
}
```

### 3. Trigger Reindex

Initiate a full reindex operation (admin only). Creates a new index version and swaps alias on completion.

```http
POST /admin/reindex
Authorization: Bearer {token}
Content-Type: application/json
```

**Request Body**:
```json
{
  "targetIndexVersion": "v2",
  "deleteOldIndex": false,
  "documentFilter": null
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `targetIndexVersion` | string | Yes | New index version identifier |
| `deleteOldIndex` | boolean | No | Delete old index after swap (default: false) |
| `documentFilter` | object | No | Filter to reindex subset of documents |

**Response 202 Accepted**:
```json
{
  "jobId": "880e8400-e29b-41d4-a716-446655440003",
  "targetIndex": "documents-v2",
  "currentAlias": "documents",
  "status": "Queued",
  "estimatedDocuments": 1250,
  "message": "Reindex operation queued. This may take several hours."
}
```

**Response 409 Conflict**:
```json
{
  "error": "ReindexInProgress",
  "message": "A reindex operation is already in progress. JobId: 880e8400-..."
}
```

### 4. Get Index Health

Check the health of the search index (admin only).

```http
GET /admin/index/health
Authorization: Bearer {token}
```

**Response 200 OK**:
```json
{
  "currentAlias": "documents",
  "currentIndex": "documents-v1",
  "documentCount": 1250,
  "chunkCount": 287500,
  "indexSizeBytes": 1572864000,
  "lastUpdated": "2026-12-30T09:45:00Z",
  "vectorDimensions": 1536,
  "replicaCount": 1,
  "partitionCount": 1,
  "status": "Healthy"
}
```

### 5. SignalR Negotiate

Negotiate a SignalR connection for real-time updates.

```http
POST /negotiate
Authorization: Bearer {token}
```

**Response 200 OK**:
```json
{
  "url": "https://{signalr-service}.service.signalr.net/client/?hub=documentProcessing",
  "accessToken": "eyJ0eXAiOiJKV1QiLCJhbGciOiJIUzI1NiJ9..."
}
```

## Error Responses

All endpoints return consistent error format:

```json
{
  "error": "ErrorCode",
  "message": "Human-readable description",
  "details": {
    "field": "Additional context"
  },
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

**Common Error Codes**:
| Code | HTTP Status | Description |
|------|-------------|-------------|
| `Unauthorized` | 401 | Missing or invalid token |
| `Forbidden` | 403 | Insufficient permissions (not Admin) |
| `NotFound` | 404 | Resource does not exist |
| `ValidationError` | 400 | Invalid request parameters |
| `Conflict` | 409 | Operation conflicts with current state |
| `InternalError` | 500 | Unexpected server error |

## Rate Limits

| Endpoint | Limit | Window |
|----------|-------|--------|
| `GET /jobs/{id}` | 100 | 1 minute |
| `DELETE /documents/{id}` | 10 | 1 minute |
| `POST /admin/reindex` | 1 | 1 hour |
| `GET /admin/index/health` | 10 | 1 minute |
| `POST /negotiate` | 50 | 1 minute |

## Document Upload

Documents are uploaded directly to Azure Blob Storage (not via HTTP API). The upload flow:

1. **Frontend obtains SAS token** from a separate auth endpoint (outside this feature scope)
2. **Frontend uploads to Blob Storage** using Azure Storage SDK
3. **Blob trigger fires** and creates ProcessingJob
4. **Frontend receives jobId** via SignalR notification
5. **Frontend polls job status** or subscribes to SignalR updates

This design:
- Avoids Function App bandwidth limits
- Enables direct-to-storage large file uploads
- Leverages Azure Blob Storage chunked upload for 50MB files
