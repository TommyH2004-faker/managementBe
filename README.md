<div align="center">

# MH Work — Backend API (Enterprise Task Management)

**Nền tảng quản lý tổ chức, dự án, công việc thời gian thực & vận hành chuẩn doanh nghiệp vừa và nhỏ (SME)**

<p>
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
  <img src="https://img.shields.io/badge/PostgreSQL-16%20%2B%20pgvector-336791?style=for-the-badge&logo=postgresql&logoColor=white" alt="PostgreSQL 16" />
  <img src="https://img.shields.io/badge/SignalR-Realtime-0078D4?style=for-the-badge&logo=microsoft&logoColor=white" alt="SignalR" />
  <img src="https://img.shields.io/badge/OpenTelemetry-Grafana%20Cloud-F46800?style=for-the-badge&logo=grafana&logoColor=white" alt="Grafana Cloud" />
  <img src="https://img.shields.io/badge/Backup-Backblaze%20B2%20%2B%20AES--256-E21E29?style=for-the-badge&logo=backblaze&logoColor=white" alt="Backblaze B2" />
  <img src="https://img.shields.io/badge/Alerts-Telegram%20Bot-26A5E4?style=for-the-badge&logo=telegram&logoColor=white" alt="Telegram Alerts" />
  <img src="https://img.shields.io/badge/AI-Google%20Gemini-4285F4?style=for-the-badge&logo=googlegemini&logoColor=white" alt="Gemini AI" />
</p>

<p>
  <a href="#-tính-năng-cốt-lõi">Tính năng</a> •
  <a href="#-kiến-trúc-hệ-thống">Kiến trúc</a> •
  <a href="#-vận-hành-production-giám-sát--sao-lưu-3-2-1">Giám sát &amp; Backup 3-2-1</a> •
  <a href="#-cài-đặt--chạy-local">Chạy Local</a> •
  <a href="#-vai-trò--phân-quyền">Phân quyền</a> •
  <a href="https://github.com/TommyH2004-faker/enterpriseFe">Frontend Repo</a>
</p>

</div>

---

## ✨ Giới thiệu

**MH Work Backend** là dịch vụ Web API viết bằng **.NET 10** theo kiến trúc **Clean Architecture + CQRS (`MediatR`)**, kết nối **PostgreSQL 16 (`pgvector`)**, **SignalR** và **Outbox Pattern**. Hệ thống phục vụ trọn vẹn vòng đời quản trị tổ chức — từ nhân sự, phân quyền đa tầng, bảng Kanban thời gian thực, báo cáo xuất file, trợ lý AI — đến hạ tầng vận hành thực tế gồm **CI/CD (GitHub Actions + Docker GHCR)**, **giám sát OpenTelemetry → Grafana Cloud**, và **sao lưu 3-2-1 mã hóa AES-256 đẩy lên Backblaze B2 kèm cảnh báo Telegram**.

---

## 🚀 Tính năng cốt lõi

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>🔐 Xác thực &amp; Bảo mật phiên</h3>
      <ul>
        <li>JWT Access Token kết hợp Refresh Token (<code>HttpOnly Cookie</code> + Anti-CSRF).</li>
        <li>Xác thực email (liên kết 5 phút, gửi lại link), quên/đặt lại mật khẩu, đổi mật khẩu.</li>
        <li>Quản lý &amp; thu hồi phiên theo thiết bị (<code>/sessions</code>).</li>
        <li>Xóa mềm người dùng (<code>DELETE /users/{id}</code>), thu hồi phiên tức thì và báo rõ từng trạng thái tài khoản khi đăng nhập (đã xóa / vô hiệu hóa / bị khóa / chưa xác thực).</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>🏢 Tổ chức &amp; Phân quyền đa tầng</h3>
      <ul>
        <li>Quản lý Phòng ban, Chức vụ, Hồ sơ nhân viên, duyệt tài khoản chờ và nhập nhân viên hàng loạt từ CSV.</li>
        <li>RBAC tĩnh (Vai trò &amp; Danh mục quyền) kết hợp <strong>phân quyền ngữ cảnh</strong> theo Phòng ban (Trưởng/Phó phòng) và Dự án (PM / Member / Viewer).</li>
        <li>Nhật ký hoạt động (Activity Log), Nhật ký kiểm toán (Audit Log) và Thùng rác khôi phục/xóa vĩnh viễn.</li>
      </ul>
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>📋 Dự án, Kanban &amp; Lịch công việc</h3>
      <ul>
        <li>Vòng đời dự án, thành viên dự án, chuyển giao PM và bảng Kanban 4 cột kéo thả thời gian thực (SignalR).</li>
        <li>Kiểm soát WIP Limit, quy trình duyệt <code>Review → Done</code>, tự tính tiến độ từ Checklist (trần 95% task / 99% dự án chưa hoàn thành).</li>
        <li>Bình luận có <code>@mention</code>, tệp đính kèm, worklog, người theo dõi và Lịch công việc 4 chế độ (Tháng/Tuần/Danh sách/Tải nhân sự) theo giờ Việt Nam (UTC+7).</li>
      </ul>
    </td>
    <td width="50%" valign="top">
      <h3>📊 Báo cáo, Chat, Thông báo &amp; AI</h3>
      <ul>
        <li>Báo cáo cô lập theo phạm vi quyền (Admin, Trưởng/Phó phòng, PM) với xuất Excel <code>.xlsx</code> (ClosedXML 5 sheet), CSV và in PDF.</li>
        <li>Chat nội bộ 1-1 &amp; nhóm thời gian thực (SignalR), đính kèm tệp, thả cảm xúc.</li>
        <li>Thông báo đa kênh: Realtime, Email ngoại tuyến (Outbox Pattern) và Web Push (VAPID).</li>
        <li>Trợ lý AI (Google Gemini + <code>pgvector</code>): hỏi đáp theo phạm vi quyền, tạo việc nhanh, phân rã checklist, tóm tắt bình luận và dự báo rủi ro dự án.</li>
      </ul>
    </td>
  </tr>
