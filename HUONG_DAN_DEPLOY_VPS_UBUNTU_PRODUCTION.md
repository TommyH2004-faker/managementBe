# HƯỚNG DẪN TRIỂN KHAI HỆ THỐNG HIỆN ĐẠI (CI/CD): DOCKER (BACKEND VPS) + VERCEL (FRONTEND) + GITHUB ACTIONS

> **Mô hình triển khai chuẩn DevOps 2026:**  
> 1. **Frontend (React 19 + Vite):** Triển khai trên **Vercel** (Miễn phí, CDN toàn cầu, Auto SSL, tự động deploy khi git push).  
> 2. **Backend (.NET 8 + SignalR) & Database (PostgreSQL 16 + pgvector):** Đóng gói **Docker & Docker Compose** chạy trên VPS Ubuntu.  
> 3. **Tự động hóa CI/CD:** **GitHub Actions** tự động SSH vào VPS build lại Backend; **Vercel** tự động build Frontend.  

---

## MỤC LỤC
1. [Sơ đồ Luồng Hoạt động Tổng thể](#1-sơ-đồ-luồng-hoạt-động-tổng-thể)
2. [Phần 1: Đóng gói Backend .NET 8 & CSDL bằng Docker trên VPS](#phần-1-đóng-gói-backend-net-8--csdl-bằng-docker-trên-vps)
   * 1.1 Tạo file `Dockerfile` cho Backend
   * 1.2 Tạo file `docker-compose.yml` (Backend + PostgreSQL pgvector + Nginx SSL)
   * 1.3 Cấu hình CORS ở Backend để nhận API từ Vercel
   * 1.4 Chạy hệ thống trên VPS bằng 1 lệnh duy nhất
3. [Phần 2: Triển khai Frontend lên Vercel & Kết nối API Backend](#phần-2-triển-khai-frontend-lên-vercel--kết-nối-api-backend)
   * 2.1 Cấu hình chống lỗi 404 trên Vercel (`vercel.json`)
   * 2.2 Đẩy code lên Vercel & Cài đặt biến môi trường `VITE_API_BASE_URL`
   * 2.3 Gắn Tên miền riêng (`yourdomain.com`) trên Vercel
4. [Phần 3: Quy trình Tự động hóa CI/CD (Cập nhật liên tục khi sửa code)](#phần-3-quy-trình-tự-động-hóa-cicd-cập-nhật-liên-tục-khi-sửa-code)
   * 3.1 Luồng cập nhật tự động của Frontend (Vercel Git Integration)
   * 3.2 Luồng cập nhật tự động của Backend (GitHub Actions Workflow)
   * 3.3 Cách cấu hình GitHub Secrets kết nối VPS
5. [Cấu hình DNS Tên miền Đồng bộ](#5-cấu-hình-dns-tên-miền-đồng-bộ)
6. [Các lệnh Vận hành & Giám sát Docker trên VPS](#6-các-lệnh-vận-hành--giám-sát-docker-trên-vps)

---

## 1. SƠ ĐỒ LUỒNG HOẠT ĐỘNG TỔNG THỂ

```mermaid
graph TD
    subgraph "MÁY TÍNH CÁ NHÂN (DEVELOPER)"
        Dev["Bạn sửa code & gõ: git push"]
    end

    subgraph "GITHUB REPOSITORIES"
        RepoFE["Repo Frontend (FeManagement)"]
        RepoBE["Repo Backend (EnterpriseTaskManagement)"]
    end

    subgraph "FRONTEND DEPLOYMENT (VERCEL)"
        VercelEngine["Vercel Build Engine"]
        DomainFE["https://yourdomain.com (Global CDN + Auto SSL)"]
    end

    subgraph "BACKEND DEPLOYMENT (VPS UBUNTU + DOCKER)"
        GHAction["GitHub Actions Runner (CI/CD)"]
        
        subgraph "Docker Compose Network"
            NginxProxy["Nginx Container (SSL api.yourdomain.com + WebSocket WSS)"]
            BackendApp[".NET 8 Web API Container (Port 5000)"]
            PostgresDb[("PostgreSQL 16 + pgvector Container (Port 5432)")]
        end
        DomainBE["https://api.yourdomain.com"]
    end

    Dev -->|Push code FE| RepoFE
    Dev -->|Push code BE| RepoBE

    RepoFE -->|Webhook tự động| VercelEngine
    VercelEngine --> DomainFE

    RepoBE -->|Trigger Workflow| GHAction
    GHAction -->|SSH Deploy lệnh docker compose| NginxProxy

    NginxProxy --> DomainBE
    DomainBE --> BackendApp
    BackendApp --> PostgresDb

    DomainFE <-->|Gọi REST API & SignalR WebSockets| DomainBE
```

---

## PHẦN 1: ĐÓNG GÓI BACKEND .NET 8 & CSDL BẰNG DOCKER TRÊN VPS

### 1.1. Tạo file `Dockerfile` cho Backend .NET 8
Tạo file `Dockerfile` nằm ngay tại thư mục gốc Backend `D:\EnterpriseTaskManagement\Dockerfile`:

```dockerfile
# ============================================================
# GIAI ĐOẠN 1: Build source code bằng .NET 8 SDK
# ============================================================
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# 1. Copy file csproj và restore dependencies trước (tận dụng Docker layer cache)
COPY ["EnterpriseTaskManagement.Domain/EnterpriseTaskManagement.Domain.csproj", "EnterpriseTaskManagement.Domain/"]
COPY ["EnterpriseTaskManagement.Application/EnterpriseTaskManagement.Application.csproj", "EnterpriseTaskManagement.Application/"]
COPY ["EnterpriseTaskManagement.Infrastructure/EnterpriseTaskManagement.Infrastructure.csproj", "EnterpriseTaskManagement.Infrastructure/"]
COPY ["EnterpriseTaskManagement.API/EnterpriseTaskManagement.API.csproj", "EnterpriseTaskManagement.API/"]

RUN dotnet restore "EnterpriseTaskManagement.API/EnterpriseTaskManagement.API.csproj"

# 2. Copy toàn bộ mã nguồn còn lại và publish bản Release
COPY . .
WORKDIR "/src/EnterpriseTaskManagement.API"
RUN dotnet publish "EnterpriseTaskManagement.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ============================================================
# GIAI ĐOẠN 2: Runtime siêu nhẹ (chỉ chứa môi trường chạy, ~150MB)
# ============================================================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Cài đặt múi giờ Việt Nam
ENV TZ=Asia/Ho_Chi_Minh
RUN ln -snf /usr/share/zoneinfo/$TZ /etc/localtime && echo $TZ > /etc/timezone

COPY --from=build /app/publish .

# Expose cổng 5000 nội bộ trong container
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000

ENTRYPOINT ["dotnet", "EnterpriseTaskManagement.API.dll"]
```

---

### 1.2. Tạo file `docker-compose.yml` trên VPS
Tạo thư mục trên VPS: `/var/www/enterprise-task` và tạo file `docker-compose.yml`:

```yaml
version: '3.8'

services:
  # ------------------------------------------------------------
  # CSDL: PostgreSQL 16 tích hợp sẵn extension pgvector cho AI
  # ------------------------------------------------------------
  db:
    image: pgvector/pgvector:pg16
    container_name: etm_postgres_db
    restart: always
    environment:
      POSTGRES_DB: EnterpriseTaskDb
      POSTGRES_USER: etm_user
      POSTGRES_PASSWORD: YourSuperPassword2026!
      TZ: Asia/Ho_Chi_Minh
    volumes:
      - postgres_data:/var/lib/postgresql/data
    networks:
      - etm_network
    # Port chỉ dùng nội bộ giữa các container, không mở ra ngoài Internet
    expose:
      - "5432"

  # ------------------------------------------------------------
  # BACKEND: .NET 8 Web API + SignalR Hubs
  # ------------------------------------------------------------
  backend:
    build:
      context: .
      dockerfile: Dockerfile
    container_name: etm_backend_api
    restart: always
    depends_on:
      - db
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ConnectionStrings__DefaultConnection=Host=db;Port=5432;Database=EnterpriseTaskDb;Username=etm_user;Password=YourSuperPassword2026!;Include Error Detail=true
      - JwtOptions__Issuer=EnterpriseTaskManagement
      - JwtOptions__Audience=EnterpriseTaskManagementClient
      - JwtOptions__SecretKey=YOUR_VERY_LONG_SUPER_SECRET_KEY_FOR_JWT_PRODUCTION_SECURITY_2026!
      - JwtOptions__ExpirationInMinutes=60
      - JwtOptions__RefreshTokenExpirationInDays=7
      - AppUrls__BackendBaseUrl=https://api.yourdomain.com
      - AppUrls__FrontendBaseUrl=https://yourdomain.com
      # Cho phép Frontend từ Vercel gọi API mà không bị lỗi CORS
      - Cors__AllowedOrigins__0=https://yourdomain.com
      - Cors__AllowedOrigins__1=https://www.yourdomain.com
      - Cors__AllowedOrigins__2=https://your-app.vercel.app
      # Cấu hình AI Gemini
      - AI__Gemini__ApiKey=DIEN_GEMINI_API_KEY_CUA_BAN_VAO_DAY
      - AI__Gemini__ChatModel=gemini-flash-lite-latest
      - AI__Gemini__RouterModel=gemini-flash-lite-latest
      - AI__Gemini__EmbeddingModel=gemini-embedding-001
      - AI__Gemini__EmbeddingDimensions=768
    networks:
      - etm_network
    expose:
      - "5000"

  # ------------------------------------------------------------
  # NGINX: Reverse Proxy + WebSocket SignalR + Tự cấp SSL
  # ------------------------------------------------------------
  nginx:
    image: nginx:alpine
    container_name: etm_nginx_proxy
    restart: always
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./nginx/nginx.conf:/etc/nginx/conf.d/default.conf:ro
      - ./certbot/conf:/etc/letsencrypt:ro
      - ./certbot/www:/var/www/certbot:ro
    depends_on:
      - backend
    networks:
      - etm_network

volumes:
  postgres_data:
    driver: local

networks:
  etm_network:
    driver: bridge
```

---

### 1.3. Cấu hình Nginx cho Domain API (`nginx/nginx.conf`)
Tạo thư mục `nginx` trên VPS cùng cấp với file `docker-compose.yml`, tạo file `nginx/nginx.conf`:

```nginx
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 80;
    server_name api.yourdomain.com;

    # Phục vụ xác thực cấp chứng chỉ SSL Certbot
    location /.well-known/acme-challenge/ {
        root /var/www/certbot;
    }

    # Tự động chuyển hướng toàn bộ sang HTTPS
    location / {
        return 301 https://$host$request_uri;
    }
}

server {
    listen 443 ssl http2;
    server_name api.yourdomain.com;

    ssl_certificate     /etc/letsencrypt/live/api.yourdomain.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/api.yourdomain.com/privkey.pem;

    client_max_body_size 50M;

    # 1. Cấu hình chuyên dụng cho SignalR WebSockets (WSS)
    location /hubs/ {
        proxy_pass         http://backend:5000;
        proxy_http_version 1.1;
        proxy_set_header   Upgrade $http_upgrade;
        proxy_set_header   Connection $connection_upgrade;
        proxy_set_header   Host $host;
        proxy_set_header   X-Real-IP $remote_addr;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
        proxy_cache_bypass $http_upgrade;

        proxy_read_timeout 3600s;
        proxy_send_timeout 3600s;
    }

    # 2. Cấu hình cho RESTful API Endpoints
    location / {
        proxy_pass         http://backend:5000;
        proxy_http_version 1.1;
        proxy_set_header   Host $host;
        proxy_set_header   X-Real-IP $remote_addr;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

---

### 1.4. Lệnh chạy hệ thống trên VPS (Chỉ cần gõ 1 lần)
Cài Docker và Docker Compose trên VPS Ubuntu (nếu chưa cài):
```bash
sudo apt update
sudo apt install -y docker.io docker-compose-v2
sudo systemctl enable docker
sudo systemctl start docker
```

Chạy toàn bộ Backend + CSDL + Nginx bằng 1 lệnh:
```bash
cd /var/www/enterprise-task
docker compose up -d --build
```
> [!NOTE]
> Để cấp SSL cho `api.yourdomain.com`, bạn có thể dùng Certbot độc lập trên VPS:
> `sudo apt install certbot -y && sudo certbot certonly --standalone -d api.yourdomain.com`

---

## PHẦN 2: TRIỂN KHAI FRONTEND LÊN VERCEL & KẾT NỐI API BACKEND

Vercel là nền tảng số 1 thế giới để host ứng dụng React / Vite.

### 2.1. Cấu hình chống lỗi 404 khi F5 trên Vercel (`vercel.json`)
Trong thư mục Frontend `D:\FeManagement`, tạo file `vercel.json` ngay tại thư mục gốc:

```json
{
  "rewrites": [
    {
      "source": "/(.*)",
      "destination": "/index.html"
    }
  ]
}
```
*(File này đảm bảo khi người dùng truy cập trực tiếp link `/tasks/123` hoặc F5 tải lại trang, Vercel sẽ chuyển tiếp cho React Router xử lý thay vì báo lỗi 404 Not Found).*

---

### 2.2. Các bước đưa Frontend lên Vercel
1. Đẩy mã nguồn Frontend `FeManagement` lên GitHub Repository của bạn.
2. Truy cập [https://vercel.com](https://vercel.com), đăng nhập bằng tài khoản GitHub.
3. Nhấn **"Add New..."** $\rightarrow$ chọn **"Project"** $\rightarrow$ Chọn repository `FeManagement`.
4. Trong mục **Environment Variables** (Biến môi trường), thêm một biến duy nhất:
   * **Key:** `VITE_API_BASE_URL`
   * **Value:** `https://api.yourdomain.com` *(Địa chỉ API Backend trên VPS của bạn)*
5. Nhấn nút **"Deploy"**.  
   Vercel sẽ tự động tải dependencies, chạy `npm run build` và cấp cho bạn một domain chạy thử nghiệm: `https://ten-du-an-cua-ban.vercel.app`.

---

### 2.3. Gắn tên miền chính thức (`yourdomain.com`) trên Vercel
1. Trong trang quản lý dự án trên Vercel, chọn tab **Settings** $\rightarrow$ **Domains**.
2. Nhập `yourdomain.com` và `www.yourdomain.com` rồi nhấn **Add**.
3. Vercel sẽ hiển thị hướng dẫn cấu hình DNS. Bạn chỉ cần vào trang quản lý tên miền và thêm:
   * Bản ghi **A** cho `@` trỏ đến IP Vercel: `76.76.21.21`
   * Bản ghi **CNAME** cho `www` trỏ đến: `cname.vercel-dns.com`
4. Trong vòng 1 - 2 phút, Vercel sẽ tự động cấp chứng chỉ SSL có ổ khóa xanh và kích hoạt trang web của bạn!

---

## PHẦN 3: QUY TRÌNH TỰ ĐỘNG HÓA CI/CD (CẬP NHẬT LIÊN TỤC KHI SỬA CODE)

### 3.1. Đối với Frontend: Tự động 100% nhờ Vercel
* Bạn **không cần cấu hình thêm bất kỳ script nào**.
* Mỗi khi bạn sửa code giao diện ở máy tính và gõ:
  ```bash
  git commit -m "Update UI"
  git push origin main
  ```
* Vercel tự động nhận diện webhook từ GitHub, tự build và cập nhật website thật sau 30 giây!

---

### 3.2. Đối với Backend: Tự động hóa qua GitHub Actions
Khi sửa logic Backend, bạn muốn mỗi lần `git push` là VPS tự động cập nhật container mới nhất mà bạn không cần mở SSH vào VPS.

Tại thư mục gốc Backend, tạo thư mục và file:  
`.github/workflows/deploy-backend.yml`:

```yaml
name: Deploy Backend to VPS

on:
  push:
    branches:
      - main
    paths:
      # Chỉ kích hoạt khi có thay đổi trong Backend
      - 'EnterpriseTaskManagement.**/**'
      - 'Dockerfile'
      - 'docker-compose.yml'

jobs:
  deploy:
    name: Build & Deploy to VPS
    runs-on: ubuntu-latest

    steps:
      - name: Checkout code
        uses: actions/checkout@v4

      - name: Deploy via SSH to VPS
        uses: appleboy/ssh-action@v1.0.3
        with:
          host: ${{ secrets.VPS_HOST }}
          username: ${{ secrets.VPS_USER }}
          key: ${{ secrets.VPS_SSH_KEY }}
          port: ${{ secrets.VPS_PORT || 22 }}
          script: |
            cd /var/www/enterprise-task
            
            echo "1. Pulling latest code from GitHub..."
            git pull origin main
            
            echo "2. Rebuilding and restarting Docker containers..."
            docker compose up -d --build backend
            
            echo "3. Cleaning up old unused images..."
            docker image prune -f
            
            echo "Deploy Backend completed successfully!"
```

---

### 3.3. Cách cài đặt GitHub Secrets để GitHub Actions kết nối được vào VPS
Trên giao diện GitHub của Repo Backend:
1. Vào **Settings** $\rightarrow$ **Secrets and variables** $\rightarrow$ **Actions** $\rightarrow$ Nhấn **"New repository secret"**.
2. Thêm các Secret sau:
   * `VPS_HOST`: Địa chỉ IP của VPS (ví dụ: `123.45.67.89`).
   * `VPS_USER`: Tên tài khoản đăng nhập VPS (thường là `root` hoặc `ubuntu`).
   * `VPS_SSH_KEY`: Khóa riêng tư SSH Private Key (`id_rsa`) của bạn để đăng nhập không cần mật khẩu (hoặc dùng `VPS_PASSWORD` nếu cấu hình SSH password).
   * `VPS_PORT`: Cổng SSH (mặc định là `22`).

Từ bây giờ: **Cứ gõ `git push` là cả Frontend và Backend tự động lên sóng!**

---

## 5. CẤU HÌNH DNS TÊN MIỀN ĐỒNG BỘ

Tóm tắt toàn bộ các bản ghi DNS bạn cần cấu hình tại nhà đăng ký tên miền:

| Loại bản ghi (Type) | Tên (Host) | Giá trị (Target / IP) | Mục đích |
| :---: | :---: | :---: | :--- |
| **A** | `@` | `76.76.21.21` | Trỏ domain chính về Vercel (Frontend) |
| **CNAME** | `www` | `cname.vercel-dns.com` | Trỏ www về Vercel (Frontend) |
| **A** | `api` | `IP_VPS_CUA_BAN` | Trỏ subdomain API về VPS Ubuntu (Docker Backend) |

---

## 6. CÁC LỆNH VẬN HÀNH & GIÁM SÁT DOCKER TRÊN VPS

Khi cần kiểm tra trạng thái trên VPS, bạn chỉ cần dùng các lệnh Docker ngắn gọn:

```bash
# 1. Xem danh sách các container đang chạy
docker compose ps

# 2. Xem log trực tiếp của Backend (Realtime Log)
docker compose logs -f backend

# 3. Xem log của CSDL PostgreSQL
docker compose logs -f db

# 4. Khởi động lại toàn bộ hệ thống
docker compose restart

# 5. Dừng hệ thống
docker compose down

# 6. Khởi động lại và build lại code mới
docker compose up -d --build
```

---

## SO SÁNH GIỮA 2 CÁCH TRIỂN KHAI

| Tiêu chí | Cài thủ công trên Ubuntu (Cách cũ) | Docker + Vercel + GitHub Actions (Cách này) |
| :--- | :--- | :--- |
| **Độ khó cài đặt ban đầu** | Khá phức tạp (phải cài Postgres, extension pgvector, .NET SDK, systemd) | **Rất dễ** (Docker và pgvector chỉ 1 lệnh, Vercel tự động build) |
| **Tốc độ tải trang Frontend** | Phụ thuộc đường truyền của 1 VPS duy nhất | **Siêu nhanh** nhờ mạng lưới CDN toàn cầu của Vercel |
| **Quy trình khi sửa code** | Phải SSH vào VPS, gõ lệnh build và restart thủ công | **Tự động 100%**: Chỉ cần `git push` là hệ thống tự cập nhật |
| **Sao lưu & Di chuyển server** | Cực kỳ khó khăn khi chuyển sang VPS mới | **Cực nhanh**: Chỉ cần copy file `docker-compose.yml` sang VPS mới là chạy ngay |

---

## 7. QUY CHUẨN AN TOÀN BẢO MẬT: BẢO VỆ KEY & DỮ LIỆU TUYỆT ĐỐI (ZERO LEAKAGE)

Để tuyệt đối **không lộ API Key, Secret Token, mật khẩu CSDL, mật khẩu Email** ra ngoài Internet hoặc GitHub Repository, hệ thống đã được quy hoạch theo mô hình **3 lớp cô lập hoàn toàn**:

```
+-----------------------------------------------------------------------------------+
|                                 KIẾN TRÚC BẢO MẬT KEY                              |
+-----------------------------------------------------------------------------------+
| 1. FRONTEND (Vercel)        : CHỈ CHỨA VITE_API_BASE_URL (URL công khai)          |
|                               KHÔNG CHỨA Gemini Key, Cloudinary Secret, DB Pass   |
|                                                                                   |
| 2. GITHUB REPOSITORY        : CHỈ CHỨA MẪU (.env.example, appsettings.json trống)   |
|                               .gitignore chặn toàn bộ file cấu hình có key thật   |
|                                                                                   |
| 3. VPS UBUNTU RUNTIME       : Lưu trữ trong file .env riêng biệt trên VPS         |
|                               Phân quyền chmod 600 (chỉ root/user đọc được)       |
+-----------------------------------------------------------------------------------+
```

### 7.1. Bảo mật ở phía Frontend (`FeManagement`)
- **Nguyên tắc bất biến:** Mọi biến có tiền tố `VITE_` đều sẽ bị Vite đóng gói trực tiếp vào file Javascript chạy trên trình duyệt người dùng.
- Do đó, Frontend **CHỈ PHÉP** chứa duy nhất:
  ```env
  VITE_API_BASE_URL=https://api.yourdomain.com
  ```
- **Tuyệt đối không gọi trực tiếp Gemini hoặc Cloudinary từ Frontend:**
  - Người dùng chat AI: Frontend gọi Endpoint `/api/v1/aichat/ask` của Backend. Backend sẽ thay mặt gọi Gemini bằng API Key bảo mật lưu ở VPS.
  - Người dùng upload file: Frontend gọi Endpoint Upload của Backend. Backend ký token Cloudinary hoặc upload trực tiếp.
- File `.gitignore` của Frontend đã chặn tất cả các file: `.env`, `.env.local`, `.env.production`.

### 7.2. Bảo mật ở phía Backend (`EnterpriseTaskManagement`)
- File `EnterpriseTaskManagement.API/appsettings.json` trong Git repository: **Tất cả các trường nhạy cảm đều để trống `""`**.
- File `appsettings.Development.json` (chứa key máy cá nhân): **Đã được thêm vào `.gitignore` và untrack khỏi Git**. Nhờ đó, bạn code local thoải mái mà không lo commit nhầm key lên GitHub.
- Tạo file mẫu `appsettings.Development.json.example` không có key để commit lên repo cho thành viên khác tham khảo.

### 7.3. Bảo mật ở phía Docker trên VPS Ubuntu
- `docker-compose.yml` không ghi cứng password hoặc key mà dùng biến tham chiếu `${POSTGRES_PASSWORD}`, `${GEMINI_API_KEY}`, v.v.
- Trên VPS, tạo file `.env` từ `.env.example`:
  ```bash
  cd /var/www/enterprise-task
  cp .env.example .env
  nano .env
  # Điền key thật của bạn vào đây
  ```
- Phân quyền chặt chẽ cho file `.env` trên VPS:
  ```bash
  chmod 600 .env
  # Chỉ người dùng hiện tại mới có quyền đọc/ghi file này!
  ```

### 7.4. Bảo mật GitHub Actions (CI/CD)
- Khi dùng GitHub Actions deploy lên VPS, thông tin SSH (IP VPS, Port, User, SSH Private Key) không được viết vào code YAML.
- Tất cả được khai báo trong: **GitHub Repository -> Settings -> Secrets and variables -> Actions**:
  - `VPS_HOST`
  - `VPS_PORT`
  - `VPS_USER`
  - `VPS_SSH_KEY`
- Khi workflow chạy, GitHub Actions sẽ tự động che dấu (mask `***`) toàn bộ các giá trị này trong log chạy, ngăn chặn tuyệt đối nguy cơ bị xem trộm.

