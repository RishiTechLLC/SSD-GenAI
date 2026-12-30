<!--
╔════════════════════════════════════════════════════════════════════════════╗
║                         SYNC IMPACT REPORT                                 ║
╠════════════════════════════════════════════════════════════════════════════╣
║ Version Change: (new) → 1.0.0                                              ║
║ Bump Rationale: Initial constitution ratification                          ║
╠════════════════════════════════════════════════════════════════════════════╣
║ Added Sections:                                                            ║
║   - Core Principles (10 principles)                                        ║
║     I. Technology Stack                                                    ║
║     II. Cloud-Native Azure Services                                        ║
║     III. Identity & Authorization                                          ║
║     IV. Content Safety (NON-NEGOTIABLE)                                    ║
║     V. Secrets & Managed Identity (NON-NEGOTIABLE)                         ║
║     VI. Infrastructure as Code                                             ║
║     VII. CI/CD Pipeline                                                    ║
║     VIII. Testing Requirements                                             ║
║     IX. Semantic Caching                                                   ║
║     X. API Security                                                        ║
║   - Technology Stack Requirements                                          ║
║   - Development Workflow                                                   ║
║   - Governance                                                             ║
╠════════════════════════════════════════════════════════════════════════════╣
║ Removed Sections: None (initial creation)                                  ║
║ Follow-up TODOs: None                                                      ║
╚════════════════════════════════════════════════════════════════════════════╝
Remove this block before committing.
-->

# SSD-GenAI Constitution

## Core Principles

### I. Technology Stack

The application MUST be built using the following core technologies:
- **Backend**: .NET 10 Web API
- **Frontend**: Angular (latest LTS version)
- **Search**: Azure AI Search
- **AI Services**: Azure OpenAI
- **Content Moderation**: Azure AI Content Safety
- **Caching**: Azure Managed Redis (semantic caching)

**Rationale**: Standardized technology choices ensure team consistency, reduce onboarding friction,
and leverage Azure's integrated ecosystem for AI-powered applications.

### II. Cloud-Native Azure Services

All AI and search capabilities MUST use Azure-managed services:
- Azure OpenAI for LLM interactions
- Azure AI Search for vector and hybrid search
- Azure AI Content Safety for moderation
- Azure Managed Redis for semantic caching

Third-party AI services or self-hosted models are NOT permitted without explicit governance
amendment.

**Rationale**: Azure-managed services provide enterprise SLAs, compliance certifications, and
seamless integration with identity and networking infrastructure.

### III. Identity & Authorization

- Authentication MUST use Entra External ID or Azure AD B2C for user sign-in
- Authorization roles MUST be resolved server-side from SQL database
- Role claims MUST NOT be stored in tokens; they MUST be fetched on each request
- Token validation MUST occur on every API request

**Rationale**: Server-side role resolution ensures real-time permission enforcement and prevents
stale authorization data from cached tokens.

### IV. Content Safety (NON-NEGOTIABLE)

- Every user request MUST pass Azure AI Content Safety checks before processing
- Every AI-generated response MUST pass Azure AI Content Safety checks before returning to user
- Requests failing safety checks MUST be rejected with appropriate error responses
- Safety check failures MUST be logged with request correlation IDs

**Rationale**: Bidirectional content safety is mandatory to prevent harmful input from reaching AI
services and to filter potentially harmful AI outputs before user exposure.

### V. Secrets & Managed Identity (NON-NEGOTIABLE)

- Application code MUST NOT contain secrets, connection strings, or API keys
- All Azure service authentication MUST use Managed Identity
- Local development MUST use Azure Identity SDK with DefaultAzureCredential
- Configuration MUST be sourced from Azure App Configuration or environment variables

**Rationale**: Managed Identity eliminates credential rotation burden and removes the risk of
secret exposure in source control or logs.

### VI. Infrastructure as Code

