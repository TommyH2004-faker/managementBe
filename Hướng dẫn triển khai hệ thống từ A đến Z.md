# 🚀 Hướng dẫn triển khai hệ thống từ A đến Z

**Backend:** .NET 8 + PostgreSQL (pgvector) chạy Docker trên VPS Ubuntu **Frontend:** React 19 trên Vercel **CI/CD:** GitHub Actions

---

## 1. Tổng quan

### 1.1. Các file đã có sẵn trong mã nguồn

Bạn **không cần viết thêm** file cấu hình nào, chỉ cần làm theo 6 bước bên dưới.

| # | File | Vị trí | Chức năng |
| --- | --- | --- | --- |
| 1 | `Dockerfile` | `EnterpriseTaskManagement/` | Đóng gói Backend .NET 8 (multi-stage, múi giờ VN, cổng 5000) |
| 2 | `docker-compose.yml` | `EnterpriseTaskManagement/` | Chạy PostgreSQL 16 (pgvector) + Backend API, đọc biến từ `.env` |
| 3 | `.env` | `EnterpriseTaskManagement/` | Chứa key và cấu hình thật (đã bị `.gitignore` chặn) |
| 4 | `Program.cs` | `EnterpriseTaskManagement.API/` | Tự bật extension `vector` và chạy `Database.Migrate()` |
| 5 | `nginx-production.conf` | `deploy/` | Nginx HTTPS + WebSocket (`/hubs/chat`) cho SignalR |
| 6 | `deploy-backend.yml` | `.github/workflows/` | Tự SSH vào VPS cập nhật Docker khi `git push` |
| 7 | `vercel.json` | `FeManagement/` | Tránh lỗi 404 khi F5 trên React Router |

### 1.2. Lộ trình 6 bước

```mermaid
flowchart LR
    B1["1. Trỏ DNS"] --> B2["2. Điền .env"]
    B2 --> B3["3. Push GitHub"]
    B3 --> B4["4. Chạy BE trên VPS"]
    B4 --> B5["5. Deploy FE Vercel"]
    B5 --> B6["6. GitHub Secrets"]
```

> **Chuẩn bị trước:** 1 tên miền, 1 VPS Ubuntu (có quyền root/sudo), tài khoản GitHub và Vercel. Trong tài liệu, thay `yourdomain.com` bằng tên miền thật của bạn.

---

## 2. Bước 1 — Trỏ DNS

Vào trang quản lý tên miền (Tenten, Nhân Hòa, Mắt Bão, Namecheap, Cloudflare...) và tạo **3 bản ghi**:

| Loại | Host | Giá trị | TTL | Mục đích |
| --- | --- | --- | --- | --- |
| **A** | `@` | `76.76.21.21` | Auto / 300 | `yourdomain.com` → Vercel (Frontend) |
| **CNAME** | `www` | `cname.vercel-dns.com` | Auto / 300 | `www.yourdomain.com` → Vercel |
| **A** | `api` | `IP_VPS_CỦA_BẠN` | Auto / 300 | `api.yourdomain.com` → VPS (Backend) |

> ⚠️ **Dùng Cloudflare?** Đặt bản ghi `api` ở chế độ **DNS only (mây xám)** trong lúc cài SSL ở Bước 4, để tránh xung đột kết nối và WebSocket.

---

## 3. Bước 2 — Điền file `.env` của Backend

Mở `EnterpriseTaskManagement/.env` trên máy và điền **16 biến** sau.

### Database

| Biến | Giá trị | Ghi chú |
| --- | --- | --- |
| `POSTGRES_DB` | `EnterpriseTaskDb` | Giữ mặc định |
| `POSTGRES_USER` | `etm_admin` | Giữ mặc định |
| `POSTGRES_PASSWORD` | *Tự đặt* | Mật khẩu mạnh, không chứa dấu cách |

### Bảo mật và địa chỉ

| Biến | Giá trị | Ghi chú |
| --- | --- | --- |
| `JWT_SECRET_KEY` | Chuỗi ngẫu nhiên **≥ 64 ký tự** | Không dùng chuỗi mẫu, hãy tự sinh chuỗi riêng |
| `BACKEND_BASE_URL` | `https://api.yourdomain.com` | Không có dấu `/` cuối |
| `FRONTEND_BASE_URL` | `https://yourdomain.com` | Không có dấu `/` cuối |
| `CORS_ORIGIN_0` | `https://yourdomain.com` | Cho phép gọi API |
| `CORS_ORIGIN_1` | `https://www.yourdomain.com` | Bản có `www` |
| `CORS_ORIGIN_2` | `https://ten-app.vercel.app` | Link Vercel cấp, cập nhật lại sau Bước 5 |

