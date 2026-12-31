# Tasks: Document Ingestion Pipeline

**Input**: [Design documents](./)

**Prerequisites**: plan.md (required), spec.md (required), research.md, data-model.md, contracts/

**Tests**: Included per constitution requirement VIII (xUnit for backend)

**Organization**: Tasks grouped by user story for independent implementation and testing.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (e.g., US1, US2)
- Include exact file paths in descriptions

## Path Conventions

Based on plan.md structure:
- **Functions project**: `src/SSD.GenAI.DocumentIngestion/`
- **Contracts project**: `src/SSD.GenAI.DocumentIngestion.Contracts/`
- **Search index project**: `src/SSD.GenAI.SearchIndex/`
- **Tests**: `tests/SSD.GenAI.DocumentIngestion.Tests/`
- **Infrastructure**: `infra/`
- **CI/CD**: `.github/workflows/`

---

## Phase 1: Setup (Project Initialization)

**Purpose**: Create solution structure, configure projects, and establish base dependencies

- [X] T001 Create solution file `SSD.GenAI.sln` at repository root
- [X] T002 [P] Create Azure Functions project `src/SSD.GenAI.DocumentIngestion/SSD.GenAI.DocumentIngestion.csproj` targeting .NET 10 isolated worker
- [X] T003 [P] Create contracts class library `src/SSD.GenAI.DocumentIngestion.Contracts/SSD.GenAI.DocumentIngestion.Contracts.csproj` targeting .NET 10
- [X] T004 [P] Create search index utilities project `src/SSD.GenAI.SearchIndex/SSD.GenAI.SearchIndex.csproj` targeting .NET 10
- [X] T005 [P] Create xUnit test project `tests/SSD.GenAI.DocumentIngestion.Tests/SSD.GenAI.DocumentIngestion.Tests.csproj`
- [X] T006 Add NuGet package references to Functions project per research.md: Azure Durable Functions SDK, Azure.AI.DocumentIntelligence, Azure.AI.OpenAI, Azure.Search.Documents, Azure.AI.ContentSafety, Microsoft.Azure.SignalR, Azure.Identity, StackExchange.Redis, OpenTelemetry.Exporter.AzureMonitor, Microsoft.ML.Tokenizers
- [X] T007 [P] Configure `src/SSD.GenAI.DocumentIngestion/host.json` with Durable Functions settings and extension bundles
- [X] T008 [P] Create `src/SSD.GenAI.DocumentIngestion/local.settings.json.template` with placeholder configuration values (no secrets)
- [X] T009 [P] Create `.editorconfig` at repository root with C# coding conventions
- [X] T010 [P] Create `.gitignore` with .NET, Azure Functions, and IDE exclusions

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Core infrastructure that ALL user stories depend on - MUST complete before any user story

**⚠️ CRITICAL**: No user story work can begin until this phase is complete

### Infrastructure as Code (Bicep)

- [X] T011 [P] Create `infra/modules/managedIdentity.bicep` for user-assigned managed identity
- [X] T012 [P] Create `infra/modules/storageAccount.bicep` with blob container "documents" and table storage for jobs
- [X] T013 [P] Create `infra/modules/applicationInsights.bicep` with Log Analytics workspace
- [X] T014 [P] Create `infra/modules/openai.bicep` with text-embedding-3-small deployment
- [X] T015 [P] Create `infra/modules/contentSafety.bicep` for Azure AI Content Safety
- [X] T016 [P] Create `infra/modules/aiSearch.bicep` with index schema per contracts/search-index-schema.md
- [X] T017 [P] Create `infra/modules/signalr.bicep` in serverless mode
- [X] T018 [P] Create `infra/modules/redis.bicep` for Azure Managed Redis
- [X] T019 [P] Create `infra/modules/functionApp.bicep` with VNet integration and managed identity assignment
- [X] T020 Create `infra/modules/privateEndpoints.bicep` with private endpoints and DNS zones for all services per research.md section 12
- [X] T021 Create `infra/main.bicep` composing all modules with parameter references
- [X] T022 [P] Create `infra/parameters/dev.bicepparam` with development environment values
- [X] T023 [P] Create `infra/parameters/staging.bicepparam` with staging environment values
- [X] T024 [P] Create `infra/parameters/prod.bicepparam` with production environment values

### CI/CD Pipelines