</table>

---

## 🏗️ Kiến trúc hệ thống

```mermaid
flowchart TB
    FE["Frontend Web<br/>(React 19 + Vite · Vercel)"]
    NGX["Nginx Reverse Proxy<br/>(HTTPS / WebSocket)"]

    subgraph VPS["Production VPS (Docker Compose)"]
        API["EnterpriseTaskManagement.API<br/>Controllers · SignalR Hub · Pipeline Behaviors"]
        APP["Application Layer<br/>CQRS MediatR · FluentValidation · Auth Guards"]
        DOM["Domain Layer<br/>Entities · Value Objects · Domain Events · Result"]
        INF["Infrastructure Layer<br/>EF Core · Repositories · Outbox · AI · Storage"]
        DB[("PostgreSQL 16<br/>+ pgvector")]
        CRON["Cron 02:00 AM<br/>backup-production.sh"]
    end

    subgraph EXT["Dịch vụ ngoài & Vận hành"]
        GRAF["Grafana Cloud<br/>(OpenTelemetry OTLP)"]
        B2["Backblaze B2 Cloud<br/>(AES-256 · 30 ngày)"]
        TELE["Telegram Bot<br/>(Cảnh báo Backup)"]
        CLOUD["SMTP · Cloudinary · Gemini AI · Web Push"]
    end

    FE -- "HTTPS REST & SignalR" --> NGX --> API
    API --> APP --> DOM
    INF --> APP
    INF --> DOM
    API --> INF --> DB
    INF -- "OTLP Metrics/Traces/Logs" --> GRAF
    INF --> CLOUD
    CRON -- "pg_dump -Fc + pg_restore --list" --> DB
    CRON -- "rclone AES-256" --> B2
    CRON -- "Thông báo kết quả" --> TELE
```

<details>
<summary><strong>📁 Xem cấu trúc thư mục mã nguồn</strong></summary>

```text
EnterpriseTaskManagement/
├── EnterpriseTaskManagement.API/            # Program.cs, Controllers, SignalR ChatHub, Authorization/Realtime Behaviors, SystemMonitorController
├── EnterpriseTaskManagement.Application/    # CQRS Commands/Queries (Handle/Features), Validators, DTOs, Repository Interfaces
├── EnterpriseTaskManagement.Domain/         # Entities, ValueObjects, Enums, Domain Events, Result/Errors
├── EnterpriseTaskManagement.Infrastructure/ # ApplicationDbContext, Migrations, Repositories, JWT, Outbox Workers, AI, Cloudinary, MailKit
├── EnterpriseTaskManagement.Tests/          # Bộ kiểm thử tự động xUnit (253+ unit/API tests)
├── deploy/                                  # File cấu hình Nginx Reverse Proxy Production
├── scripts/                                 # backup-production.sh (3-2-1 + Backblaze + Telegram) & restore-production.sh
├── .github/workflows/                       # CI/CD: Build & Test → Push Docker GHCR → Deploy VPS
├── Dockerfile                               # Build multi-stage .NET 10
├── docker-compose.yml                       # Chạy local/demo bằng Docker
└── docker-compose.production.yml            # Cấu hình triển khai production với image GHCR
```

</details>

---

## 🛡️ Vận hành Production: Giám sát & Sao lưu 3-2-1

Hệ thống được tích hợp sẵn bộ công cụ vận hành (Observability & Disaster Recovery) gọn nhẹ, không tốn thêm RAM trên VPS:

| Hạng mục | Công nghệ / Cơ chế | Chức năng cụ thể |
|---|---|---|
| **Giám sát chuyên sâu** | **OpenTelemetry (OTLP)** → **Grafana Cloud** | Tự động đẩy Metrics (ASP.NET Core, HTTP, .NET Runtime, Npgsql), Distributed Traces và Logs lên Grafana Cloud (kích hoạt khi có `OTEL_EXPORTER_OTLP_ENDPOINT`). |
| **Giám sát nhanh trên Web** | `GET /api/v1/system/health-summary` (`SUPER_ADMIN`) | Trả trạng thái tổng thể tiếng Việt, mức dùng RAM & ổ đĩa VPS, độ trễ & số kết nối PostgreSQL, người online, trạng thái sao lưu gần nhất, Outbox lỗi và 100 lỗi `[ERR]` gần nhất trong ngày. |
| **Sao lưu tự động 3-2-1** | `scripts/backup-production.sh` (Cron `02:00` sáng) | Chạy `pg_dump -Fc` → kiểm chứng tính toàn vẹn bằng `pg_restore --list` → lưu local 7 ngày → mã hóa **AES-256 (PBKDF2)** → đẩy lên **Backblaze B2** qua `rclone` (lưu giữ 30 ngày). |
| **Cảnh báo vận hành** | **Telegram Bot API** | Tự động gửi tin nhắn báo cáo kết quả sao lưu (thành công kèm dung lượng, dung lượng đĩa còn trống, hoặc cảnh báo ngay khi thất bại). |
| **Khôi phục an toàn** | `scripts/restore-production.sh` | 1 lệnh duy nhất: tự giải mã `.enc` → kiểm chứng file → yêu cầu xác nhận tên DB → chụp bản cứu hộ DB hiện tại (`safety_before_restore_*.dump`) → `pg_restore` → bật lại API & kiểm tra `/health`. |
| **CI/CD Tự động** | **GitHub Actions + GHCR** | Tự động build, chạy bộ unit test xUnit, đóng gói Docker image lên GHCR và SSH deploy lên VPS khi push vào `main`. |

<details>
<summary><strong>🛠️ Mẫu lệnh xem &amp; khôi phục dữ liệu 1 dòng trên VPS (chỉ cần thay tên file)</strong></summary>

1. **Xem danh sách bản sao lưu trên Backblaze Cloud (30 ngày) &amp; ổ cứng VPS (7 ngày):**
```bash
echo "=== BACKBLAZE CLOUD ==="; rclone ls b2:<TEN_BUCKET>/etm; echo "=== LOCAL VPS ==="; ls -lh /opt/etm/backups
```

2. **Khôi phục từ file trên VPS (trong 7 ngày gần nhất):**
```bash
/opt/etm/scripts/restore-production.sh /opt/etm/backups/THAY_TEN_FILE_O_DAY.dump
```

3. **Khôi phục từ file mã hóa trên Backblaze B2 Cloud (tới 30 ngày):**
```bash
FILE="THAY_TEN_FILE_O_DAY.dump.enc"; rclone copy "b2:<TEN_BUCKET>/etm/$FILE" /tmp/ && /opt/etm/scripts/restore-production.sh "/tmp/$FILE"
```

> [!IMPORTANT]
> Luôn lưu riêng 1 bản sao chuỗi **`BACKUP_PASSPHRASE`** (trong `/opt/etm/.env`) ra ngoài VPS. Nếu cần khôi phục lên một máy chủ mới, bạn bắt buộc cần chuỗi này để giải mã file `.dump.enc` tải từ Backblaze B2.

</details>

---

## 🧰 Công nghệ & Phiên bản

| Nhóm | Công nghệ & Phiên bản |
|---|---|
| **Nền tảng & Web** | .NET SDK `10.0.100` (`net10.0`), ASP.NET Core Web API, SignalR |
| **Cơ sở dữ liệu & ORM** | PostgreSQL 16 (`pgvector/pgvector:pg16`), EF Core `10.0.15`, Npgsql `10.0.4`, `Pgvector.EntityFrameworkCore` `0.3.0` |
| **Kiến trúc & Validate** | `MediatR` `14.2.0`, `FluentValidation` `12.1.1` |
| **Bảo mật** | `JwtBearer` `10.0.15`, `System.IdentityModel.Tokens.Jwt` `8.22.0`, `BCrypt.Net-Next` `4.2.0` |
| **Observability & Log** | `OpenTelemetry` (AspNetCore, Http, Runtime, OTLP Exporter), `Serilog.AspNetCore` `10.0.0`, `Swashbuckle.AspNetCore` `6.6.2` |
| **Tích hợp ngoài** | `MailKit` `4.17.0` (SMTP), `CloudinaryDotNet` `1.29.3`, `WebPush` `1.0.12`, `ClosedXML` `0.105.1` (`.xlsx`), Google Gemini API, Backblaze B2 (`rclone`), Telegram Bot API |
| **Kiểm thử** | `xUnit` `2.5.3`, `Moq` `4.20.72`, `Microsoft.AspNetCore.Mvc.Testing` `10.0.2`, EF Core InMemory `10.0.15` |

