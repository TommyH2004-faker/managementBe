# MH Work — Backend API (Enterprise Task Management)

**MH Work** là hệ thống quản lý tổ chức, dự án và công việc nội bộ dành cho doanh nghiệp vừa và nhỏ. Kho mã nguồn này chứa phần **Backend Web API (.NET 10)** phụ trách nghiệp vụ, phân quyền, cơ sở dữ liệu PostgreSQL, kết nối thời gian thực SignalR, hàng đợi xử lý nền (Outbox) và tích hợp Trợ lý AI.

---

## 1. Chức năng chính

Các chức năng dưới đây đã hoạt động đầy đủ từ giao diện Frontend đến API Backend:

- Xác thực JWT kết hợp Refresh Token (`HttpOnly Cookie`), xác thực email (link hiệu lực 5 phút, gửi lại link), quên/đặt lại mật khẩu, đổi mật khẩu và quản lý/thu hồi phiên đăng nhập theo thiết bị.
- Quản lý phòng ban, thành viên phòng ban, chức vụ và hồ sơ nhân viên (hỗ trợ duyệt tài khoản chờ và nhập hàng loạt từ CSV).
- Phân quyền theo vai trò (RBAC) và ngữ cảnh phòng ban/dự án; quản lý vai trò, danh mục quyền và cập nhật vai trò/trạng thái người dùng.
- Quản lý dự án theo vòng đời trạng thái, thành viên dự án, chuyển giao Quản lý dự án (PM) và bảng Kanban 4 cột kéo thả thời gian thực có giới hạn WIP và quy trình duyệt `Review → Done`.
- Quản lý chi tiết công việc: checklist tự tính tiến độ (trần 95% khi công việc chưa `Done`, dự án trần 99% khi còn công việc chưa `Done`), nhãn màu, bình luận có `@mention`, tệp đính kèm, worklog và người theo dõi.
- Lịch công việc đa chế độ (Tháng, Tuần, Danh sách, Phân bổ tải nhân sự), lọc việc quá hạn theo múi giờ Việt Nam (UTC+7), kéo thả dời hạn và gửi nhắc hạn.
- Nhắn tin nội bộ thời gian thực (1-1 và nhóm qua SignalR, đính kèm tệp, thả cảm xúc) và trung tâm thông báo (realtime, email ngoại tuyến qua Outbox, Web Push tùy chọn).
- Dashboard tổng quan theo phạm vi vai trò và Báo cáo biểu đồ + bảng tiến độ dự án, hiệu suất nhân viên, phòng ban (hỗ trợ lọc và xuất `.xlsx`/`.csv`/in PDF A4 ngang).
- Nhật ký hoạt động (Activity Log), Nhật ký kiểm toán (Audit Log) và Thùng rác khôi phục hoặc xóa vĩnh viễn dự án/công việc.
- Trợ lý AI tích hợp Gemini + pgvector: hỏi đáp theo phạm vi dữ liệu của người dùng, tạo việc nhanh, phân rã checklist, tóm tắt bình luận, dự báo rủi ro dự án và tổng hợp lịch công việc.

---

## 2. Công nghệ và phiên bản

Lấy trực tiếp từ `global.json`, các file `.csproj` và `docker-compose.yml`:

| Nhóm | Công nghệ & Phiên bản |
|---|---|
| Nền tảng & Web | .NET SDK `10.0.100` (`net10.0`), ASP.NET Core Web API, SignalR |
| Cơ sở dữ liệu & ORM | PostgreSQL 16 (`pgvector/pgvector:pg16`), EF Core `10.0.15`, `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.4`, `Pgvector.EntityFrameworkCore` `0.3.0` |
| Kiến trúc & Validate | `MediatR` `14.2.0`, `FluentValidation` `12.1.1` |
| Xác thực & Bảo mật | `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.15`, `System.IdentityModel.Tokens.Jwt` `8.22.0`, `BCrypt.Net-Next` `4.2.0` |
| Ghi log & Tài liệu API | `Serilog.AspNetCore` `10.0.0`, `Serilog.Sinks.Console` `6.1.2`, `Serilog.Sinks.File` `8.0.0`, `Swashbuckle.AspNetCore` `6.6.2` |
| Tích hợp ngoài | `MailKit` `4.17.0` (SMTP), `CloudinaryDotNet` `1.29.3`, `WebPush` `1.0.12`, `ClosedXML` `0.105.1` (Xuất `.xlsx`), Google Gemini HTTP API |
| Kiểm thử | `xUnit` `2.5.3`, `Moq` `4.20.72`, `Microsoft.AspNetCore.Mvc.Testing` `10.0.2`, `Microsoft.EntityFrameworkCore.InMemory` `10.0.15` |