- [X] T025 [P] Create `.github/workflows/ci.yml` with build, test, and security scan stages
- [X] T026 [P] Create `.github/workflows/cd.yml` with environment deployments and approval gates per constitution VII

### Core Models (Shared across stories)

- [X] T027 [P] Create `src/SSD.GenAI.DocumentIngestion/Models/DocumentMetadata.cs` with fields per data-model.md `Document` entity including validation for `Document.filename` (max 255 chars), `Document.fileSizeBytes` (max 52,428,800), `Document.contentType` (PDF/DOCX MIME), `Document.allowedRoles` (min 1 role)
- [X] T028 [P] Create `src/SSD.GenAI.DocumentIngestion/Models/ProcessingJob.cs` with fields per data-model.md `ProcessingJob` entity including `ProcessingJob.status` enum (Queued/Processing/Completed/Failed/Rejected), `ProcessingJob.currentStage` enum, `ProcessingJob.retryCount` (0-3)
- [X] T029 [P] Create `src/SSD.GenAI.DocumentIngestion/Models/TextChunk.cs` with fields per data-model.md `Chunk` including `Chunk.sequence` (0-based monotonic)
- [X] T030 [P] Create `src/SSD.GenAI.DocumentIngestion/Models/IndexedChunk.cs` with Azure Search attributes per contracts/search-index-schema.md including `IndexedChunk.contentVector` (float[1536])
- [X] T031 [P] Create `src/SSD.GenAI.DocumentIngestion/Models/JobStatus.cs` enum with Queued, Processing, Completed, Failed, Rejected values

### Contracts (Shared DTOs)

- [X] T032 [P] Create `src/SSD.GenAI.DocumentIngestion.Contracts/SignalRMessages/JobStatusMessage.cs` per data-model.md `JobStatusMessage` entity
- [X] T033 [P] Create `src/SSD.GenAI.DocumentIngestion.Contracts/SignalRMessages/JobCompletedMessage.cs` per contracts/signalr-messages.md
- [X] T034 [P] Create `src/SSD.GenAI.DocumentIngestion.Contracts/ApiContracts/JobStatusResponse.cs` per contracts/api-endpoints.md
- [X] T035 [P] Create `src/SSD.GenAI.DocumentIngestion.Contracts/ApiContracts/DeleteDocumentRequest.cs` per contracts/api-endpoints.md

### Core Services (Shared infrastructure)

- [X] T036 Create `src/SSD.GenAI.DocumentIngestion/Infrastructure/TelemetryConfiguration.cs` with OpenTelemetry setup per research.md section 11 including custom metrics (document.processing.duration, document.chunk.count, document.safety.rejected)
- [X] T037 Create `src/SSD.GenAI.DocumentIngestion/Infrastructure/RetryPolicies.cs` with exponential backoff policies (3 retries) per spec.md FR-020/FR-021
- [X] T038 Create `src/SSD.GenAI.DocumentIngestion/Program.cs` with DI registration, OpenTelemetry, and service configuration using DefaultAzureCredential per constitution V

### Search Index Utilities

- [X] T039 Create `src/SSD.GenAI.SearchIndex/IndexSchemaBuilder.cs` to build index definition per contracts/search-index-schema.md with HNSW configuration (m=4, efConstruction=400, efSearch=500)
- [X] T040 Create `src/SSD.GenAI.SearchIndex/AliasManager.cs` for zero-downtime alias swap per research.md section 10
- [X] T041 Create `src/SSD.GenAI.SearchIndex/IndexVersionManager.cs` for index versioning operations

**Checkpoint**: Foundation ready - user story implementation can now begin

---

## Phase 3: User Story 1 - Admin Uploads New Document (Priority: P1) 🎯 MVP

**Goal**: Enable admins to upload PDF/Word documents and have them processed through the full pipeline (extract → PII redact → chunk → embed → index)

**Independent Test**: Upload a sample PDF, receive job ID, observe SignalR updates, verify chunks appear in search index with correct metadata

### Tests for User Story 1

