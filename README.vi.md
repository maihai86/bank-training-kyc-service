# Dịch vụ KYC

Dịch vụ KYC/AML (Biết Khách hàng của Bạn / Chống Rửa Tiền) cho UC-01 (Onboarding & Xác minh Danh tính) trong Hệ thống Digital Banking. Xử lý xác minh tài liệu, phát hiện sống (liveness), kiểm tra trừng phạt (sanctions), đánh giá rủi ro và quản lý cảnh báo AML.

## Công nghệ sử dụng

- **.NET 9** với Clean Architecture
- **CQRS + MediatR 12.x**: Commands (ghi via EF Core) và Queries (đọc via Dapper)
- **PostgreSQL 16**: Kho dữ liệu chính
- **Azure Document Intelligence**: Trích xuất OCR từ tài liệu ID
- **Azure AI Face (Liveness)**: Phát hiện sống và xác điểm khớp khuôn mặt
- **Azure Blob Storage**: Lưu trữ tài liệu được mã hóa (AES-256, lưu 10 năm)
- **MassTransit + Kafka**: Tiêu thụ sự kiện từ IAM + xuất bản kết quả KYC
- **OpenTelemetry**: Tracing phân tán và số liệu
- **xUnit + FluentAssertions + NSubstitute**: Kiểm thử

## Điều kiện tiên quyết

- .NET 9 SDK
- PostgreSQL 16 (cho kiểm thử tích hợp: cần Docker Desktop)
- Đăng ký Azure (Document Intelligence, Face, Blob Storage) — hoặc sử dụng stubs để phát triển cục bộ
- Broker Kafka (cung cấp qua docker-compose trong `../docker`)
- Kho lưu trữ chính (để tham khảo tài liệu khi sử dụng Claude Code): https://github.com/maihai86/Banking-Training

Clone kho lưu trữ chính:
```bash
git clone https://github.com/maihai86/Banking-Training.git
cd base-training
```

Sau đó clone kho lưu trữ này vào cùng một thư mục:
```bash
git clone https://github.com/maihai86/bank-training-kyc-service.git backend-kyc-service
```

Để phát triển cục bộ, khởi động PostgreSQL qua Docker:

```bash
docker run -d --name postgres-kyc -e POSTGRES_PASSWORD=password -p 5433:5432 postgres:16-alpine
```

Hoặc khởi động tất cả các dịch vụ cùng nhau từ thư mục dự án:

```bash
cd ../docker
docker-compose up -d
```

## Bắt đầu nhanh chóng

### Build

```bash
dotnet build KycService.slnx
```

### Chạy kiểm thử

```bash
# Tất cả các kiểm thử
dotnet test KycService.slnx

# Chỉ kiểm thử đơn vị
dotnet test tests/KycService.UnitTests/KycService.UnitTests.csproj

# Kiểm thử kiến trúc
dotnet test tests/KycService.ArchitectureTests/KycService.ArchitectureTests.csproj

# Kiểm thử tích hợp (yêu cầu Docker)
dotnet test tests/KycService.IntegrationTests/KycService.IntegrationTests.csproj

# Kiểm thử đơn lẻ theo tên
dotnet test --filter "FullyQualifiedName~KycCaseTests.Approve_ShouldRaiseEvent"
```

### Chạy API

```bash
dotnet run --project src/KycService.Api/KycService.Api.csproj
```

API lắng nghe trên `https://localhost:5002` theo mặc định. Kiểm tra sức khỏe:
- Liveness: `GET /health/live`
- Readiness: `GET /health/ready`

Swagger UI: `https://localhost:5002/swagger`

## Gỡ lỗi

### Visual Studio / VS Code

1. Đặt breakpoints trong mã
2. Nhấn `F5` hoặc **Run → Start Debugging**
3. API chạy trên `https://localhost:5002`

### Dòng lệnh

```bash
# Chạy với cấu hình debug
dotnet run --project src/KycService.Api/KycService.Api.csproj --configuration Debug
```

### Nhật ký và Tracing

- ID tương quan yêu cầu: Được bật qua `CorrelationIdMiddleware`
- Nhật ký kiểm tra: Tất cả các lệnh ghi KYC được ghi nhật ký qua `AuditLoggingBehavior`
- Kiểm tra tuân thủ: Thực thi phạm vi được ghi nhật ký qua `ComplianceCheckBehavior`
- Traces OpenTelemetry được xuất sang OTEL Collector (được cấu hình trong `../docker/otel/`)

### Biến môi trường cho Debug cục bộ

```bash
# Ghi đè appsettings.Development.json — hoặc đặt làm biến môi trường:
ConnectionStrings__Default="Host=localhost;Port=5433;Database=kyc_db;Username=postgres;Password=password"
Azure__DocumentIntelligence__Endpoint="https://<your-resource>.cognitiveservices.azure.com/"
Azure__Face__Endpoint="https://<your-resource>.cognitiveservices.azure.com/"
Azure__BlobStorage__ConnectionString="DefaultEndpointsProtocol=https;AccountName=..."
Kafka__Bootstraps="localhost:9092"
```

## Các phép di chuyển cơ sở dữ liệu

Tạo một migration mới:

```bash
dotnet ef migrations add <MigrationName> \
  --project src/KycService.Infrastructure \
  --startup-project src/KycService.Api
```

Áp dụng các migrations:

```bash
dotnet ef database update \
  --project src/KycService.Infrastructure \
  --startup-project src/KycService.Api
```

## Xuất bản

### Xây dựng gói Release

```bash
dotnet publish -c Release -o ./publish src/KycService.Api/KycService.Api.csproj
```