---

## 3. Kiến trúc và cấu trúc thư mục

```mermaid
flowchart TD
    FE["Frontend Web (React + Vite)"]
    API["EnterpriseTaskManagement.API (Middleware, Controllers, SignalR ChatHub, Pipeline Behaviors)"]
    APP["EnterpriseTaskManagement.Application (Commands, Queries, Handlers, Validators, DTOs)"]
    DOM["EnterpriseTaskManagement.Domain (Entities, Value Objects, Domain Events, Result/Errors)"]
    INF["EnterpriseTaskManagement.Infrastructure (EF Core DbContext, Repositories, JWT, Outbox, Workers, AI)"]
    DB[("PostgreSQL + pgvector")]
    EXT["Dich vu ngoai (SMTP, Cloudinary, Gemini AI, Web Push)"]

    FE -- "HTTPS REST & SignalR (/hubs/chat)" --> API
    API --> APP
    APP --> DOM
    INF --> APP
    INF --> DOM
    API --> INF
    INF --> DB
    INF --> EXT
```

```text
EnterpriseTaskManagement/
├── EnterpriseTaskManagement.API/            # Program.cs, Controllers, SignalR Hubs, Filters, Authorization/Realtime Behaviors
├── EnterpriseTaskManagement.Application/    # Features/Handle (CQRS), Behaviors, Validators, DTOs, Repository Interfaces
├── EnterpriseTaskManagement.Domain/         # Entities, ValueObjects, Enums, Domain Events, Result/Errors
├── EnterpriseTaskManagement.Infrastructure/ # ApplicationDbContext, Migrations, Repositories, Auth, BackgroundServices, AI
├── EnterpriseTaskManagement.Tests/          # Bộ kiểm thử tự động xUnit
├── docs/                                    # Tài liệu kiến trúc, đối chiếu thay đổi và kế hoạch kiểm thử
├── deploy/                                  # File cấu hình triển khai (Nginx)
├── scripts/                                 # Script vận hành, sao lưu DB
├── Dockerfile                               # Build multi-stage .NET 10
├── docker-compose.yml                       # Chạy local/demo bằng Docker (PostgreSQL + Backend)
└── docker-compose.production.yml            # Cấu hình triển khai production với image GHCR
```

---

## 4. Chạy dự án trên máy local

### Yêu cầu cài đặt
- **.NET 10 SDK** (từ `10.0.100` trở lên; kiểm tra bằng `dotnet --version`).
- **PostgreSQL 16** (khuyến nghị cài thêm extension `pgvector` nếu dùng tính năng tìm kiếm ngữ nghĩa AI; nếu thiếu `pgvector`, hệ thống vẫn chạy migration bình thường).
- **Docker & Docker Compose** (tùy chọn, nếu muốn chạy nhanh bằng container).

### Biến cấu hình

