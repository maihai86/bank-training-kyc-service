# KYC Service Implementation Tasks

## Solution Scaffold
- [x] Create solution file (KycService.slnx)
- [x] Create Directory.Build.props with common SDK settings
- [x] Create Directory.Packages.props (central NuGet package management)
- [x] Create src/KycService.Api project
- [x] Create src/KycService.Application project
- [x] Create src/KycService.Domain project
- [x] Create src/KycService.Infrastructure project
- [x] Create tests/KycService.UnitTests project
- [x] Create tests/KycService.IntegrationTests project
- [x] Create tests/KycService.ArchitectureTests project
- [x] Configure project references (Api→Application→Domain, Infrastructure→Application+Domain)
- [x] Create Dockerfile (multi-stage build)
- [x] Configure appsettings.json and appsettings.Development.json
- [x] Configure appsettings.Production.json
- [ ] Create .gitignore

## Domain Layer
- [x] Create AggregateRoot<TId> base class with domain event support
- [x] Create IDomainEvent interface
- [x] Implement Result / Result<T> pattern
- [x] Create KycCaseId value object (strongly-typed ID)
- [x] Create AmlAlertId value object (strongly-typed ID)
- [x] Create DocumentType value object (NationalId, Passport, DrivingLicense)
- [x] Create RiskLevel value object (Low, Medium, High, Pep)
- [x] Create CountryCode value object (ISO 3166-1 alpha-3)
- [x] Create SanctionsList value object (OFAC, UN, EU, WORLDCHECK)
- [x] Create KycDocument entity (Id, DocumentType, FileRef, OCR fields, IsAuthentic)
- [x] Create LivenessCheck entity (SessionId, FaceMatchScore, IsPassed)
- [x] Create SanctionsResult entity (IsMatch, MatchedList, MatchedName, MatchScore)
- [x] Create KycStatus enum (Initiated, DocumentSubmitted, LivenessPassed, SanctionsClear, EddRequired, Approved, Rejected)
- [x] Create KycCase aggregate with all behaviour methods (Initiate, AddDocument, RecordLivenessResult, RecordSanctionsResult, Approve, Reject)
- [x] Create AlertSeverity enum (Low, Medium, High, Critical)
- [x] Create AlertStatus enum (Open, UnderReview, Resolved, FalsePositive)
- [x] Create AmlAlert aggregate with lifecycle management
- [x] Create KycCaseInitiatedDomainEvent
- [x] Create DocumentVerifiedDomainEvent
- [x] Create LivenessPassedDomainEvent
- [x] Create SanctionsClearDomainEvent
- [x] Create KycCaseApprovedDomainEvent
- [x] Create KycCaseRejectedDomainEvent
- [x] Create EddRequestedDomainEvent
- [x] Create KycAutoApprovalRule (auto-approve LOW/MEDIUM risk)
- [x] Create EddTriggerRule (EDD required for HIGH/PEP risk)
- [x] Create RiskLevelCalculationRule (FATF-based scoring)
- [x] Create KycCaseNotFoundException
- [x] Create DocumentAlreadySubmittedException
- [x] Create LivenessSessionExpiredException