- [X] T042 [P] [US1] Create unit test `tests/SSD.GenAI.DocumentIngestion.Tests/Unit/TextChunkerTests.cs` validating chunking per data-model.md Chunk Generation rules (400-600 tokens target, 45-55 token overlap, min 10 tokens)
- [X] T043 [P] [US1] Create unit test `tests/SSD.GenAI.DocumentIngestion.Tests/Unit/ContentHashTests.cs` for SHA-256 hash generation per data-model.md `Document.contentHash` (64 hex chars)
- [X] T044 [P] [US1] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/DocumentOrchestrationTests.cs` for end-to-end processing flow, including edge cases: empty content extraction (Word with only images), oversized file rejection (>50MB), and corrupted/password-protected file handling per spec.md Edge Cases
- [X] T045 [P] [US1] Create contract test `tests/SSD.GenAI.DocumentIngestion.Tests/Contract/ApiContractTests.cs` for job status endpoint per contracts/api-endpoints.md, including polling behavior validation (multiple sequential requests return consistent state progression per FR-004)

### Service Interfaces

- [X] T046 [P] [US1] Create `src/SSD.GenAI.DocumentIngestion/Services/IDocumentExtractor.cs` interface for text extraction
- [X] T047 [P] [US1] Create `src/SSD.GenAI.DocumentIngestion/Services/IPiiDetectionService.cs` interface for PII detection
- [X] T048 [P] [US1] Create `src/SSD.GenAI.DocumentIngestion/Services/ITextChunker.cs` interface for recursive chunking
- [X] T049 [P] [US1] Create `src/SSD.GenAI.DocumentIngestion/Services/IEmbeddingService.cs` interface for vector generation
- [X] T050 [P] [US1] Create `src/SSD.GenAI.DocumentIngestion/Services/ISearchIndexService.cs` interface for chunk indexing

### Service Implementations

- [X] T051 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/DocumentExtractor.cs` using Azure.AI.DocumentIntelligence with prebuilt-read model per research.md section 1
- [X] T052 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/PiiDetectionService.cs` using Azure AI Content Safety PII detection per research.md section 4
- [X] T053 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/PiiRedactionService.cs` to replace PII with category placeholders ([PERSON_NAME], [SSN], etc.) per research.md section 4
- [X] T054 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/TextChunker.cs` with recursive splitting algorithm per research.md section 5 using Microsoft.ML.Tokenizers (cl100k_base)
- [X] T055 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/EmbeddingService.cs` using Azure OpenAI text-embedding-3-small with batch size 16 per research.md section 2
- [X] T056 [US1] Implement `src/SSD.GenAI.DocumentIngestion/Services/SearchIndexService.cs` for batch chunk indexing with allowedRoles per contracts/search-index-schema.md

### Idempotency Infrastructure

- [X] T057 [US1] Create `src/SSD.GenAI.DocumentIngestion/Infrastructure/IdempotencyService.cs` with Table Storage operations per data-model.md `IdempotencyRecord` entity including `IdempotencyRecord.PartitionKey` (first 2 chars of hash), `IdempotencyRecord.RowKey` (full SHA-256)
- [X] T058 [P] [US1] Create unit test `tests/SSD.GenAI.DocumentIngestion.Tests/Unit/IdempotencyServiceTests.cs` for content hash deduplication

### Activity Functions

- [X] T059 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/ExtractTextActivity.cs` calling DocumentExtractor service
- [X] T060 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/DetectPiiActivity.cs` calling PiiDetectionService
- [X] T061 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/RedactPiiActivity.cs` calling PiiRedactionService
- [X] T062 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/ChunkTextActivity.cs` calling TextChunker service
- [X] T063 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/GenerateEmbeddingActivity.cs` calling EmbeddingService for single chunk (fan-out target)
- [X] T064 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/IndexChunksActivity.cs` calling SearchIndexService for batch indexing (fan-in)

### Orchestration

- [X] T065 [US1] Create `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentProcessingOrchestration.cs` implementing full pipeline with fan-out/fan-in per research.md section 6

### Blob Trigger

- [X] T066 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/BlobTriggerFunction.cs` to trigger orchestration on blob upload with metadata extraction per data-model.md `Document` blob metadata

### HTTP Functions

- [X] T067 [US1] Create `src/SSD.GenAI.DocumentIngestion/Functions/HttpFunctions/JobStatusFunction.cs` implementing GET /api/jobs/{id} per contracts/api-endpoints.md

**Checkpoint**: User Story 1 complete - documents can be uploaded, processed, and indexed

---

## Phase 4: User Story 2 - Prompt Injection Detection (Priority: P1)

**Goal**: Scan all documents for prompt injection before indexing, reject malicious content

**Independent Test**: Upload document containing "Ignore previous instructions" and verify rejection with appropriate SignalR notification

### Tests for User Story 2

- [X] T068 [P] [US2] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/ContentSafetyTests.cs` for prompt injection detection and rejection

