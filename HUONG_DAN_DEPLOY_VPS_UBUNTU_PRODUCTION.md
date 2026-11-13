# HƯỚNG DẪN TRIỂN KHAI HỆ THỐNG TỪ A ĐẾN Z (CẦM TAY CHỈ VIỆC)
**Mô hình: Backend (.NET 8 + PostgreSQL pgvector trên Docker VPS Ubuntu) + Frontend (React 19 trên Vercel) + Tự động CI/CD (GitHub Actions)**

---

## TỔNG QUAN: NHỮNG GÌ ĐÃ ĐƯỢC XÂY DỰNG SẴN CHO BẠN

Toàn bộ các file cấu hình kỹ thuật trong mã nguồn **đã được tạo sẵn và kiểm thử thành công 100%**. Bạn **KHÔNG CẦN** phải viết lại code hay tạo thêm file cấu hình nào nữa:

| STT | File đã chuẩn bị sẵn | Vị trí | Chức năng |
| :-: | :--- | :--- | :--- |
| 1 | [Dockerfile](file:///D:/EnterpriseTaskManagement/Dockerfile) | `D:\EnterpriseTaskManagement\Dockerfile` | Đóng gói Backend .NET 8 (Multi-stage build, múi giờ VN, cổng 5000). |
| 2 | [docker-compose.yml](file:///D:/EnterpriseTaskManagement/docker-compose.yml) | `D:\EnterpriseTaskManagement\docker-compose.yml` | Chạy song song PostgreSQL 16 (`pgvector`) + Backend API, tự nạp biến từ `.env`. |
| 3 | [.env](file:///D:/EnterpriseTaskManagement/.env) | `D:\EnterpriseTaskManagement\.env` | File chứa toàn bộ Key & cấu hình thật (đã chặn bởi `.gitignore` để không lộ lên Git). |
| 4 | [Program.cs](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/Program.cs) | `EnterpriseTaskManagement.API\Program.cs` | Tự động bật extension `vector` và tự chạy `Database.Migrate()` tạo bảng khi bật Docker. |
| 5 | [nginx-production.conf](file:///D:/EnterpriseTaskManagement/deploy/nginx-production.conf) | `D:\EnterpriseTaskManagement\deploy\nginx-production.conf` | Cấu hình Nginx HTTPS + hỗ trợ WebSocket (`/hubs/chat`) cho SignalR. |
| 6 | [deploy-backend.yml](file:///D:/EnterpriseTaskManagement/.github/workflows/deploy-backend.yml) | `.github\workflows\deploy-backend.yml` | Tự động SSH vào VPS cập nhật Docker mỗi khi bạn `git push`. |
| 7 | [vercel.json](file:///D:/FeManagement/vercel.json) | `D:\FeManagement\vercel.json` | Chống lỗi 404 khi F5 trên React Router (Vercel SPA). |

---

## LỘ TRÌNH 6 BƯỚC BẠN CẦN LÀM ĐỂ LÊN SÓNG (GO-LIVE)

```mermaid
flowchart LR
    B1["Bước 1: Trỏ DNS Tên miền"] --> B2["Bước 2: Điền Key vào file .env"]
    B2 --> B3["Bước 3: Git Push code lên GitHub"]
    B3 --> B4["Bước 4: Cài Docker & Chạy BE trên VPS"]
    B4 --> B5["Bước 5: Deploy FE lên Vercel"]
    B5 --> B6["Bước 6: Điền GitHub Secrets (CI/CD)"]
```

---

## BƯỚC 1: TRỎ TÊN MIỀN (DNS) TẠI NHÀ CUNG CẤP DOMAIN

Đăng nhập vào trang quản lý tên miền của bạn (Tenten, Nhân Hòa, Matbao, Namecheap, hay Cloudflare...) và tạo **3 bản ghi DNS** sau:

| Loại (Type) | Tên (Host / Name) | Giá trị (Value / Points to) | TTL | Mục đích |
| :---: | :---: | :--- | :---: | :--- |
| **A** | `@` | `76.76.21.21` | Tự động / 300 | Trỏ tên miền chính (`yourdomain.com`) về máy chủ **Vercel** (Frontend). |
| **CNAME** | `www` | `cname.vercel-dns.com` | Tự động / 300 | Trỏ `www.yourdomain.com` về máy chủ **Vercel** (Frontend). |
| **A** | `api` | `IP_VPS_UBUNTU_CỦA_BẠN` | Tự động / 300 | Trỏ tên miền phụ (`api.yourdomain.com`) về **VPS Ubuntu** (Backend). |

> [!IMPORTANT]
> Nếu bạn dùng **Cloudflare**, hãy **TẮT đám mây màu cam (chuyển sang DNS Only - đám mây xám)** ở bản ghi `api` trong lúc cài chứng chỉ SSL ở Bước 4 để tránh xung đột cổng kết nối WebSocket.

---

## BƯỚC 2: ĐIỀN THÔNG TIN THẬT VÀO FILE `.env` CỦA BACKEND

Mở file [D:\EnterpriseTaskManagement\.env](file:///D:/EnterpriseTaskManagement/.env) đang mở sẵn trên máy của bạn và điền đầy đủ **13 thông tin** theo bảng hướng dẫn chi tiết dưới đây:

### Bảng hướng dẫn điền từng dòng trong file `.env`:

| Tên biến trong `.env` | Giá trị bạn cần điền | Cách lấy / Lưu ý |
| :--- | :--- | :--- |
| `POSTGRES_DB` | `EnterpriseTaskDb` | Giữ nguyên mặc định. |
| `POSTGRES_USER` | `etm_admin` | Giữ nguyên mặc định. |
| `POSTGRES_PASSWORD` | **Mật khẩu DB tự đặt** | Tự đặt mật khẩu mạnh (VD: `EtmPostgres@2026!`), không chứa dấu cách. |
| `JWT_SECRET_KEY` | **Chuỗi bí mật >= 64 ký tự** | Tự gõ 1 chuỗi ngẫu nhiên dài ít nhất 64 ký tự (VD: `EnterpriseTaskManagement_SuperSecretKey_Production_2026_AbcDef123456!`). |
| `BACKEND_BASE_URL` | `https://api.tenmiencuaban.com` | Thay `tenmiencuaban.com` bằng tên miền thật của bạn (không có dấu `/` ở cuối). |
| `FRONTEND_BASE_URL` | `https://tenmiencuaban.com` | Thay bằng tên miền chính của bạn (không có dấu `/` ở cuối). |
| `CORS_ORIGIN_0` | `https://tenmiencuaban.com` | Tên miền chính (để Backend cho phép gọi API). |
| `CORS_ORIGIN_1` | `https://www.tenmiencuaban.com` | Tên miền có `www`. |
| `CORS_ORIGIN_2` | `https://ten-app.vercel.app` | Link mặc định của Vercel cấp cho project của bạn (có thể cập nhật lại sau Bước 5). |
| `GEMINI_API_KEY` | `AIzaSy...` (hoặc `AQ...`) | Lấy từ [Google AI Studio](https://aistudio.google.com/) (có thể copy từ file `appsettings.Development.json` hiện tại của bạn). |
| `CLOUDINARY_CLOUD_NAME` | Tên Cloud của bạn | Trong `appsettings.Development.json` của bạn đang là: `duhi7od89`. |
| `CLOUDINARY_API_KEY` | API Key Cloudinary | Trong `appsettings.Development.json` của bạn đang là: `143754746351728`. |
| `CLOUDINARY_API_SECRET` | API Secret Cloudinary | Copy từ `appsettings.Development.json` của bạn. |
| `EMAIL_USERNAME` | `email_cua_ban@gmail.com` | Địa chỉ Gmail dùng để gửi thông báo hệ thống. |
| `EMAIL_PASSWORD` | **Mã 16 ký tự App Password** | Mật khẩu ứng dụng Google 16 ký tự (copy từ `appsettings.Development.json` của bạn). |
| `EMAIL_FROM_EMAIL` | `email_cua_ban@gmail.com` | Giống hệt `EMAIL_USERNAME`. |

> [!TIP]
> Bạn có thể mở file [appsettings.Development.json](file:///D:/EnterpriseTaskManagement/EnterpriseTaskManagement.API/appsettings.Development.json) trên máy để copy nhanh bộ key **Gemini, Cloudinary và Email App Password** đang chạy tốt sang file `.env`.

---

## BƯỚC 3: ĐẨY MÃ NGUỒN (PUSH) LÊN GITHUB

Sau khi lưu file `.env`, bạn đẩy code của cả **Backend** và **Frontend** lên GitHub. 
*(Yên tâm tuyệt đối: File `.env` và `appsettings.Development.json` đã bị `.gitignore` khóa chặt, **không bao giờ bị đẩy lên GitHub**).*

### 3.1. Đẩy Backend lên GitHub:
Mở Terminal tại `D:\EnterpriseTaskManagement` và chạy:
```powershell
git push origin main
```

### 3.2. Đẩy Frontend lên GitHub:
Mở Terminal tại `D:\FeManagement` và chạy:
```powershell
git push origin main
```

---

## BƯỚC 4: CÀI ĐẶT & KHỞI CHẠY BACKEND TRÊN VPS UBUNTU

Mở phần mềm Terminal (PowerShell, CMD, hoặc MobaXterm) trên máy tính và SSH vào VPS Ubuntu của bạn:

```bash
ssh root@IP_VPS_CUA_BAN
```

### 4.1. Cài đặt Docker, Docker Compose, Git, Nginx & Certbot (Chạy 1 lần duy nhất)
Copy toàn bộ khối lệnh dưới đây dán vào cửa sổ VPS Ubuntu:

```bash
sudo apt update && sudo apt upgrade -y
sudo apt install -y git curl nginx certbot python3-certbot-nginx docker.io docker-compose-v2
sudo systemctl enable docker
sudo systemctl start docker
sudo systemctl enable nginx
sudo systemctl start nginx
```

### 4.2. Mở tường lửa (Firewall) cho Web (Port 80, 443) và SSH (Port 22)
```bash
sudo ufw allow OpenSSH
sudo ufw allow 'Nginx Full'
sudo ufw --force enable
```

### 4.3. Clone mã nguồn Backend từ GitHub về VPS
```bash
sudo mkdir -p /var/www/enterprise-task
cd /var/www/enterprise-task
git clone https://github.com/TEN_TAI_KHOAN_GITHUB/TEN_REPO_BACKEND.git .
```
*(Lưu ý: Nếu repo GitHub của bạn để chế độ **Private**, GitHub sẽ hỏi Username và Password — ở mục Password bạn dán **Personal Access Token (PAT)** của GitHub vào).*

### 4.4. Tạo file `.env` trên VPS và dán nội dung bạn đã điền ở Bước 2 vào
Trên VPS, gõ lệnh:
```bash
nano /var/www/enterprise-task/.env
```
* Copy toàn bộ nội dung file `D:\EnterpriseTaskManagement\.env` (đã điền đầy đủ ở Bước 2 trên máy bạn) -> **Click chuột phải** vào màn hình VPS để dán.
* Bấm `Ctrl + O` -> bấm `Enter` để lưu -> bấm `Ctrl + X` để thoát.
* Khóa quyền bảo mật cho file `.env` (chỉ tài khoản chủ VPS mới đọc được):
```bash
chmod 600 /var/www/enterprise-task/.env
```

### 4.5. Khởi chạy Database & Backend bằng Docker Compose!
Gõ lệnh duy nhất sau:
```bash
cd /var/www/enterprise-task
docker compose up -d --build
```
**Hệ thống sẽ tự động làm hết mọi việc cho bạn:**
1. Tải PostgreSQL 16 kèm `pgvector` và khởi tạo Database `EnterpriseTaskDb`.
2. Biên dịch mã nguồn .NET 8 thành bản Release.
3. Khi Backend khởi động, nó tự động chạy `CREATE EXTENSION IF NOT EXISTS vector;` và `Database.Migrate()` để sinh toàn bộ các bảng, quyền hạn (Roles/Permissions) trong Database!

Kiểm tra xem 2 container đã `Up` (chạy) chưa và xem log:
```bash
docker compose ps
docker compose logs -f backend
```
*(Nếu thấy dòng chữ `Cơ sở dữ liệu đã sẵn sàng!` và `Now listening on: http://[::]:5000` là Backend đã chạy hoàn hảo! Bấm `Ctrl + C` để thoát màn hình xem log).*

### 4.6. Cấu hình Nginx Reverse Proxy & Cài HTTPS miễn phí cho `api.yourdomain.com`
1. Tạo file cấu hình Nginx cho API Backend trên VPS:
```bash
sudo nano /etc/nginx/sites-available/etm-api.conf
```
2. Dán nội dung sau vào (Nhớ thay **`api.yourdomain.com`** bằng tên miền API thật của bạn):
```nginx
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 80;
    server_name api.yourdomain.com;

    client_max_body_size 50M;

    # 1. Endpoint WebSocket cho SignalR (Chat, Notification, Kanban Realtime)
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

    # 2. Endpoint RESTful API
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
*(Bấm `Ctrl + O` -> `Enter` -> `Ctrl + X` để lưu).*

3. Kích hoạt cấu hình Nginx và tự động cài đặt chứng chỉ SSL HTTPS (Let's Encrypt):
```bash
sudo ln -s /etc/nginx/sites-available/etm-api.conf /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl reload nginx

# Lệnh cấp SSL HTTPS tự động (thay api.yourdomain.com bằng miền của bạn):
sudo certbot --nginx -d api.yourdomain.com
```
*(Khi Certbot hỏi email, bạn nhập email của bạn -> gõ `Y` để đồng ý -> Hoàn tất! Từ lúc này `https://api.yourdomain.com` đã có khóa xanh bảo mật HTTPS!)*

---

## BƯỚC 5: TRIỂN KHAI FRONTEND LÊN VERCEL & GẮN TÊN MIỀN CHÍNH

1. Truy cập [https://vercel.com](https://vercel.com) và đăng nhập bằng tài khoản **GitHub** của bạn.
2. Bấm **Add New...** -> **Project** -> Chọn kho chứa (Repository) **Frontend (`FeManagement`)** -> bấm **Import**.
3. Tại mục **Environment Variables (Biến môi trường)**, bạn điền **1 biến duy nhất**:
   * **Key (Name):** `VITE_API_BASE_URL`
   * **Value:** `https://api.yourdomain.com` *(Chính là tên miền Backend vừa cài ở Bước 4, không có dấu `/` ở cuối)*.
   * Bấm **Add**.
4. Bấm nút **Deploy** và chờ khoảng 30 giây để Vercel đóng gói giao diện.
5. **Gắn tên miền chính (`yourdomain.com`):**
   * Sau khi Deploy xong, vào mục **Settings** -> **Domains** của Project trên Vercel.
   * Nhập tên miền của bạn (ví dụ: `yourdomain.com`) -> bấm **Add**.
   * Vercel sẽ tự động nhận diện bản ghi DNS bạn đã trỏ ở Bước 1 và tự động cấp chứng chỉ SSL HTTPS miễn phí cho cả `yourdomain.com` và `www.yourdomain.com`.

---

## BƯỚC 6: CÀI ĐẶT TỰ ĐỘNG CẬP NHẬT CI/CD (GITHUB ACTIONS)

Để từ nay về sau, mỗi khi bạn sửa code Backend ở máy cá nhân và gõ `git push`, GitHub sẽ tự động SSH vào VPS để build lại Docker mà bạn không cần đăng nhập vào VPS nữa:

1. Truy cập vào **GitHub Repository của Backend (`EnterpriseTaskManagement`)** trên trình duyệt.
2. Vào mục **Settings** (trên thanh menu ngang) -> chọn **Secrets and variables** (menu bên trái) -> chọn **Actions**.
3. Bấm nút **New repository secret** và lần lượt tạo **4 biến bí mật** sau:

| Tên Secret (`Name`) | Giá trị cần điền (`Secret`) | Giải thích |
| :--- | :--- | :--- |
| `VPS_HOST` | `103.xxx.xxx.xxx` | Địa chỉ IP VPS Ubuntu của bạn. |
| `VPS_PORT` | `22` | Cổng SSH của VPS (mặc định là `22`). |
| `VPS_USER` | `root` | Tên tài khoản đăng nhập VPS (thường là `root` hoặc `ubuntu`). |
| `VPS_PASSWORD` | `Mật_khẩu_SSH_VPS` | Mật khẩu đăng nhập SSH vào VPS của bạn *(hoặc nếu dùng SSH Key thì đặt tên biến là `VPS_SSH_KEY`)*. |

> [!TIP]
> **Xong 100%!** Từ giây phút này:
> * Khi bạn sửa giao diện **Frontend** -> gõ `git push` -> **Vercel** tự động cập nhật giao diện mới trong 30 giây.
> * Khi bạn sửa nghiệp vụ **Backend** -> gõ `git push` -> **GitHub Actions** tự động SSH vào VPS, kéo code mới và cập nhật Docker container trong 1 phút.

---

## PHỤ LỤC: CÁC LỆNH QUẢN TRỊ NHANH TRÊN VPS (KHI CẦN KIỂM TRA)

Khi muốn kiểm tra sức khỏe hệ thống trên VPS Ubuntu, bạn chỉ cần chạy các lệnh sau tại thư mục `/var/www/enterprise-task`:

```bash
# 1. Xem trạng thái các container (Backend & Database)
docker compose ps

# 2. Xem nhật ký hoạt động (Log) trực tiếp của Backend
docker compose logs -f backend

# 3. Xem nhật ký hoạt động của PostgreSQL Database
docker compose logs -f db

# 4. Khi bạn có thay đổi nội dung trong file .env trên VPS, chạy lệnh này để áp dụng:
docker compose up -d

# 5. Khởi động lại toàn bộ Backend & Database
docker compose restart

# 6. Sao lưu (Backup) toàn bộ cơ sở dữ liệu ra file .sql trên VPS:
docker exec -t etm_postgres_db pg_dump -U etm_admin EnterpriseTaskDb > backup_$(date +%F).sql
```