### Dịch vụ bên thứ ba

| Biến | Giá trị | Lấy ở đâu |
| --- | --- | --- |
| `GEMINI_API_KEY` | `AIzaSy...` | [Google AI Studio](https://aistudio.google.com/) |
| `CLOUDINARY_CLOUD_NAME` | Cloud name | Dashboard Cloudinary |
| `CLOUDINARY_API_KEY` | API key | Dashboard Cloudinary |
| `CLOUDINARY_API_SECRET` | API secret | Dashboard Cloudinary |
| `EMAIL_USERNAME` | `email@gmail.com` | Gmail dùng để gửi thông báo |
| `EMAIL_PASSWORD` | App Password 16 ký tự | Mật khẩu ứng dụng của Google |
| `EMAIL_FROM_EMAIL` | `email@gmail.com` | Giống `EMAIL_USERNAME` |

> 💡 Các key Gemini, Cloudinary, Email đang chạy tốt có thể copy từ `appsettings.Development.json`. 🔐 **Không chia sẻ** file `.env` hay các key này qua chat, ảnh chụp màn hình hoặc tài liệu. Nếu từng lộ, hãy tạo lại key mới.

---

## 4. Bước 3 — Push code lên GitHub

`.env` và `appsettings.Development.json` đã bị `.gitignore` chặn nên sẽ **không** bị đẩy lên.

```powershell
# Backend: mở Terminal tại EnterpriseTaskManagement
git push origin main

# Frontend: mở Terminal tại FeManagement
git push origin main
```

---

## 5. Bước 4 — Cài và chạy Backend trên VPS

SSH vào VPS:

```bash
ssh root@IP_VPS_CUA_BAN
```

### 4.1. Cài Docker, Git, Nginx, Certbot (chỉ làm 1 lần)

```bash
sudo apt update && sudo apt upgrade -y
sudo apt install -y git curl nginx certbot python3-certbot-nginx docker.io docker-compose-v2
sudo systemctl enable --now docker
sudo systemctl enable --now nginx
```

### 4.2. Mở tường lửa (SSH, HTTP, HTTPS)

```bash
sudo ufw allow OpenSSH
sudo ufw allow 'Nginx Full'
sudo ufw --force enable
```

### 4.3. Clone mã nguồn

```bash
sudo mkdir -p /var/www/enterprise-task
cd /var/www/enterprise-task
git clone https://github.com/TEN_TAI_KHOAN/TEN_REPO_BACKEND.git .
```

> Repo **Private**: khi được hỏi mật khẩu, dán **Personal Access Token (PAT)** của GitHub.

### 4.4. Tạo `.env` trên VPS

```bash
nano /var/www/enterprise-task/.env
```

1. Dán toàn bộ nội dung `.env` đã điền ở Bước 2 (chuột phải để dán).
2. Lưu: `Ctrl + O` → `Enter` → thoát: `Ctrl + X`.
3. Khóa quyền đọc file:

```bash
chmod 600 /var/www/enterprise-task/.env
```

### 4.5. Khởi chạy bằng Docker Compose

```bash
cd /var/www/enterprise-task
docker compose up -d --build
```

Hệ thống sẽ tự: tải PostgreSQL 16 + pgvector, build .NET 8, rồi chạy `CREATE EXTENSION IF NOT EXISTS vector;` và `Database.Migrate()` để tạo bảng, roles, permissions.

Kiểm tra:

```bash
docker compose ps
docker compose logs -f backend
```

✅ Thấy `Cơ sở dữ liệu đã sẵn sàng!` và `Now listening on: http://[::]:5000` là thành công. Bấm `Ctrl + C` để thoát xem log.

### 4.6. Nginx Reverse Proxy và HTTPS miễn phí

**a) Tạo file cấu hình:**

```bash
sudo nano /etc/nginx/sites-available/etm-api.conf
```

**b) Dán nội dung (thay `api.yourdomain.com` bằng tên miền API thật):**

