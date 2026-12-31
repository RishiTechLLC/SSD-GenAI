# Feature Specification: Document Ingestion Pipeline

**Feature Branch**: `001-document-ingestion-pipeline`

**Created**: 2026-12-30

**Status**: Draft

**Input**: User description: "Admins upload PDF and Word files to Blob Storage. Extract text, split it with recursive chunking (about 500 tokens, 10% overlap), create embeddings, and index each chunk in Azure AI Search with content, contentVector, documentId and allowedRoles. Scan documents for prompt injection before indexing. When a document is updated or deleted, replace or remove its old chunks and clear related cache entries."

## Clarifications

### Session 2026-12-30

- Q: Should document processing happen synchronously or asynchronously? → A: Asynchronous with SignalR - Admin gets immediate job ID and receives live status updates via SignalR push notifications
- Q: What is the expected document volume the system should support? → A: 100 documents/day maximum, 50MB max file size
- Q: Should failed documents be automatically retried or require manual re-upload? → A: Auto-retry transient failures (3 attempts), manual re-upload for permanent failures

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Admin Uploads New Document (Priority: P1)

An administrator uploads a PDF or Word document through the admin interface. The system immediately returns a job ID and processes the document asynchronously by extracting text, scanning for prompt injection threats, chunking the content, generating embeddings, and indexing the chunks in search with role-based access control metadata. The admin receives live status updates via SignalR as processing progresses through each stage.

**Why this priority**: This is the core functionality - without document ingestion, no content exists to search. This story delivers the foundational value proposition.

**Independent Test**: Can be fully tested by uploading a sample PDF, receiving a job ID, observing live status updates via SignalR, then verifying the document appears in the search index with correct chunks and metadata.

**Acceptance Scenarios**:

1. **Given** an admin is authenticated and authorized, **When** they upload a valid PDF file, **Then** the system returns a job ID immediately (within 2 seconds) and queues the document for processing
2. **Given** a document is queued for processing, **When** each processing stage completes (extracting/scanning/chunking/embedding/indexing), **Then** the admin receives a live status update via SignalR
3. **Given** a document is uploaded, **When** text extraction completes, **Then** the full text content is extracted preserving logical reading order
4. **Given** extracted text is available, **When** chunking occurs, **Then** the text is split into chunks of approximately 500 tokens with 10% overlap between consecutive chunks
5. **Given** chunks are created, **When** embedding generation runs, **Then** each chunk has a vector embedding created
6. **Given** embeddings are ready, **When** indexing completes, **Then** each chunk is stored in search with content, contentVector, documentId, and allowedRoles fields
7. **Given** processing completes successfully, **When** the admin receives the final SignalR notification, **Then** they see confirmation of successful indexing with chunk count

---

### User Story 2 - Prompt Injection Detection (Priority: P1)

Before any document content is indexed, the system scans the extracted text for potential prompt injection attacks. Documents containing malicious content are flagged and blocked from indexing to protect downstream AI interactions.

**Why this priority**: Security is non-negotiable per constitution. Prompt injection in documents could compromise AI responses and affect all users who search that content.

**Independent Test**: Can be tested by uploading a document containing known prompt injection patterns and verifying it is rejected with appropriate notification to the admin via SignalR.

**Acceptance Scenarios**:

1. **Given** text has been extracted from a document, **When** content safety scanning runs, **Then** the entire document text is analyzed for prompt injection patterns
2. **Given** prompt injection is detected in a document, **When** scanning completes, **Then** the document is rejected and NOT indexed
3. **Given** a document is rejected for safety reasons, **When** the admin receives the SignalR notification, **Then** they see a clear explanation that the document was blocked due to potential prompt injection
4. **Given** a document passes safety scanning, **When** scanning completes, **Then** processing continues to chunking and indexing

---

### User Story 3 - Admin Updates Existing Document (Priority: P2)

An administrator uploads a new version of a previously indexed document. The system removes all old chunks from the search index, clears any cached query results that referenced those chunks, and processes the new version.

**Why this priority**: Document updates are common in real-world usage. Without proper update handling, stale content persists in search results, degrading user trust.

**Independent Test**: Can be tested by uploading document v1, verifying indexing, then uploading document v2 to the same document ID and confirming only v2 chunks exist in the index.