- All Azure infrastructure MUST be defined using Bicep templates
- Infrastructure changes MUST be deployed through CI/CD pipelines
- Manual Azure portal changes are NOT permitted for production resources
- Bicep modules MUST be parameterized for environment-specific configuration

**Rationale**: Infrastructure as Code ensures reproducible deployments, enables disaster recovery,
and provides auditable change history.

### VII. CI/CD Pipeline

- All deployments MUST flow through GitHub Actions workflows
- Pipeline MUST include: build, test, security scan, and deploy stages
- Pull requests MUST pass all checks before merge
- Production deployments MUST require approval gates

**Rationale**: Automated pipelines enforce quality gates and ensure consistent, auditable
deployments across all environments.

### VIII. Testing Requirements

- Backend MUST use xUnit for unit and integration tests
- Frontend MUST use Angular's testing framework (Jasmine/Karma or Jest)
- Code coverage gates MUST be enforced in CI pipeline
- Integration tests MUST validate API contracts and Azure service interactions

**Rationale**: Comprehensive testing at both layers ensures application reliability and enables
confident refactoring.

### IX. Semantic Caching

- Repeated or semantically similar queries MUST leverage Azure Managed Redis for caching
- Cache invalidation strategies MUST be documented and implemented
- Cache hit/miss metrics MUST be collected for observability
- Semantic similarity thresholds MUST be configurable

**Rationale**: Semantic caching reduces Azure OpenAI costs, improves response latency, and
provides consistent answers for similar queries.

### X. API Security

- All API endpoints MUST require authentication (except health checks)
- Input validation MUST occur on all request payloads
- Rate limiting MUST be implemented to prevent abuse
- CORS policies MUST be explicitly configured
- HTTPS MUST be enforced; HTTP requests MUST redirect to HTTPS

**Rationale**: Defense-in-depth security controls protect against common attack vectors and ensure
API availability under load.

## Technology Stack Requirements

| Layer | Technology | Version/Constraint |
|-------|------------|-------------------|
| Backend Runtime | .NET | 10.x |
| Backend Framework | ASP.NET Core Web API | 10.x |
| Frontend Framework | Angular | Latest LTS |
| Search | Azure AI Search | Latest |
| AI/LLM | Azure OpenAI | Latest |
| Content Safety | Azure AI Content Safety | Latest |
| Caching | Azure Managed Redis | Latest |
| Identity | Entra External ID / B2C | Latest |
| Database | Azure SQL / SQL Server | For role storage |
| IaC | Bicep | Latest |
| CI/CD | GitHub Actions | Latest |
| Backend Testing | xUnit | Latest |
| Frontend Testing | Angular Test Framework | Latest |

## Development Workflow

### Code Review Requirements
- All changes MUST be submitted via pull request
- PRs MUST include relevant test coverage
- PRs MUST pass CI pipeline checks before review
- At least one approval MUST be obtained before merge

### Security Review
- Dependencies MUST be scanned for vulnerabilities in CI
- Secrets detection MUST run on all commits
- Security findings MUST be addressed before deployment

### Deployment Process
- Feature branches deploy to development environment automatically
- Main branch deploys to staging environment automatically
- Production deployments require manual approval
- Rollback procedures MUST be documented and tested

## Governance

This constitution establishes the non-negotiable technical principles for the SSD-GenAI project.
All development work, code reviews, and architectural decisions MUST comply with these principles.

### Amendment Process
1. Proposed amendments MUST be documented with rationale
2. Amendments MUST be reviewed by technical leadership
3. Breaking changes require migration plan before approval
4. Version MUST be incremented according to semantic versioning:
   - MAJOR: Principle removal or incompatible redefinition
   - MINOR: New principle or significant expansion
   - PATCH: Clarification or non-semantic refinement

### Compliance Verification
- Code reviews MUST verify compliance with all principles
- CI pipeline MUST enforce testable principles automatically
- Exceptions MUST be documented and approved by governance

**Version**: 1.0.0 | **Ratified**: 2026-12-30 | **Last Amended**: 2026-12-30
