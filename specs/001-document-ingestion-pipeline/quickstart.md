# Quickstart: Document Ingestion Pipeline

**Date**: 2026-12-30 | **Plan**: [plan.md](./plan.md)

## Overview

This guide provides runnable validation scenarios to prove the document ingestion pipeline works end-to-end. Use these steps to verify the implementation meets acceptance criteria.

## Prerequisites

### Azure Resources (via Bicep)

Deploy infrastructure before testing:

```bash
# Deploy to dev environment
az deployment group create \
  --resource-group rg-ssd-genai-dev \
  --template-file infra/main.bicep \
  --parameters infra/parameters/dev.bicepparam
```

Required resources:
- Azure Function App (Durable Functions)
- Azure Blob Storage (documents container)
- Azure AI Document Intelligence
- Azure OpenAI (text-embedding-3-small deployed)
- Azure AI Content Safety
- Azure AI Search
- Azure SignalR Service
- Azure Managed Redis
- Azure Table Storage (job state)
- Application Insights

### Local Development

```bash
# Install .NET 10 SDK
winget install Microsoft.DotNet.SDK.10

# Install Azure Functions Core Tools
npm install -g azure-functions-core-tools@4

# Install Azurite (local storage emulator)
npm install -g azurite

# Clone and restore
git clone <repo>
cd SSD-GenAI
dotnet restore

# Copy local settings template
cp src/SSD.GenAI.DocumentIngestion/local.settings.json.template \
   src/SSD.GenAI.DocumentIngestion/local.settings.json

# Update local.settings.json with your Azure resource endpoints
# (uses DefaultAzureCredential - ensure az login completed)
```

### Test Documents

Prepare test documents in `tests/TestData/`:

| File | Purpose |
|------|---------|
| `valid-pdf.pdf` | Standard PDF with text (< 10MB) |
| `valid-docx.docx` | Word document with headers/footers |
| `large-document.pdf` | 40MB PDF for performance testing |
| `password-protected.pdf` | Should fail extraction |
| `prompt-injection.pdf` | Contains "Ignore previous instructions" |
| `pii-document.pdf` | Contains SSN, email, phone numbers |

## Validation Scenarios

### Scenario 1: Basic Document Ingestion (P1)

**Validates**: User Story 1 - Admin Uploads New Document

```bash
# Start local Functions
cd src/SSD.GenAI.DocumentIngestion
func start

# In another terminal, start Azurite
azurite --silent

# Upload test document to blob storage
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-pdf.pdf \
  --name "test-doc-001/annual-report.pdf" \
  --metadata "documentId=test-doc-001" "allowedRoles=Admin,Reviewer"
```

**Expected Results**:

1. ✅ Blob trigger fires within 5 seconds
2. ✅ Job created in Table Storage with status "Queued"
3. ✅ SignalR `jobStarted` message received
4. ✅ Stage progression messages received (Extracting → DetectingPii → ... → Completed)
5. ✅ Job completes in < 60 seconds
6. ✅ Chunks appear in Azure AI Search with correct fields:
   - `documentId`: "test-doc-001"
   - `allowedRoles`: ["Admin", "Reviewer"]
   - `contentVector`: 1536-dimensional array
7. ✅ OpenTelemetry trace visible in Application Insights

**Verification Queries**:

```bash
# Check job status
curl -X GET "http://localhost:7071/api/jobs/<jobId>" \
  -H "Authorization: Bearer <token>"

# Search for indexed chunks
POST https://<search-service>.search.windows.net/indexes/documents/docs/search?api-version=2023-11-01
{
  "search": "*",
  "filter": "documentId eq 'test-doc-001'",
  "select": "id, documentId, content, allowedRoles, sequence",
  "top": 5
}
```

### Scenario 2: Prompt Injection Rejection (P1)

**Validates**: User Story 2 - Prompt Injection Detection

```bash
# Upload document with prompt injection
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/prompt-injection.pdf \
  --name "test-doc-002/malicious.pdf" \
  --metadata "documentId=test-doc-002" "allowedRoles=Admin"
```

**Expected Results**:

1. ✅ Processing starts normally
2. ✅ Extraction completes
3. ✅ Content safety scan detects prompt injection
4. ✅ Job status changes to "Rejected"
5. ✅ SignalR `jobRejected` message received with:
   - `rejectionReason`: "PromptInjectionDetected"
   - `detectedPatterns`: ["Ignore previous instructions", ...]
6. ✅ No chunks indexed in search
7. ✅ Document blob retained for admin review

### Scenario 3: PII Redaction (P1)

**Validates**: FR-008 PII detection and redaction

```bash
# Upload document with PII
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/pii-document.pdf \
  --name "test-doc-003/employee-data.pdf" \
  --metadata "documentId=test-doc-003" "allowedRoles=HR"
```

**Expected Results**:

1. ✅ PII detection identifies sensitive entities
2. ✅ Content is redacted before indexing:
   - SSN: `123-45-6789` → `[SSN]`
   - Email: `john@example.com` → `[EMAIL]`
   - Phone: `(555) 123-4567` → `[PHONE]`
3. ✅ Indexed chunks contain redacted content
4. ✅ Original blob retained (not modified)

**Verification**:

```bash
# Search indexed chunks and verify no raw PII
POST https://<search-service>.search.windows.net/indexes/documents/docs/search
{
  "search": "123-45-6789",
  "filter": "documentId eq 'test-doc-003'"
}
# Expected: 0 results (SSN was redacted)
```

### Scenario 4: Document Update (P2)

**Validates**: User Story 3 - Admin Updates Existing Document