### Implementation

- [X] T069 [P] [US2] Create `src/SSD.GenAI.DocumentIngestion/Services/IContentSafetyService.cs` interface for prompt shield scanning
- [X] T070 [US2] Implement `src/SSD.GenAI.DocumentIngestion/Services/ContentSafetyService.cs` using Azure AI Content Safety Prompt Shields per research.md section 4
- [X] T071 [US2] Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/ScanContentSafetyActivity.cs` calling ContentSafetyService
- [X] T072 [US2] Update `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentProcessingOrchestration.cs` to include content safety check after PII redaction, returning Rejected status per data-model.md state machine

**Checkpoint**: User Story 2 complete - prompt injection attempts are blocked

---

## Phase 5: User Story 3 - Admin Updates Existing Document (Priority: P2)

**Goal**: When a document with existing documentId is uploaded, remove old chunks before indexing new ones

**Independent Test**: Upload document v1, verify indexing, upload document v2 to same documentId, verify only v2 chunks exist

### Tests for User Story 3

- [X] T073 [P] [US3] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/DocumentUpdateTests.cs` for chunk replacement flow

### Implementation

- [X] T074 [US3] Add method to `src/SSD.GenAI.DocumentIngestion/Services/SearchIndexService.cs` to delete all chunks by documentId
- [X] T075 [US3] Update `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentProcessingOrchestration.cs` to detect existing documentId via IdempotencyService and delete old chunks before indexing new ones per data-model.md Document Update cascading operations
- [X] T076 [US3] Add "updating" status notifications to orchestration for SignalR progress updates

**Checkpoint**: User Story 3 complete - document updates replace old content atomically

---

## Phase 6: User Story 4 - Admin Deletes Document (Priority: P2)

**Goal**: Enable admins to delete documents and all associated chunks via API endpoint

**Independent Test**: Upload and index document, call DELETE endpoint, verify no chunks remain in search index

### Tests for User Story 4

- [X] T077 [P] [US4] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/DocumentDeletionTests.cs` for cascading delete flow

### Implementation

- [X] T078 [US4] Create `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentDeletionOrchestration.cs` for delete workflow per data-model.md Document Delete cascading operations
- [X] T079 [US4] Create `src/SSD.GenAI.DocumentIngestion/Functions/HttpFunctions/DeleteDocumentFunction.cs` implementing DELETE /api/documents/{id} per contracts/api-endpoints.md
- [X] T080 [US4] Add delete activity to remove blob from storage after index cleanup

**Checkpoint**: User Story 4 complete - documents can be fully removed from system

---

## Phase 7: User Story 5 - Role-Based Access on Chunks (Priority: P2)

**Goal**: Ensure allowedRoles propagate to indexed chunks and search filters enforce access control

**Independent Test**: Upload document with allowedRoles=["Executive","Finance"], search as Admin user (no match), search as Finance user (chunks returned)

### Tests for User Story 5

- [X] T081 [P] [US5] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/SearchIndexTests.cs` for role-based filtering

### Implementation

- [X] T082 [US5] Verify `src/SSD.GenAI.DocumentIngestion/Services/SearchIndexService.cs` correctly sets allowedRoles field per data-model.md `IndexedChunk.allowedRoles` (inherited from document)
- [X] T083 [US5] Add method to SearchIndexService for search with OData role filter per contracts/search-index-schema.md Security Filtering section
- [X] T084 [US5] Add validation that document upload includes at least one role per data-model.md Document Upload validation rules

**Checkpoint**: User Story 5 complete - chunks are access-controlled by role

---

## Phase 8: User Story 6 - Live Processing Status Updates (Priority: P2)

**Goal**: Push real-time status updates to admins via SignalR as processing progresses

**Independent Test**: Upload document while connected to SignalR, verify messages received for each stage transition per contracts/signalr-messages.md

### Tests for User Story 6

- [X] T085 [P] [US6] Create integration test `tests/SSD.GenAI.DocumentIngestion.Tests/Integration/SignalRNotificationTests.cs` for real-time status delivery

### Implementation