## Application Layer
- [x] Create IKycRepository interface (GetByIdAsync, AddAsync, UpdateAsync)
- [x] Create IAmlAlertRepository interface
- [x] Create IDocumentStorageService interface (UploadAsync, GetSasUrlAsync, DeleteAsync)
- [x] Create IDocumentOcrService interface (ExtractDocumentDataAsync)
- [x] Create ILivenessService interface (CreateSessionAsync, GetResultAsync)
- [x] Create ISanctionsProvider interface (ScreenAsync)
- [x] Create IRiskScoringService interface (ComputeScoreAsync)
- [x] Create IEventPublisher interface (PublishAsync)
- [x] Create ICurrentUserService interface (UserId, HasScope)
- [x] Create IUnitOfWork interface (SaveChangesAsync)
- [x] Create ValidationBehavior (FluentValidation pipeline behavior)
- [x] Create AuditLoggingBehavior (structured log of all commands)
- [x] Create ComplianceCheckBehavior (kyc:write scope enforcement for IKycCaseCommand)
- [x] Create InitiateKycCaseCommand + Handler
- [x] Create GetKycCaseQuery + Handler (Dapper read)
- [x] Create GetKycCaseStatusQuery + Handler (Dapper read)
- [x] Create SubmitDocumentCommand + Handler + Validator
- [x] Create InitiateLivenessCommand + Handler
- [x] Create CompleteLivenessCommand + Handler
- [x] Create ScreenCustomerCommand + Handler (parallel Task.WhenAll)
- [x] Create GetSanctionsResultQuery + Handler
- [x] Create ComputeRiskScoreCommand + Handler
- [x] Create GetRiskProfileQuery + Handler
- [x] Create GetAmlAlertsQuery + Handler
- [x] Create ResolveAlertCommand + Handler
- [x] Create response DTOs for all commands and queries
- [x] Create OcrExtractionResult DTO
- [x] Create LivenessSessionResult DTO

## Infrastructure Layer
- [x] Create KycDbContext (EF Core DbContext with PostgreSQL)
- [x] Create KycCaseConfiguration (EF Core entity type configuration)
- [x] Create KycDocumentConfiguration (owned entity / complex type)
- [x] Create LivenessCheckConfiguration (owned entity)
- [x] Create SanctionsResultConfiguration (owned entity)
- [x] Create AmlAlertConfiguration
- [x] Implement EfKycRepository (write-side, IKycRepository)
- [x] Implement EfAmlAlertRepository (write-side)
- [x] Implement DapperKycReadRepository (read-side, Dapper queries)
- [x] Implement AzureDocumentIntelligenceService (IDocumentOcrService)
- [x] Implement AzureLivenessService (ILivenessService)
- [x] Implement OfacSanctionsProvider (ISanctionsProvider)
- [x] Implement UnSanctionsProvider (ISanctionsProvider)
- [x] Implement CompositeRiskScoringService (IRiskScoringService, rule-based)
- [x] Implement AzureBlobDocumentStorage (IDocumentStorageService)
- [x] Implement UserRegisteredConsumer (MassTransit IConsumer<UserRegisteredIntegrationEvent>)
- [x] Implement KycEventPublisher (IEventPublisher, publishes KycApproved/KycRejected/AmlAlertRaised)
- [ ] Create initial EF Core migration (InitialCreate) — requires running PostgreSQL
- [x] Configure Serilog structured logging
- [x] Configure OpenTelemetry (traces + metrics)
- [x] Configure MassTransit with Kafka

## API Layer
- [x] Create Program.cs with full DI registration
- [x] Register MediatR with all handlers and behaviors
- [x] Register FluentValidation validators
- [x] Register EF Core and Dapper repositories
- [x] Register Azure AI service clients
- [x] Register MassTransit Kafka consumers and producers
- [x] Register OpenTelemetry instrumentation
- [x] Configure JWT Bearer authentication (Keycloak)
- [x] Configure authorization policies (kyc:read, kyc:write)
- [x] Implement KycCaseEndpoints (POST /cases, GET /cases/{id}, GET /cases/{id}/status)
- [x] Implement DocumentEndpoints (POST /cases/{id}/documents)
- [x] Implement LivenessEndpoints (POST /cases/{id}/liveness/start, /liveness/complete)
- [x] Implement SanctionsEndpoints (POST /cases/{id}/sanctions, GET /cases/{id}/sanctions)
- [x] Implement AlertEndpoints (GET /alerts, POST /alerts/{id}/resolve)
- [x] Create ExceptionHandlingMiddleware (global error handler → ProblemDetails)
- [x] Create CorrelationIdMiddleware (X-Correlation-Id header propagation)
- [x] Implement health checks (/health/live, /health/ready)
- [x] Configure OpenAPI/Swagger documentation
- [x] Configure rate limiting (document upload, liveness endpoints)
- [x] Configure CORS and security headers
- [x] Configure request size limits (document uploads)