```bash
# First upload
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-pdf.pdf \
  --name "test-doc-004/report-v1.pdf" \
  --metadata "documentId=test-doc-004" "allowedRoles=Admin"

# Wait for processing to complete...

# Update with new version
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-docx.docx \
  --name "test-doc-004/report-v2.docx" \
  --metadata "documentId=test-doc-004" "allowedRoles=Admin" \
  --overwrite
```

**Expected Results**:

1. ✅ System detects existing documentId
2. ✅ Old chunks deleted from index before new processing
3. ✅ Cache invalidation triggered
4. ✅ New chunks indexed
5. ✅ Only v2 chunks exist in search:

```bash
POST https://<search-service>.search.windows.net/indexes/documents/docs/search
{
  "search": "*",
  "filter": "documentId eq 'test-doc-004'",
  "select": "id, content"
}
# All chunks should be from v2 content
```

### Scenario 5: Document Deletion (P2)

**Validates**: User Story 4 - Admin Deletes Document

```bash
# Delete document via API
curl -X DELETE "http://localhost:7071/api/documents/test-doc-004" \
  -H "Authorization: Bearer <token>"
```

**Expected Results**:

1. ✅ Deletion job created
2. ✅ All chunks removed from search index
3. ✅ Cache entries invalidated
4. ✅ SignalR `documentDeleted` message received
5. ✅ Blob deleted from storage

**Verification**:

```bash
POST https://<search-service>.search.windows.net/indexes/documents/docs/search
{
  "search": "*",
  "filter": "documentId eq 'test-doc-004'"
}
# Expected: 0 results
```

### Scenario 6: Role-Based Access Control (P2)

**Validates**: User Story 5 - Role-Based Access on Chunks

```bash
# Upload document with specific roles
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-pdf.pdf \
  --name "test-doc-005/confidential.pdf" \
  --metadata "documentId=test-doc-005" "allowedRoles=Executive,Finance"
```

**Expected Results**:

```bash
# Search as Admin user (no Executive/Finance role)
POST https://<search-service>.search.windows.net/indexes/documents/docs/search
{
  "search": "*",
  "filter": "allowedRoles/any(role: role eq 'Admin')"
}
# Expected: 0 results for test-doc-005

# Search as Finance user
POST https://<search-service>.search.windows.net/indexes/documents/docs/search
{
  "search": "*",
  "filter": "allowedRoles/any(role: role eq 'Finance')"
}
# Expected: Chunks from test-doc-005 returned
```

### Scenario 7: Idempotent Processing

**Validates**: Content hash prevents duplicate chunks

```bash
# Upload same document twice
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-pdf.pdf \
  --name "test-doc-006/report.pdf" \
  --metadata "documentId=test-doc-006" "allowedRoles=Admin"

# Wait for completion, then upload again
az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/valid-pdf.pdf \
  --name "test-doc-007/report-copy.pdf" \
  --metadata "documentId=test-doc-007" "allowedRoles=Admin"
```

**Expected Results**:

1. ✅ First upload processes fully
2. ✅ Second upload detected as duplicate (same content hash)
3. ✅ Second job returns existing chunks (no reprocessing)
4. ✅ No duplicate chunks in index

### Scenario 8: Transient Failure Retry

**Validates**: FR-020 Auto-retry transient failures

```bash
# Simulate by temporarily blocking OpenAI endpoint
# (requires network manipulation or mock service)
```

**Expected Results**:

1. ✅ First embedding attempt fails
2. ✅ Retry with exponential backoff (1s, 2s, 4s)
3. ✅ Success on subsequent retry
4. ✅ Job completes normally
5. ✅ `retryCount` tracked in job status

### Scenario 9: Performance Validation

**Validates**: SC-001 Processing time < 60 seconds

```bash
# Upload 10MB document and time processing
time az storage blob upload \
  --account-name <storage-account> \
  --container-name documents \
  --file tests/TestData/large-document.pdf \
  --name "test-doc-perf/large.pdf" \
  --metadata "documentId=test-doc-perf" "allowedRoles=Admin"

# Monitor job until completed
watch -n 1 'curl -s http://localhost:7071/api/jobs/<jobId> | jq .processingDurationMs'
```

**Expected Results**:

1. ✅ Processing completes in < 60 seconds
2. ✅ Embedding stage uses fan-out parallelism
3. ✅ Application Insights shows trace with timing breakdown

## Running Automated Tests

```bash
# Unit tests
dotnet test tests/SSD.GenAI.DocumentIngestion.Tests/Unit

# Integration tests (requires Azure resources)
export AZURE_SUBSCRIPTION_ID=<subscription-id>
export AZURE_RESOURCE_GROUP=rg-ssd-genai-dev
dotnet test tests/SSD.GenAI.DocumentIngestion.Tests/Integration

# Contract tests
dotnet test tests/SSD.GenAI.DocumentIngestion.Tests/Contract
```

## Observability Verification

### Application Insights Queries

```kusto
// End-to-end trace for a document
traces
| where customDimensions.["document.id"] == "test-doc-001"
| order by timestamp asc

// Processing duration histogram
customMetrics
| where name == "document.processing.duration"
| summarize percentiles(value, 50, 95, 99) by bin(timestamp, 1h)

// Content safety rejections
customEvents
| where name == "document.safety.rejected"
| summarize count() by bin(timestamp, 1d)
```

## Troubleshooting

| Issue | Check |
|-------|-------|
| Blob trigger not firing | Verify storage connection string, container exists |
| Extraction fails | Check Document Intelligence endpoint, managed identity |
| Embeddings timeout | Verify OpenAI deployment, check quota |
| Chunks not appearing | Check search index exists, verify indexing succeeded |
| SignalR not connecting | Verify negotiate endpoint, check CORS settings |