---

## ⚙️ Cài đặt & Chạy Local

### Yêu cầu
- **.NET 10 SDK** (`dotnet --version` ≥ `10.0.100`)
- **PostgreSQL 16** (khuyến nghị cài extension `pgvector` cho tìm kiếm ngữ nghĩa AI)
- **Docker &amp; Docker Compose** (tùy chọn)

<details>
<summary><strong>🔧 Biến cấu hình mẫu (appsettings.Development.json / .env — toàn bộ là giá trị giả)</strong></summary>

Ứng dụng kiểm tra bắt buộc `ConnectionStrings:DefaultConnection` và `JwtOptions:SecretKey` (≥ 32 ký tự) khi khởi động. Các nhóm tích hợp ngoài là tùy chọn:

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

**Biến môi trường bổ sung trên Production (`.env` VPS cho Grafana Cloud, Backblaze B2 &amp; Telegram):**

```env
# OpenTelemetry -> Grafana Cloud (để trống sẽ tự tắt)
OTEL_SERVICE_NAME=mh-work-backend
OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp-gateway-prod-ap-southeast-1.grafana.net/otlp
OTEL_EXPORTER_OTLP_HEADERS=Authorization=Basic YOUR_BASE64_INSTANCE_AND_TOKEN
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf

# Sao lưu 3-2-1 (Backblaze B2 + Mã hóa AES-256 + Cảnh báo Telegram)
BACKUP_PASSPHRASE=REPLACE_WITH_STRONG_ENCRYPTION_PASSPHRASE
BACKUP_RCLONE_DEST=b2:YOUR_BUCKET_NAME/etm
TELEGRAM_BOT_TOKEN=YOUR_TELEGRAM_BOT_TOKEN
TELEGRAM_CHAT_ID=YOUR_TELEGRAM_CHAT_ID
```

</details>

### Lệnh chạy nhanh

```bash
# 1. Chạy trực tiếp bằng .NET CLI (tự động áp dụng EF Core Migrations khi khởi động)
dotnet run --project EnterpriseTaskManagement.API --launch-profile http
# -> API: http://localhost:5000 | Swagger (Dev): http://localhost:5000/swagger | Health: http://localhost:5000/health

# 2. Hoặc chạy bằng Docker Compose (PostgreSQL + Backend)
docker compose up -d --build
```

### Chạy kiểm thử tự động

```bash
# Unit & API tests (không cần PostgreSQL thật)
dotnet test EnterpriseTaskManagement.Tests/EnterpriseTaskManagement.Tests.csproj -c Release --filter "FullyQualifiedName!~LivePostgres&FullyQualifiedName!~PostgreSql"
```

---

## 👥 Vai trò & Phân quyền

| Vai trò | Phạm vi & Quyền chính |
|---|---|
| `SUPER_ADMIN` | Toàn quyền hệ thống: quản trị tổ chức, vai trò/quyền, nhật ký kiểm toán, phiên đăng nhập, **Giám sát hệ thống (`/system-monitor`)** và mọi dự án. |
| `ORG_ADMIN` | Quản trị tổ chức, phòng ban, nhân sự, dự án, báo cáo toàn tổ chức và quản lý phiên đăng nhập. |
| `HR` | Quản lý hồ sơ nhân viên, duyệt tài khoản chờ, điều chuyển phòng ban và xem chức vụ/người dùng. |
| `EMPLOYEE` | Xem dự án/công việc trong phạm vi tham gia, thực thi & bình luận công việc được giao, dùng Lịch, Chat và Thông báo. |
| **Trưởng phòng / Phó phòng** *(ngữ cảnh phòng ban)* | Quản lý thành viên phòng ban phụ trách, xem báo cáo phòng ban và tạo dự án trong phòng; riêng Trưởng phòng có quyền đổi vai trò trong phòng, chỉ định/chuyển giao PM và xóa dự án chưa hoàn thành. |
| **PM / Thành viên / Chỉ xem** *(ngữ cảnh dự án)* | PM điều hành dự án, xem báo cáo dự án, quản lý thành viên và duyệt `Review → Done`; Thành viên thực thi việc được giao; Viewer chỉ xem. |

---

## 🔗 Liên kết

- **Frontend Web Repository:** [TommyH2004-faker/enterpriseFe](https://github.com/TommyH2004-faker/enterpriseFe)