**Acceptance Scenarios**:

1. **Given** an admin uploads a document with the same documentId as an existing indexed document, **When** the upload is received, **Then** the system identifies this as an update operation
2. **Given** an update is detected, **When** processing begins, **Then** all existing chunks with that documentId are removed from the search index before new chunks are added
3. **Given** old chunks are removed, **When** cache invalidation runs, **Then** all cached query results referencing the old documentId are cleared
4. **Given** cleanup completes, **When** the new document version is processed, **Then** it follows the same extraction, scanning, chunking, embedding, and indexing flow as new documents

---

### User Story 4 - Admin Deletes Document (Priority: P2)

An administrator deletes a document from the system. All associated chunks are removed from the search index and related cache entries are invalidated.

**Why this priority**: Deletion is essential for content governance, compliance, and user control. Users must be able to remove content completely.

**Independent Test**: Can be tested by uploading and indexing a document, then deleting it and confirming no chunks with that documentId remain in the search index.

**Acceptance Scenarios**:

1. **Given** an admin is authenticated and authorized, **When** they request deletion of a document by documentId, **Then** the deletion request is validated and accepted
2. **Given** deletion is initiated, **When** processing completes, **Then** all chunks with that documentId are removed from the search index
3. **Given** chunks are removed, **When** cache invalidation runs, **Then** all cached query results referencing the deleted documentId are cleared
4. **Given** deletion completes, **When** the admin receives the SignalR notification, **Then** they see confirmation that the document and all chunks have been removed

---

### User Story 5 - Role-Based Access on Chunks (Priority: P2)

Each indexed chunk inherits role-based access control from the source document. Only users with matching roles can retrieve chunks in search results.

**Why this priority**: Authorization is a constitution requirement. Without proper role filtering, sensitive documents could be exposed to unauthorized users.

**Independent Test**: Can be tested by uploading a document with specific allowedRoles, then searching as users with matching and non-matching roles to verify correct access control.

**Acceptance Scenarios**:

1. **Given** a document is uploaded with allowedRoles metadata, **When** chunks are indexed, **Then** each chunk includes the allowedRoles field from the source document
2. **Given** chunks are indexed with allowedRoles, **When** a user searches, **Then** only chunks where the user's roles intersect with allowedRoles are returned
3. **Given** a user has no roles matching a chunk's allowedRoles, **When** they search, **Then** that chunk is NOT included in results

---

### User Story 6 - Live Processing Status Updates (Priority: P2)

Administrators receive real-time processing status updates via SignalR as their uploaded documents progress through each stage of the ingestion pipeline.

**Why this priority**: Real-time feedback improves user experience and reduces uncertainty about processing status, especially for larger documents.

**Independent Test**: Can be tested by uploading a document and verifying that SignalR messages are received for each processing stage transition.

**Acceptance Scenarios**:

1. **Given** an admin has uploaded a document, **When** they are connected via SignalR, **Then** they receive push notifications for each status change
2. **Given** processing moves from one stage to another, **When** the transition occurs, **Then** the SignalR message includes jobId, current stage, and timestamp
3. **Given** processing fails at any stage, **When** the failure occurs, **Then** the admin receives an immediate SignalR notification with error details
4. **Given** an admin is temporarily disconnected from SignalR, **When** they reconnect, **Then** they can poll the job status endpoint to get current state

---

### Edge Cases