```nginx
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 80;
    server_name api.yourdomain.com;
    client_max_body_size 50M;

    # WebSocket cho SignalR (Chat, Notification, Kanban realtime)
    location /hubs/ {
        proxy_pass         http://127.0.0.1:5000;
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

    # RESTful API
    location / {
        proxy_pass         http://127.0.0.1:5000;
        proxy_http_version 1.1;
        proxy_set_header   Host $host;
        proxy_set_header   X-Real-IP $remote_addr;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

**c) Kích hoạt và cấp SSL:**

```bash
sudo ln -s /etc/nginx/sites-available/etm-api.conf /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl reload nginx
sudo certbot --nginx -d api.yourdomain.com
```

Certbot sẽ hỏi email → nhập email của bạn → gõ `Y` đồng ý. Xong, `https://api.yourdomain.com` đã có HTTPS.

---

## 6. Bước 5 — Deploy Frontend lên Vercel

1. Vào [vercel.com](https://vercel.com), đăng nhập bằng **GitHub**.
2. **Add New… → Project** → chọn repo `FeManagement` → **Import**.
3. Ở **Environment Variables**, thêm **1 biến**:
   - **Name:** `VITE_API_BASE_URL`
   - **Value:** `https://api.yourdomain.com` (không có `/` cuối)
4. Bấm **Deploy**, đợi khoảng 30 giây.
5. Gắn tên miền chính: **Settings → Domains** → nhập `yourdomain.com` → **Add**.

Vercel tự nhận bản ghi DNS ở Bước 1 và cấp SSL cho cả `yourdomain.com` lẫn `www.yourdomain.com`.

> Nhớ cập nhật `CORS_ORIGIN_2` trong `.env` trên VPS bằng link Vercel thật, rồi chạy `docker compose up -d`.

---

## 7. Bước 6 — Bật CI/CD tự động (GitHub Actions)

Sau bước này, mỗi lần `git push` Backend, GitHub tự SSH vào VPS và cập nhật Docker.

1. Vào repo **Backend** trên GitHub.
2. **Settings → Secrets and variables → Actions → New repository secret**.
3. Tạo các secret sau:

| Secret | Giá trị | Giải thích |
| --- | --- | --- |
| `VPS_HOST` | `103.xxx.xxx.xxx` | IP của VPS |
| `VPS_PORT` | `22` | Cổng SSH |
| `VPS_USER` | `root` hoặc `ubuntu` | Tài khoản đăng nhập |
| `VPS_PASSWORD` | Mật khẩu SSH | Hoặc dùng `VPS_SSH_KEY` (khuyến nghị) |

> 🔒 **Khuyến nghị:** dùng **SSH Key** thay mật khẩu (tạo bằng `ssh-keygen`, đặt public key vào `~/.ssh/authorized_keys` trên VPS, dán private key vào secret `VPS_SSH_KEY`). Nên dùng user thường thay vì `root`.

### 🎉 Hoàn tất

| Khi bạn sửa | Làm gì | Kết quả |
| --- | --- | --- |
| **Frontend** | `git push` | Vercel cập nhật sau khoảng 30 giây |
| **Backend** | `git push` | GitHub Actions cập nhật Docker sau khoảng 1 phút |

---

## 8. Phụ lục — Lệnh quản trị nhanh

Chạy tại `/var/www/enterprise-task`:

```bash
docker compose ps                      # Trạng thái container
docker compose logs -f backend         # Log Backend
docker compose logs -f db              # Log PostgreSQL
docker compose up -d                   # Áp dụng thay đổi .env
docker compose restart                 # Khởi động lại toàn bộ

# Sao lưu database ra file .sql
docker exec -t etm_postgres_db pg_dump -U etm_admin EnterpriseTaskDb > backup_$(date +%F).sql
```

### Xử lý sự cố thường gặp

| Triệu chứng | Cách kiểm tra |
| --- | --- |
| Frontend gọi API bị chặn | Kiểm tra `CORS_ORIGIN_*` trong `.env` và `VITE_API_BASE_URL` trên Vercel |
| Chat/realtime không kết nối | Kiểm tra block `/hubs/` trong Nginx; Cloudflare phải để DNS only |
| Backend không lên | `docker compose logs -f backend`, kiểm tra biến `.env` thiếu hoặc sai |
| F5 bị 404 trên Frontend | Kiểm tra `vercel.json` đã được push |