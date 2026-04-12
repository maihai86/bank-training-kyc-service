# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Repository Purpose

Source code for the **KYC/AML Service** — the KYC/Identity Verification component of UC-01 (Onboarding & Identity). Detailed design: `../docs/design/uc01/uc01-backend-kyc-service.md`. Documents are primarily in Vietnamese with technical terms in English.

## Project Status

No source code exists yet — the repository contains only architecture and design documentation. Implementation has not started.

## Build & Test Commands

```bash
# Build
dotnet build KycService.sln

# Run all tests
dotnet test KycService.sln

# Run a specific test project
dotnet test tests/KycService.UnitTests/KycService.UnitTests.csproj
dotnet test tests/KycService.IntegrationTests/KycService.IntegrationTests.csproj
dotnet test tests/KycService.ArchitectureTests/KycService.ArchitectureTests.csproj

# Run a single test by name
dotnet test --filter "FullyQualifiedName~KycCaseTests.Approve_ShouldRaiseEvent"

# Run the API
dotnet run --project src/KycService.Api/KycService.Api.csproj

# EF Core migrations
dotnet ef migrations add <MigrationName> --project src/KycService.Infrastructure --startup-project src/KycService.Api
dotnet ef database update --project src/KycService.Infrastructure --startup-project src/KycService.Api
```

## Clean Architecture Layers

```
Api → Application → Domain → Infrastructure
```

- **Domain**: No dependencies on other layers — aggregates (`KycCase`, `AmlAlert`), value objects, domain events, domain rules
- **Application**: Depends on Domain only — CQRS handlers (MediatR), validators, pipeline behaviors; all external service interfaces live here (`IKycRepository`, `IDocumentStorageService`, `IDocumentOcrService`, `ILivenessService`, `ISanctionsProvider`, `IRiskScoringService`, `IEventPublisher`)
- **Infrastructure**: Implements Application/Domain interfaces — EF Core (writes), Dapper (reads), Azure AI services, Kafka (MassTransit), Azure Blob Storage
- **Api**: Thin adapter only — dispatches to MediatR, zero business logic

**CQRS split**: Commands use EF Core via `EfKycRepository`; Queries use Dapper via `DapperKycReadRepository`.

## Detailed Folder Structure

```
src/KycService.Api/
├── Program.cs
├── Endpoints/          # KycCaseEndpoints, DocumentEndpoints, LivenessEndpoints, SanctionsEndpoints, AlertEndpoints
├── Middleware/         # ExceptionHandlingMiddleware, CorrelationIdMiddleware
└── Extensions/         # ServiceCollectionExtensions

src/KycService.Application/
├── Features/
│   ├── KycCase/Commands/            # InitiateKycCaseCommand + Handler
│   │           /Queries/            # GetKycCaseQuery, GetKycCaseStatusQuery + Handlers
│   ├── DocumentVerification/Commands/ # SubmitDocumentCommand + Handler + Validator
│   ├── LivenessCheck/Commands/      # InitiateLivenessCommand, CompleteLivenessCommand + Handlers
│   ├── SanctionsScreening/Commands/ # ScreenCustomerCommand + Handler
│   │                    /Queries/   # GetSanctionsResultQuery
│   ├── RiskScoring/Commands/        # ComputeRiskScoreCommand
│   │              /Queries/         # GetRiskProfileQuery
│   └── AmlAlerts/Queries/           # GetAmlAlertsQuery
│                /Commands/          # ResolveAlertCommand
└── Common/
    ├── Behaviors/   # ValidationBehavior → AuditLoggingBehavior → ComplianceCheckBehavior
    └── Interfaces/  # IKycRepository, IDocumentStorageService, IDocumentOcrService,
                     # ILivenessService, ISanctionsProvider, IRiskScoringService, IEventPublisher

src/KycService.Domain/
├── Aggregates/
│   ├── KycCase/     # KycCase.cs, KycCaseId.cs, KycStatus, KycDocument, LivenessCheck,
│   │                # SanctionsResult + DomainEvents/
│   └── AmlAlert/    # AmlAlert.cs, AmlAlertId.cs, AlertSeverity, AlertStatus
├── Common/          # AggregateRoot.cs
├── ValueObjects/    # DocumentType.cs, RiskLevel.cs, CountryCode.cs, SanctionsList.cs
├── Rules/           # KycAutoApprovalRule, EddTriggerRule, RiskLevelCalculationRule
└── Exceptions/      # KycCaseNotFoundException, DocumentAlreadySubmittedException, LivenessSessionExpiredException

src/KycService.Infrastructure/
├── Persistence/
│   ├── EfCore/      # KycDbContext, Configurations/, Repositories/EfKycRepository (write-side)
│   └── Dapper/      # DapperKycReadRepository (read-side)
├── ExternalServices/ # AzureDocumentIntelligenceService, AzureLivenessService,
│                     # OfacSanctionsProvider, UnSanctionsProvider, CompositeRiskScoringService
├── Storage/          # AzureBlobDocumentStorage
└── Messaging/Kafka/
    ├── Consumers/   # UserRegisteredConsumer (auto-initiates KYC case)
    └── Publishers/  # KycEventPublisher
```