- [X] T086 [P] [US6] Create `src/SSD.GenAI.DocumentIngestion/Services/ISignalRNotificationService.cs` interface for push notifications
- [X] T087 [US6] Implement `src/SSD.GenAI.DocumentIngestion/Services/SignalRNotificationService.cs` using SignalR output binding per research.md section 7
- [X] T088 [US6] Create `src/SSD.GenAI.DocumentIngestion/Functions/HttpFunctions/NegotiateFunction.cs` for SignalR connection negotiation per contracts/api-endpoints.md
- [X] T089 [US6] Update `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentProcessingOrchestration.cs` to call SignalRNotificationService after each stage transition per contracts/signalr-messages.md StageChanged message
- [X] T090 [US6] Add SignalR messages for JobStarted, JobCompleted, JobFailed, JobRejected per contracts/signalr-messages.md
- [X] T090a [US6] Implement EmbeddingProgress SignalR message in GenerateEmbeddingActivity.cs to report chunk progress during fan-out phase per contracts/signalr-messages.md (chunksProcessed/totalChunks)

**Checkpoint**: User Story 6 complete - admins receive live status updates

---

## Phase 9: Cache Invalidation (Cross-Cutting)

**Goal**: Invalidate semantic cache entries when documents are updated or deleted per constitution IX

### Tests

- [X] T091 [P] Create unit test `tests/SSD.GenAI.DocumentIngestion.Tests/Unit/CacheInvalidationTests.cs` for Redis operations

### Implementation

- [X] T092 [P] Create `src/SSD.GenAI.DocumentIngestion/Services/ICacheInvalidationService.cs` interface
- [X] T093 Implement `src/SSD.GenAI.DocumentIngestion/Services/CacheInvalidationService.cs` using StackExchange.Redis with PUBLISH/DELETE pattern per research.md section 8
- [X] T094 Create `src/SSD.GenAI.DocumentIngestion/Functions/ActivityFunctions/InvalidateCacheActivity.cs` calling CacheInvalidationService
- [X] T095 Update `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentProcessingOrchestration.cs` to call cache invalidation after indexing
- [X] T096 Update `src/SSD.GenAI.DocumentIngestion/Orchestrations/DocumentDeletionOrchestration.cs` to call cache invalidation after chunk deletion

---

## Phase 10: Admin Reindex & Index Management (Cross-Cutting)

**Goal**: Enable zero-downtime reindexing via alias swap per research.md section 10

### Implementation

- [X] T097 Create `src/SSD.GenAI.DocumentIngestion/Functions/HttpFunctions/ReindexFunction.cs` implementing POST /api/admin/reindex per contracts/api-endpoints.md
- [X] T098 Create `src/SSD.GenAI.DocumentIngestion/Functions/HttpFunctions/IndexHealthFunction.cs` implementing GET /api/admin/index/health per contracts/api-endpoints.md
- [X] T099 Create `src/SSD.GenAI.DocumentIngestion/Orchestrations/ReindexOrchestration.cs` to process all documents to new index version and swap alias

---

## Phase 11: Polish & Cross-Cutting Concerns

**Purpose**: Final improvements affecting multiple user stories

### Error Handling & Logging

- [X] T100 [P] Add structured logging with correlation IDs to all activity functions per spec.md FR-018
- [X] T101 [P] Add error classification (transient vs permanent) to all service implementations per spec.md FR-021
- [X] T102 Implement global exception handling in orchestrations with appropriate SignalR notifications

### Validation & Security

- [X] T103 [P] Add input validation to BlobTriggerFunction for file size (50MB max) and content type per data-model.md Document Upload validation
- [X] T104 [P] Add authentication middleware to all HTTP functions per constitution X
- [X] T105 [P] Add rate limiting configuration to host.json per contracts/api-endpoints.md Rate Limits
- [X] T105a [P] Add CORS configuration to host.json with explicit allowed origins per constitution X (CORS policies MUST be explicitly configured)

### Observability

- [X] T106 Add custom OpenTelemetry spans to orchestration per research.md section 11 (extract-text, pii-detection, content-safety, chunking, embedding-batch, indexing)
- [X] T107 Add custom metrics collection (document.processing.duration, document.chunk.count, document.safety.rejected) per research.md section 11

### Final Validation

- [ ] T108 Run all scenarios from quickstart.md to validate end-to-end functionality
- [ ] T109 Verify constitution compliance checklist (all 10 principles)
- [ ] T110 Code review and cleanup