### Xây dựng Docker Image

```bash
dotnet publish src/KycService.Api/KycService.Api.csproj -c Release -o publish
docker build -t kyc-service:latest -f Dockerfile publish
docker run -p 5002:8080 kyc-service:latest
```

### Cấu hình

Đặt các biến môi trường (xem `appsettings.Production.json`):

| Biến | Mô tả |
|------|-------|
| `ConnectionStrings:Default` | Chuỗi kết nối PostgreSQL |
| `Azure:DocumentIntelligence:Endpoint` | Điểm cuối Azure Document Intelligence |
| `Azure:DocumentIntelligence:ApiKey` | Khóa API Azure Document Intelligence |
| `Azure:Face:Endpoint` | Điểm cuối Azure AI Face |
| `Azure:Face:ApiKey` | Khóa API Azure AI Face |
| `Azure:BlobStorage:ConnectionString` | Chuỗi kết nối Azure Blob Storage |
| `Azure:BlobStorage:ContainerName` | Container Blob cho tài liệu (mặc định: `kyc-documents`) |
| `Kafka:Bootstraps` | Địa chỉ broker Kafka |
| `Keycloak:Authority` | URL realm Keycloak (để xác thực JWT) |

## Các điểm cuối API

Tất cả các điểm cuối dưới `/api/v1/kyc`:

| Phương thức | Đường dẫn | Mô tả |
|-----------|----------|--------|
| POST | `/cases` | Bắt đầu trường hợp KYC |
| GET | `/cases/{id}` | Nhận chi tiết trường hợp KYC |
| GET | `/cases/{id}/status` | Nhận trạng thái trường hợp KYC |
| POST | `/cases/{id}/documents` | Gửi tài liệu nhận dạng (multipart/form-data) |
| POST | `/cases/{id}/liveness/start` | Bắt đầu phiên liveness |
| POST | `/cases/{id}/liveness/complete` | Hoàn thành liveness với token kết quả |
| POST | `/cases/{id}/sanctions` | Kiểm tra khách hàng chống lại danh sách trừng phạt |
| GET | `/cases/{id}/sanctions` | Nhận kết quả kiểm tra trừng phạt |
| POST | `/cases/{id}/risk-score` | Tính toán điểm rủi ro |
| GET | `/cases/{id}/risk-profile` | Nhận hồ sơ rủi ro |
| GET | `/alerts` | Liệt kê cảnh báo AML |
| POST | `/alerts/{id}/resolve` | Giải quyết cảnh báo AML |

## Kiến trúc

**Các lớp** (quy tắc phụ thuộc được thực thi bởi các kiểm thử kiến trúc):

```
Api → Application → Domain ← Infrastructure
```

- **Domain**: Chỉ logic kinh doanh — `KycCase` và `AmlAlert` aggregates, value objects, quy tắc miền, domain events; không có phụ thuộc bên ngoài
- **Application**: Xử lý CQRS, trình xác thực, hành vi pipeline (`ValidationBehavior → AuditLoggingBehavior → ComplianceCheckBehavior`); tất cả các giao diện dịch vụ bên ngoài được định nghĩa ở đây
- **Infrastructure**: EF Core (ghi), Dapper (đọc), dịch vụ Azure AI, Kafka (MassTransit), Azure Blob Storage
- **Api**: Bộ điều hợp HTTP mỏng — Các điểm cuối Minimal API, middleware, kiểm tra sức khỏe chỉ

**Luồng Trạng thái KYC**:

```
Initiated → DocumentSubmitted → LivenessPassed → SanctionsClear → Approved
                                                               ↘ EddRequired → Approved/Rejected
                          ↘ Rejected (tại bất kỳ giai đoạn nào)
```

**Các mẫu**:
- Value Objects với `static Result<T> Create(...)` factory (sealed records)
- Aggregates mở rộng `AggregateRoot<TId>` — domain events qua `RaiseDomainEvent()`
- `Result` / `Result<T>` kiểu trả về — không có ngoại lệ cho lỗi kinh doanh
- Mẫu Outbox: xử lý hành động xuất bản domain events sau đó xóa chúng trước `SaveChangesAsync`
- Concurrency lạc quan: thuộc tính `Version` như token concurrency EF Core
- Kiểm tra trừng phạt song song: `Task.WhenAll` trên OFAC, UN, EU, WORLDCHECK

## Trạng thái dự án

- ✅ Thiết kế kiến trúc và CLAUDE.md
- ✅ Tài liệu README và TASKS
- ✅ Scaffolding giải pháp (KycService.slnx, 7 dự án, Directory.Build.props)
- ✅ Lớp Domain (KycCase + AmlAlert aggregates, value objects, quy tắc miền, domain events)
- ✅ Lớp Application (xử lý CQRS, hành vi pipeline, tất cả các giao diện)
- ✅ Lớp Infrastructure (EF Core, Dapper, stubs Azure AI, Kafka MassTransit, Blob Storage)
- ✅ Lớp API (Các điểm cuối Minimal API, middleware, kiểm tra sức khỏe, xác thực JWT)
- ✅ Kiểm thử đơn vị (23/23 passing) và Kiểm thử kiến trúc (6/6 passing)
- ⏳ Kiểm thử tích hợp (yêu cầu Docker — chạy `docker-compose up` trước)
- ⏳ Migrations EF Core (chạy sau khi docker-compose đang chạy)

Xem `CLAUDE.md` để biết thêm chi tiết về kiến trúc và cấu trúc thư mục.
Xem `TASKS.md` để xem danh sách kiểm tra các tác vụ triển khai.
