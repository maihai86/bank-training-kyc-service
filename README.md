# KYC Service

KYC/AML (Know Your Customer / Anti-Money Laundering) service for UC-01 (Onboarding & Identity) in the Digital Banking Ecosystem. Handles document verification, liveness detection, sanctions screening, risk scoring, and AML alert management.

## Tech Stack

- **.NET 9** with Clean Architecture
- **CQRS + MediatR 12.x**: Commands (write via EF Core) and Queries (read via Dapper)
- **PostgreSQL 16**: Primary persistence
- **Azure Document Intelligence**: OCR extraction from ID documents
- **Azure AI Face (Liveness)**: Liveness detection and face match scoring
- **Azure Blob Storage**: Encrypted document storage (AES-256, 10-year retention)
- **MassTransit + Kafka**: Event consumption from IAM + publishing KYC outcomes
- **OpenTelemetry**: Distributed tracing and metrics
- **xUnit + FluentAssertions + NSubstitute**: Testing

## Prerequisites

- .NET 9 SDK
- PostgreSQL 16 (for integration tests: Docker Desktop required)
- Azure subscription (Document Intelligence, Face, Blob Storage) — or use stubs for local dev
- Kafka broker (provided via docker-compose in `../docker`)
- Master repository (for documentation and context when using Claude Code): https://github.com/maihai86/Banking-Training

Clone the master repository:
```bash
git clone https://github.com/maihai86/Banking-Training.git
cd base-training
```

Then clone this repository into the same directory.
```bash
git clone https://github.com/maihai86/bank-training-kyc-service.git backend-kyc-service
```


For local development, start PostgreSQL via Docker:

```bash
docker run -d --name postgres-kyc -e POSTGRES_PASSWORD=password -p 5433:5432 postgres:16-alpine
```

Or start all services together from the project root:

```bash
cd ../docker
docker-compose up -d
```

## Quick Start

### Build

```bash
dotnet build KycService.slnx
```

### Run Tests

```bash
# All tests
dotnet test KycService.slnx

# Unit tests only
dotnet test tests/KycService.UnitTests/KycService.UnitTests.csproj

# Architecture tests
dotnet test tests/KycService.ArchitectureTests/KycService.ArchitectureTests.csproj

# Integration tests (requires Docker)
dotnet test tests/KycService.IntegrationTests/KycService.IntegrationTests.csproj

# Single test by name
dotnet test --filter "FullyQualifiedName~KycCaseTests.Approve_ShouldRaiseEvent"
```

### Run the API

```bash
dotnet run --project src/KycService.Api/KycService.Api.csproj
```

API listens on `https://localhost:5002` by default. Health checks:
- Liveness: `GET /health/live`
- Readiness: `GET /health/ready`

Swagger UI: `https://localhost:5002/swagger`

## Debug

### Visual Studio / VS Code

1. Set breakpoints in code
2. Press `F5` or **Run → Start Debugging**
3. API runs on `https://localhost:5002`

### Command Line

```bash
# Run with debug configuration
dotnet run --project src/KycService.Api/KycService.Api.csproj --configuration Debug
```

### Logs & Tracing

- Request correlation IDs: Enabled via `CorrelationIdMiddleware`
- Audit logging: All KYC write commands logged via `AuditLoggingBehavior`
- Compliance check: Scope enforcement logged via `ComplianceCheckBehavior`
- OpenTelemetry traces exported to OTEL Collector (configured in `../docker/otel/`)

### Environment Variables for Local Debug

```bash
# appsettings.Development.json overrides — or set as env vars:
ConnectionStrings__Default="Host=localhost;Port=5433;Database=kyc_db;Username=postgres;Password=password"
Azure__DocumentIntelligence__Endpoint="https://<your-resource>.cognitiveservices.azure.com/"
Azure__Face__Endpoint="https://<your-resource>.cognitiveservices.azure.com/"
Azure__BlobStorage__ConnectionString="DefaultEndpointsProtocol=https;AccountName=..."
Kafka__Bootstraps="localhost:9092"
```

## Database Migrations

Create a new migration:

```bash
dotnet ef migrations add <MigrationName> \
  --project src/KycService.Infrastructure \
  --startup-project src/KycService.Api
```

Apply migrations:

```bash
dotnet ef database update \
  --project src/KycService.Infrastructure \
  --startup-project src/KycService.Api
```

### Run migrations at deploy time

The deploy job runs the service image itself with `--migrate`: it applies pending migrations, then exits without opening a port or connecting to Kafka.

```bash
dotnet KycService.Api.dll --migrate
```