## Domain Aggregates

| Aggregate | Key Behaviour | Domain Events |
|-----------|--------------|---------------|
| `KycCase` | `Initiate()`, `AddDocument()`, `RecordLivenessResult()`, `RecordSanctionsResult()`, `Approve()`, `Reject()` | `KycCaseInitiated`, `DocumentVerified`, `LivenessPassed`, `SanctionsClear`, `KycCaseApproved`, `KycCaseRejected`, `EddRequested` |
| `AmlAlert` | Alert lifecycle management | (alert-specific events) |

**KYC Status Flow**: `Initiated → DocumentSubmitted → LivenessPassed → SanctionsClear → Approved` (or `→ Rejected` / `→ EddRequired`)

## Key Coding Patterns

- **Value Objects** — `sealed record` with private constructor and `static Result<T> Create(...)` factory
- **Aggregates** — extend `AggregateRoot<TId>` which holds `_domainEvents`; call `RaiseDomainEvent()` for all state changes
- **Result type** — domain methods return `Result` or `Result<T>`, never throw for business failures
- **Outbox pattern** — command handlers iterate `aggregate.DomainEvents`, publish each via `IEventPublisher`, then call `ClearDomainEvents()` before `SaveChangesAsync`
- **EF Core** — owns Value Objects via `.OwnsOne()`; `Version` property is the optimistic concurrency token; `DomainEvents` is ignored in mappings
- **Domain Rules** — static classes in `Domain/Rules/` (e.g., `RiskLevelCalculationRule.Calculate(...)`) encapsulate business rule logic separate from aggregate methods
- **Sanctions screening** — screen against OFAC, UN, EU, WORLDCHECK concurrently via `Task.WhenAll`
- **ComplianceCheckBehavior** — MediatR pipeline behavior enforcing `kyc:write` scope on all `IKycCaseCommand` requests

## Infrastructure Dependencies

| Dependency | Purpose | Config key |
|-----------|---------|-----------|
| PostgreSQL 16 | Primary persistence (EF Core writes + Dapper reads) | `ConnectionStrings:Default` |
| Azure Document Intelligence | OCR extraction from ID documents | `Azure:DocumentIntelligence:Endpoint` |
| Azure AI Face (Liveness) | Liveness detection, face match scoring | `Azure:Face:Endpoint` |
| Azure Blob Storage | Encrypted document storage (AES-256 at rest, 10-year retention) | `Azure:BlobStorage:ConnectionString` |
| Kafka (MassTransit) | Event consumption from IAM + publishing KYC outcomes | `Kafka:Bootstraps` |

## Kafka Events

**Consumed**: `UserRegisteredIntegrationEvent` from IAM Service → auto-initiates KYC case via `InitiateKycCaseCommand`

**Published**: `KycApprovedIntegrationEvent` (→ IAM + Core Ledger), `KycRejectedIntegrationEvent` (→ IAM + Notification), `AmlAlertRaisedIntegrationEvent`

## API Endpoints

All endpoints under `/api/v1/kyc`:
- `/cases` — POST initiate, GET by id
- `/cases/{id}/documents` — POST submit document (multipart/form-data)
- `/cases/{id}/liveness/start` — POST initiate liveness session
- `/cases/{id}/liveness/complete` — POST complete with result token
- `/cases/{id}/sanctions` — POST screen customer
- `/alerts` — GET AML alerts, POST resolve alert

## Testing Approach

- **Unit tests** (xUnit + FluentAssertions + NSubstitute): Domain aggregates and Application handlers in isolation
- **Integration tests** (Testcontainers): real PostgreSQL container via `WebApplicationFactory`; Azure AI services stubbed to avoid external dependencies
- **Architecture tests** (NetArchTest.Rules): enforce layer dependency rules and naming conventions (e.g., `CommandHandler` classes must reside in `KycService.Application.Features`)

## NFR Targets

| Operation | Target |
|-----------|--------|
| Document OCR | P95 < 10s |
| Liveness check | P95 < 30s |
| Sanctions screening | P99 < 500ms (parallel multi-list) |
| Risk scoring | < 200ms (rule-based) |
| Auto KYC end-to-end | < 5 minutes (happy path) |
| Manual EDD review SLA | < 24 hours |