Ứng dụng kiểm tra bắt buộc `ConnectionStrings:DefaultConnection` và `JwtOptions:SecretKey` (tối thiểu 32 ký tự) ngay khi khởi động (`Program.cs`). Khi chạy local, tạo file `EnterpriseTaskManagement.API/appsettings.Development.json` (file này đã nằm trong `.gitignore`) hoặc đặt biến môi trường tương ứng (dùng `__` thay cho `:`). **Tất cả giá trị dưới đây chỉ là ví dụ giả:**

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=etm_dev;Username=postgres;Password=YOUR_LOCAL_DB_PASSWORD"
  },
  "JwtOptions": {
    "Issuer": "EnterpriseTaskManagement",
    "Audience": "EnterpriseTaskManagementClient",
    "SecretKey": "REPLACE_WITH_A_RANDOM_SECRET_AT_LEAST_32_CHARS",
    "ExpirationInMinutes": 60,
    "RefreshTokenExpirationInDays": 7
  },
  "AppUrls": {
    "BackendBaseUrl": "http://localhost:5000",
    "FrontendBaseUrl": "http://localhost:5173"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173" ]
  },
  "Security": {
    "AllowSelfRegistration": false
  },
  "Seed": {
    "AdminUsername": "YOUR_INITIAL_ADMIN_USERNAME",
    "AdminEmail": "admin@example.com",
    "AdminPassword": "YOUR_STRONG_INITIAL_PASSWORD"
  },
  "EmailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "EnableSsl": true,
    "Username": "your-sender@example.com",
    "Password": "YOUR_SMTP_APP_PASSWORD",
    "FromEmail": "your-sender@example.com",
    "FromName": "MH Work"
  },
  "Cloudinary": {
    "CloudName": "YOUR_CLOUD_NAME",
    "ApiKey": "YOUR_CLOUDINARY_KEY",
    "ApiSecret": "YOUR_CLOUDINARY_SECRET"
  },
  "AI": {
    "Gemini": {
      "ApiKey": "YOUR_GEMINI_API_KEY"
    }
  },
  "WebPush": {
    "Enabled": false,
    "PublicKey": "YOUR_VAPID_PUBLIC_KEY",
    "PrivateKey": "YOUR_VAPID_PRIVATE_KEY",
    "Subject": "mailto:admin@example.com"
  }
}
```

> Các nhóm `EmailSettings`, `Cloudinary`, `AI:Gemini`, `WebPush` là tùy chọn: có thể để trống nếu chưa cần dùng tính năng gửi email, lưu tệp Cloudinary, Trợ lý AI hoặc Web Push.

### Cơ sở dữ liệu & Migration
- Khi chạy API, ứng dụng **tự động áp dụng EF Core Migrations** (`db.Database.Migrate()`) và đồng bộ dữ liệu vai trò/quyền cơ bản lúc khởi động.
- Nếu muốn cập nhật thủ công bằng EF Core CLI:

```bash
dotnet ef database update --project EnterpriseTaskManagement.Infrastructure --startup-project EnterpriseTaskManagement.API
```

### Lệnh chạy Backend & Frontend

**Cách 1 — Chạy trực tiếp bằng .NET CLI:**
```bash
dotnet run --project EnterpriseTaskManagement.API --launch-profile http
```
- API lắng nghe tại `http://localhost:5000` (profile `https` chạy tại `https://localhost:7115;http://localhost:5249`).
- Swagger UI (chỉ bật ở môi trường `Development`): `http://localhost:5000/swagger`.
- Kiểm tra sức khỏe hệ thống & DB: `http://localhost:5000/health`.

**Cách 2 — Chạy bằng Docker Compose (PostgreSQL + Backend):**
Tạo file `.env` cùng thư mục với `docker-compose.yml` chứa các biến môi trường bắt buộc (`POSTGRES_PASSWORD`, `JWT_SECRET_KEY`, `SEED_ADMIN_PASSWORD`, ...) rồi chạy:
```bash
docker compose up -d --build
```

**Chạy Frontend đi kèm** (tại repo `enterpriseFe`, cấu hình `VITE_API_BASE_URL=http://localhost:5000` trong `.env.local`):
```bash
npm install
npm start
```

### Lệnh chạy kiểm thử

1. **Unit & API test (không cần PostgreSQL thật):**
```bash
dotnet test EnterpriseTaskManagement.Tests/EnterpriseTaskManagement.Tests.csproj -c Release --filter "FullyQualifiedName!~LivePostgres&FullyQualifiedName!~PostgreSql"
```
2. **Toàn bộ test kèm Integration test trên PostgreSQL thật** (chỉ chạy trên database test riêng, không dùng DB sản xuất):
```powershell
$env:ETM_TEST_POSTGRES_CONNECTION_STRING = "Host=localhost;Port=5432;Database=etm_test;Username=postgres;Password=YOUR_TEST_DB_PASSWORD"
$env:TEST_POSTGRES_CONNECTION = $env:ETM_TEST_POSTGRES_CONNECTION_STRING
dotnet test -c Release
```

---

## 5. Vai trò người dùng và quyền chính

Hệ thống kết hợp **4 vai trò hệ thống** với **vai trò ngữ cảnh theo phòng ban và dự án**:

| Vai trò | Phạm vi & Quyền chính |
|---|---|
| `SUPER_ADMIN` | Toàn quyền hệ thống (quản trị tổ chức, vai trò/quyền, nhật ký kiểm toán, phiên đăng nhập và toàn bộ dự án). |
| `ORG_ADMIN` | Quản trị tổ chức, phòng ban, nhân sự, dự án, báo cáo và phiên đăng nhập trong doanh nghiệp. |
| `HR` | Quản lý hồ sơ nhân viên, duyệt tài khoản chờ, điều chuyển phòng ban và xem danh mục chức vụ/người dùng. |
| `EMPLOYEE` | Xem dự án/công việc trong phạm vi tham gia, tạo/cập nhật/bình luận công việc được giao, dùng Lịch, Chat và Thông báo. |
| **Trưởng phòng / Phó phòng** *(ngữ cảnh phòng ban)* | Quản lý thành viên phòng ban mình phụ trách, tạo dự án trong phòng; riêng Trưởng phòng có quyền đổi vai trò trong phòng, chỉ định/chuyển giao Quản lý dự án và xóa dự án chưa hoàn thành. |
| **Quản lý dự án (PM) / Thành viên / Chỉ xem (Viewer)** *(ngữ cảnh dự án)* | PM điều hành dự án, quản lý thành viên và duyệt `Review → Done`; Thành viên thực thi công việc được giao; Viewer chỉ xem toàn bộ dự án. |

---

## 6. Hạn chế đã biết

- **Phụ thuộc giữa công việc (Task Dependency):** đã có mô hình ở tầng Domain/Repository nhưng chưa có API HTTP và giao diện người dùng.
- **Quản lý tài khoản (`/users`):** API hiện hỗ trợ xem danh sách và cập nhật vai trò/trạng thái; chưa có endpoint tạo mới hoặc xóa tài khoản trực tiếp tại trang này (việc tạo nhân sự thực hiện ở phân hệ Nhân viên).
- **Cập nhật quyền của vai trò:** việc thay đổi tập quyền của vai trò thực hiện ở phân hệ Quản lý Vai trò (`/roles`), chưa lưu thay đổi quyền khi gửi kèm từ form sửa người dùng.
- **Tính năng phụ thuộc dịch vụ ngoài:** gửi email (SMTP), lưu ảnh/tệp đám mây (Cloudinary), Trợ lý AI (Gemini) và Web Push yêu cầu tự khai báo khóa dịch vụ mới hoạt động.

---

## 7. Liên kết liên quan

- **Kho mã nguồn Frontend:** [TommyH2004-faker/enterpriseFe](https://github.com/TommyH2004-faker/enterpriseFe)
- **Tài liệu trong kho này:**
  - [docs/HIEU_HE_THONG.md](./docs/HIEU_HE_THONG.md) — Bản đồ kiến trúc chi tiết và đường đi từng luồng kèm file/số dòng để tự debug.
  - [docs/THAY_DOI.md](./docs/THAY_DOI.md) — Bảng đối chiếu thay đổi giữa tài liệu và mã nguồn hiện tại.
  - [docs/TONG_QUAN_HE_THONG.md](./docs/TONG_QUAN_HE_THONG.md) — Tổng quan hệ thống.
  - [docs/KE_HOACH_TEST_PRODUCTION.md](./docs/KE_HOACH_TEST_PRODUCTION.md) — Kế hoạch kiểm thử các phân hệ sau triển khai.
  - [docs/HUONG_DAN_BACKUP_VA_MONITOR.md](./docs/HUONG_DAN_BACKUP_VA_MONITOR.md) — Hướng dẫn cấu hình Backup 3-2-1, Khôi phục và Giám sát Grafana Cloud / Telegram.
  - [TAI_LIEU_NGHIEP_VU.md](./TAI_LIEU_NGHIEP_VU.md) — Đặc tả nghiệp vụ chi tiết theo 18 phân hệ.
  - [DEPLOYMENT_GUIDE.md](./DEPLOYMENT_GUIDE.md) — Hướng dẫn triển khai Docker / VPS / Nginx / GitHub Actions.
  - [TECHNOLOGIES.md](./TECHNOLOGIES.md) — Danh mục công nghệ sử dụng.