- What happens when a PDF is password-protected or corrupted? The system rejects the document with a clear error message indicating the file could not be processed.
- What happens when a Word document contains only images with no extractable text? The system completes processing successfully with zero chunks indexed, logs a warning that no text was extracted, and notifies admin via SignalR with chunkCount=0.
- What happens when embedding generation fails for a chunk? The system retries up to 3 times with exponential backoff; if all retries fail, the entire document processing fails and admin is notified via SignalR. Admin must manually re-upload to retry.
- What happens when the search index is temporarily unavailable? The system queues the indexing operation for retry and notifies the admin of the delay.
- What happens when a document exceeds maximum size limits? The system rejects the upload immediately (before processing begins) with a clear error indicating the 50MB size limit was exceeded. No job is created.
- What happens when SignalR connection is lost? The admin can fall back to polling the job status endpoint; status updates resume automatically when reconnected.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: System MUST accept PDF and Word (.docx) file uploads from authenticated admin users
- **FR-002**: System MUST store uploaded documents in persistent storage before processing
- **FR-003**: System MUST return a job ID immediately upon upload and process documents asynchronously
- **FR-004**: System MUST provide a job status endpoint for admins to poll processing progress
- **FR-005**: System MUST push live status updates to admins via SignalR as processing progresses through each stage
- **FR-006**: System MUST extract plain text content from PDF files preserving logical reading order
- **FR-007**: System MUST extract plain text content from Word documents including text from headers, footers, and text boxes
- **FR-008**: System MUST scan all extracted text through content safety checks for prompt injection detection before indexing
- **FR-009**: System MUST reject documents that fail prompt injection scanning and provide clear feedback to the admin
- **FR-010**: System MUST split extracted text using recursive chunking with approximately 500 tokens per chunk
- **FR-011**: System MUST maintain approximately 10% token overlap between consecutive chunks
- **FR-012**: System MUST generate vector embeddings for each text chunk
- **FR-013**: System MUST index each chunk with the following fields: content (text), contentVector (embedding), documentId (source reference), allowedRoles (access control list)
- **FR-014**: System MUST detect when an uploaded document has the same documentId as an existing indexed document
- **FR-015**: System MUST remove all existing chunks for a documentId before indexing new chunks during update operations
- **FR-016**: System MUST invalidate cached query results that reference chunks being updated or deleted
- **FR-017**: System MUST support document deletion by documentId, removing all associated chunks from the index
- **FR-018**: System MUST log all document processing events with correlation IDs for traceability
- **FR-019**: System MUST enforce role-based access control on chunk retrieval based on allowedRoles field
- **FR-020**: System MUST automatically retry transient failures (network, service unavailable) up to 3 times with exponential backoff
- **FR-021**: System MUST classify failures as transient or permanent and only auto-retry transient failures
- **FR-022**: System MUST notify admin of permanent failures requiring manual re-upload

### Key Entities

- **Document**: Represents an uploaded file; contains documentId (unique identifier), filename, file type (PDF/Word), upload timestamp, processing status, allowedRoles (list of roles permitted to access), and storage location reference
- **Chunk**: Represents a text segment from a document; contains chunkId, documentId (parent reference), content (plain text), contentVector (embedding array), sequence number (position within document), allowedRoles (inherited from document)
- **ProcessingJob**: Tracks the lifecycle of document processing; contains jobId, documentId, status (queued/extracting/scanning/chunking/embedding/indexing/completed/failed), error details if failed, timestamps for each stage

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Documents under 10MB complete full processing (upload through indexing) within 60 seconds
- **SC-002**: 100% of documents containing known prompt injection patterns are detected and blocked
- **SC-003**: Document updates result in zero stale chunks remaining in the search index
- **SC-004**: Document deletions result in zero orphaned chunks remaining in the search index
- **SC-005**: Chunk retrieval correctly enforces role-based access with zero unauthorized access incidents
- **SC-006**: 99.9% of valid documents (no corruption, no injection) successfully complete processing
- **SC-007**: Admins can view processing status within 2 seconds of requesting it
- **SC-008**: Cache invalidation completes within 5 seconds of document update or deletion
- **SC-009**: Upload requests return job ID within 2 seconds of submission
- **SC-010**: SignalR status updates are delivered within 1 second of each processing stage transition

## Assumptions

- Administrators are already authenticated via the platform's identity system before accessing document upload functionality
- The allowedRoles for a document are provided by the admin at upload time or derived from the upload location/folder structure
- Document size limits will be enforced at the upload layer (maximum 50MB per document)
- Expected volume is 100 documents per day; infrastructure should be sized accordingly
- The semantic cache is already operational per constitution requirements; this feature integrates with existing cache invalidation mechanisms
- Text extraction from scanned PDFs (OCR) is out of scope for v1; only PDFs with embedded text are supported
- Supported Word format is .docx only; legacy .doc format is out of scope
- The search index schema (content, contentVector, documentId, allowedRoles) is created as part of this feature
- Chunk token counting uses the same tokenizer as the embedding model for consistency
- SignalR hub will be authenticated using the same identity system as the API