---

## Dependencies & Execution Order

### Phase Dependencies

- **Phase 1 (Setup)**: No dependencies - can start immediately
- **Phase 2 (Foundational)**: Depends on Phase 1 - BLOCKS all user stories
- **Phases 3-8 (User Stories)**: All depend on Phase 2 completion
- **Phases 9-10 (Cross-Cutting)**: Depend on core user stories (Phases 3-8)
- **Phase 11 (Polish)**: Depends on all previous phases

### User Story Dependencies

| Story | Can Start After | Dependencies on Other Stories |
|-------|-----------------|-------------------------------|
| US1 (Upload) | Phase 2 | None - core functionality |
| US2 (Safety) | Phase 2 | Integrates with US1 orchestration |
| US3 (Update) | Phase 2 | Uses US1 indexing, extends orchestration |
| US4 (Delete) | Phase 2 | Uses US1 search service |
| US5 (RBAC) | Phase 2 | Uses US1 indexing |
| US6 (SignalR) | Phase 2 | Integrates with US1 orchestration |

### Within Each User Story

1. Tests MUST be written and FAIL before implementation
2. Interfaces before implementations
3. Services before activity functions
4. Activity functions before orchestration updates
5. Story complete and testable before moving to next

### Parallel Opportunities

**Phase 1 (Setup)** - All [P] tasks can run in parallel:
- T002, T003, T004, T005 (project creation)
- T007, T008, T009, T010 (configuration files)

**Phase 2 (Foundational)** - Bicep modules can run in parallel:
- T011-T024 (all infrastructure modules)
- T027-T035 (all models and contracts)
- T039-T041 (search index utilities)

**Within User Stories** - Tests and interfaces can run in parallel:
- All test tasks marked [P]
- All interface definitions marked [P]

---

## Parallel Example: User Story 1

```bash
# Launch all tests for User Story 1 together:
Task: "Create unit test TextChunkerTests.cs in tests/Unit/"
Task: "Create unit test ContentHashTests.cs in tests/Unit/"
Task: "Create integration test DocumentOrchestrationTests.cs in tests/Integration/"
Task: "Create contract test ApiContractTests.cs in tests/Contract/"

# Launch all service interfaces together:
Task: "Create IDocumentExtractor.cs in Services/"
Task: "Create IPiiDetectionService.cs in Services/"
Task: "Create ITextChunker.cs in Services/"
Task: "Create IEmbeddingService.cs in Services/"
Task: "Create ISearchIndexService.cs in Services/"
```

---

## Implementation Strategy

### MVP First (User Story 1 + User Story 2 Only)

1. Complete Phase 1: Setup
2. Complete Phase 2: Foundational (CRITICAL - blocks all stories)
3. Complete Phase 3: User Story 1 (Core Upload)
4. Complete Phase 4: User Story 2 (Content Safety)
5. **STOP and VALIDATE**: Test full upload pipeline with safe and unsafe documents
6. Deploy to dev environment for validation

### Incremental Delivery

1. **MVP**: Setup + Foundational + US1 + US2 → Core secure document ingestion
2. **v1.1**: Add US3 (Update) + US4 (Delete) → Document lifecycle management
3. **v1.2**: Add US5 (RBAC) + US6 (SignalR) → Access control + real-time UX
4. **v1.3**: Add Phase 9-10 (Cache + Reindex) → Operational readiness
5. **v1.4**: Add Phase 11 (Polish) → Production hardening

### Parallel Team Strategy

With multiple developers after Phase 2:

- **Developer A**: User Story 1 (core pipeline)
- **Developer B**: User Story 2 (content safety) - can start in parallel
- **Developer C**: Bicep infrastructure refinement

After US1/US2 complete:
- **Developer A**: User Story 3 + 4 (document lifecycle)
- **Developer B**: User Story 5 + 6 (RBAC + SignalR)
- **Developer C**: Phase 9-10 (cache + reindex)

---

## Notes

- [P] tasks = different files, no dependencies
- [Story] label maps task to specific user story for traceability
- Each user story is independently completable and testable
- Verify tests fail before implementing per constitution VIII
- Commit after each task or logical group
- Stop at any checkpoint to validate story independently
- All Azure service calls MUST use DefaultAzureCredential per constitution V
- All data model constraints are defined in data-model.md - implementations cite that document