## Testing
- [x] Create unit test project structure and common fixtures
- [ ] Create integration test project structure with WebApplicationFactory
- [x] Create architecture test project structure
- [x] Unit test: KycCase.Initiate() raises KycCaseInitiatedDomainEvent
- [x] Unit test: KycCase.AddDocument() advances status to DocumentSubmitted
- [x] Unit test: KycCase.AddDocument() rejects duplicate document type
- [x] Unit test: KycCase.RecordLivenessResult() passes with score ≥ 0.90
- [x] Unit test: KycCase.RecordLivenessResult() rejects with score < 0.90
- [x] Unit test: KycCase.RecordSanctionsResult() rejects on sanctions match
- [x] Unit test: KycCase.Approve() routes HIGH risk to EddRequired
- [x] Unit test: KycCase.Approve() approves LOW/MEDIUM risk
- [x] Unit test: RiskLevelCalculationRule scores correctly for PEP, high-risk country, adverse media
- [ ] Unit test: SubmitDocumentCommandHandler stores document and calls OCR
- [ ] Unit test: ScreenCustomerCommandHandler calls all 4 sanctions lists in parallel
- [x] Unit test: ComplianceCheckBehavior blocks requests without kyc:write scope
- [ ] Unit test: ValidationBehavior rejects invalid SubmitDocumentCommand
- [ ] Integration test: POST /cases/{id}/documents returns 200 with OCR result (Azure stubbed)
- [ ] Integration test: POST /cases/{id}/liveness/complete updates case status
- [ ] Integration test: POST /cases/{id}/sanctions screens and updates status
- [ ] Integration test: GET /cases/{id} returns correct case state via Dapper
- [ ] Integration test: EfKycRepository persists and retrieves KycCase with all owned entities
- [ ] Integration test: UserRegisteredConsumer auto-initiates KYC case
- [x] Architecture test: Domain has no dependencies on Application or Infrastructure
- [x] Architecture test: Application has no dependency on Infrastructure
- [x] Architecture test: CommandHandler classes reside in KycService.Application.Features
- [x] Architecture test: All repository implementations are in Infrastructure.Persistence
- [ ] Configure test coverage threshold (80%)

## Build & Deployment
- [x] Verify solution builds with `dotnet build KycService.slnx`
- [x] Verify all tests pass with `dotnet test KycService.slnx` (23 unit + 6 arch = 29 passing)
- [ ] Verify Docker image builds with `docker build`
- [ ] Configure CI/CD pipeline (GitHub Actions or Azure DevOps)
- [ ] Document database migration strategy

## Documentation
- [x] Create project CLAUDE.md with full architecture overview
- [x] Create README.md with run/debug/publish guidelines
- [x] Create TASKS.md (this file)
- [ ] Document Kafka event contracts (UserRegisteredIntegrationEvent, KycApprovedIntegrationEvent)
- [ ] Document Azure AI service configuration requirements

## Summary
**Total Tasks:** 113
**Completed:** 84
**Remaining:** 29
**Status:** 🚧 **IN PROGRESS**

### Remaining Work
1. **`.gitignore`** — create standard .NET gitignore
2. **EF Core migration** — run after PostgreSQL is up (`docker compose up -d postgres`)
3. **Integration tests** — 6 tests requiring Testcontainers + PostgreSQL
4. **Unit tests** — 3 remaining handler-level tests (SubmitDocument, ScreenCustomer, ValidationBehavior)
5. **Docker build verification** — run `docker build` once Docker Desktop is running
6. **CI/CD pipeline** — GitHub Actions workflow
7. **Documentation** — Kafka event contracts, Azure AI config guide
8. **Test coverage threshold** — configure in `.runsettings`