## Publish

### Build Release Package

```bash
dotnet publish -c Release -o ./publish src/KycService.Api/KycService.Api.csproj
```

### Build Docker Image

```bash
dotnet publish src/KycService.Api/KycService.Api.csproj -c Release -o publish
docker build -t kyc-service:latest -f Dockerfile publish
docker run -p 5002:8080 kyc-service:latest
```

### Configuration

Set environment variables (see `appsettings.Production.json`):

| Variable | Description |
|----------|-------------|
| `ConnectionStrings:Default` | PostgreSQL connection string |
| `Azure:DocumentIntelligence:Endpoint` | Azure Document Intelligence endpoint |
| `Azure:DocumentIntelligence:ApiKey` | Azure Document Intelligence API key |
| `Azure:Face:Endpoint` | Azure AI Face endpoint |
| `Azure:Face:ApiKey` | Azure AI Face API key |
| `Azure:BlobStorage:ConnectionString` | Azure Blob Storage connection string |
| `Azure:BlobStorage:ContainerName` | Blob container for documents (default: `kyc-documents`) |
| `Kafka:Bootstraps` | Kafka broker addresses |
| `Keycloak:Authority` | Keycloak realm URL (for JWT validation) |

## API Endpoints

All endpoints under `/api/v1/kyc`:

| Method | Path | Description |
|--------|------|-------------|
| POST | `/cases` | Initiate KYC case |
| GET | `/cases/{id}` | Get KYC case details |
| GET | `/cases/{id}/status` | Get KYC case status |
| POST | `/cases/{id}/documents` | Submit identity document (multipart/form-data) |
| POST | `/cases/{id}/liveness/start` | Initiate liveness session |
| POST | `/cases/{id}/liveness/complete` | Complete liveness with result token |
| POST | `/cases/{id}/sanctions` | Screen customer against sanctions lists |
| GET | `/cases/{id}/sanctions` | Get sanctions screening result |
| POST | `/cases/{id}/risk-score` | Compute risk score |
| GET | `/cases/{id}/risk-profile` | Get risk profile |
| GET | `/alerts` | List AML alerts |
| POST | `/alerts/{id}/resolve` | Resolve AML alert |

## Architecture

**Layers** (dependency rules enforced by architecture tests):

```
Api → Application → Domain ← Infrastructure
```

- **Domain**: Business logic only — `KycCase` and `AmlAlert` aggregates, value objects, domain rules, domain events; no external dependencies
- **Application**: CQRS handlers, validators, pipeline behaviors (`ValidationBehavior → AuditLoggingBehavior → ComplianceCheckBehavior`); all external service interfaces defined here
- **Infrastructure**: EF Core (writes), Dapper (reads), Azure AI services, Kafka (MassTransit), Azure Blob Storage
- **Api**: Thin HTTP adapter — Minimal API endpoints, middleware, health checks only

**KYC Status Flow**:

```
Initiated → DocumentSubmitted → LivenessPassed → SanctionsClear → Approved
                                                               ↘ EddRequired → Approved/Rejected
                          ↘ Rejected (at any stage)
```

**Patterns**:
- Value Objects with `static Result<T> Create(...)` factory (sealed records)
- Aggregates extend `AggregateRoot<TId>` — domain events via `RaiseDomainEvent()`
- `Result` / `Result<T>` return type — no exceptions for business failures
- Outbox pattern: handlers publish domain events then clear them before `SaveChangesAsync`
- Optimistic concurrency: `Version` property as EF Core concurrency token
- Parallel sanctions screening: `Task.WhenAll` across OFAC, UN, EU, WORLDCHECK

## Project Status

- ✅ Architecture design and CLAUDE.md
- ✅ README and TASKS documentation
- ✅ Solution scaffold (KycService.slnx, 7 projects, Directory.Build.props)
- ✅ Domain layer (KycCase + AmlAlert aggregates, value objects, domain rules, domain events)
- ✅ Application layer (CQRS handlers, pipeline behaviors, all interfaces)
- ✅ Infrastructure layer (EF Core, Dapper, Azure AI stubs, Kafka MassTransit, Blob Storage)
- ✅ API layer (Minimal API endpoints, middleware, health checks, JWT auth)
- ✅ Unit tests (23/23 passing) and Architecture tests (6/6 passing)
- ⏳ Integration tests (requires Docker — run `docker-compose up` first)
- ⏳ EF Core migrations (run after docker-compose is running)

See `CLAUDE.md` for detailed architecture and folder structure.
See `TASKS.md` for implementation task checklist.
