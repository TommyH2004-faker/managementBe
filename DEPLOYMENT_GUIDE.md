# Hướng Dẫn Cấu Hình & Triển Khai MH Work Lên Server Thật (A → Z)

Tài liệu này tổng hợp **đầy đủ mọi thông tin bạn cần tự điền** và **các bước thao tác theo đúng thứ tự** để đưa toàn bộ hệ thống **MH Work** (Backend `.NET 10 + PostgreSQL pgvector + SignalR` và Frontend `React + TypeScript`) lên Internet chạy thật, kèm tự động hóa CI/CD qua GitHub Actions.

---

## 1. Tổng quan kiến trúc khi lên Server thật

- **Backend + Database (chạy trên 1 VPS Ubuntu bằng Docker Compose):**
  - Container `db` (`pgvector/pgvector:pg16`): cổng `127.0.0.1:5432` (khóa nội bộ, không mở ra Internet).
  - Container `backend` (`.NET 10 API + SignalR`): cổng `127.0.0.1:5000` (khóa nội bộ, tự động chạy EF Core Migrations & tạo tài khoản `SUPER_ADMIN` lần đầu).
  - **Nginx + Certbot (HTTPS):** đứng ngoài cổng `80`/`443`, trỏ `https://api.yourdomain.com` (bao gồm cả WebSocket `/hubs/`) vào `127.0.0.1:5000`.
- **Frontend (`FeManagement` — chọn 1 trong 2 cách):**
  - **Cách A (Nhanh & miễn phí — khuyên dùng):** Đẩy repo `FeManagement` lên **Vercel**, trỏ vào `https://api.yourdomain.com`.
  - **Cách B (Gom chung 1 VPS):** Build ra thư mục `dist/` rồi đặt tại `/var/www/etm-frontend/dist` trên cùng VPS để Nginx phục vụ tại `https://yourdomain.com`.

---

## 2. Danh sách TẤT CẢ thông tin bạn cần chuẩn bị & điền

> **Nguyên tắc bảo mật:** Không bao giờ điền mật khẩu hay API key thật vào `.env.example` hoặc `appsettings.json` (vì 2 file đó đẩy lên GitHub). Chỉ điền vào file **`.env` nằm trực tiếp trên VPS** (đã được `.gitignore` chặn).

### 2.1. Nhóm BẮT BUỘC trong file `.env` của Backend (thiếu là container không chạy)

| Tên biến trong `.env` | Điền gì vào đây? | Ví dụ mẫu (thay bằng giá trị thật của bạn) |
|---|---|---|
| `POSTGRES_DB` | Tên database PostgreSQL tự tạo | `EnterpriseTaskDb` |
| `POSTGRES_USER` | Tên user kết nối DB nội bộ | `etm_admin` |
| `POSTGRES_PASSWORD` | Mật khẩu DB mạnh, không chứa ký tự khoảng trắng | `MatKhauDbRatManh_2026!` |
| `JWT_SECRET_KEY` | Chuỗi bí mật ký JWT **tối thiểu 32 ký tự** *(trên Ubuntu gõ `openssl rand -base64 48` để sinh ngẫu nhiên)* | `8fK9mP2vQ7xL4nR1tY6wZ3cB5vN8mK2jH9gF4dS7aQ1=` |
| `SEED_ADMIN_USERNAME` | Tên đăng nhập tài khoản quản trị tối cao tạo lần đầu | `admin` |
| `SEED_ADMIN_EMAIL` | Email của tài khoản quản trị tối cao | `admin@yourdomain.com` |
| `SEED_ADMIN_PASSWORD` | Mật khẩu đăng nhập Admin lần đầu *(đặt mạnh)* | `Admin@MHWork2026!` |
| `BACKEND_BASE_URL` | Địa chỉ HTTPS công khai của Backend API (không có dấu `/` cuối) | `https://api.yourdomain.com` |
| `FRONTEND_BASE_URL` | Địa chỉ HTTPS công khai của giao diện Web (dùng tạo link trong email kích hoạt/quên mật khẩu) | `https://yourdomain.com` *(hoặc `https://mh-work.vercel.app`)* |
| `CORS_ORIGIN_0` | Origin của Frontend được phép gọi API + SignalR (chỉ `https://domain`, không có `/` cuối) | `https://yourdomain.com` *(hoặc `https://mh-work.vercel.app`)* |
| `CORS_ORIGIN_1` | Origin phụ (nếu có dùng thêm `www`, không dùng thì để trống) | `https://www.yourdomain.com` |

### 2.2. Nhóm API Key dịch vụ ngoài trong `.env` của Backend (điền để bật AI, Upload ảnh & Gửi mail)

| Tên biến trong `.env` | Đây là API gì & Lấy ở đâu? | Ghi chú khi chưa điền |
|---|---|---|
| `GEMINI_API_KEY` | **Google Gemini AI Key** — dùng cho Chatbot RAG và 4 công cụ AI trợ lý. Vào [Google AI Studio](https://aistudio.google.com/app/apikey) → **Create API key**. | Để trống thì web vẫn chạy bình thường, chỉ các nút AI báo chưa cấu hình. |
| `CLOUDINARY_CLOUD_NAME`<br>`CLOUDINARY_API_KEY`<br>`CLOUDINARY_API_SECRET` | **Cloudinary Storage** — lưu ảnh đại diện & tệp đính kèm công việc trên đám mây. Vào [Cloudinary Console](https://console.cloudinary.com/) → mục **Dashboard / API Keys** lấy đủ 3 thông số. | Nên điền khi lên VPS để tệp đính kèm không tốn ổ cứng VPS. |
| `EMAIL_HOST`<br>`EMAIL_PORT`<br>`EMAIL_ENABLE_SSL` | Máy chủ SMTP gửi thư. Mặc định giữ nguyên cho Gmail: `smtp.gmail.com`, `587`, `true`. | Giữ mặc định. |
| `EMAIL_USERNAME`<br>`EMAIL_FROM_EMAIL` | Địa chỉ Gmail dùng để gửi thông báo tài khoản mới, xác thực email và quên mật khẩu. | Điền cùng 1 địa chỉ Gmail của bạn (ví dụ `mhwork.notify@gmail.com`). |
| `EMAIL_PASSWORD` | **Gmail App Password (Mật khẩu ứng dụng 16 ký tự)** — **KHÔNG** phải mật khẩu đăng nhập Gmail thường. Vào **Google Account → Bảo mật → Bật Xác minh 2 bước → Mật khẩu ứng dụng (App Passwords)** để tạo mã 16 ký tự. | Bắt buộc phải là App Password thì Gmail mới cho gửi. |
| `EMAIL_FROM_NAME` | Tên người gửi hiển thị trong hộp thư người nhận. | Mặc định: `MH Work` |

### 2.3. Nhóm công tắc nghiệp vụ & giới hạn tần suất (có sẵn mặc định hợp lý)

| Tên biến trong `.env` | Ý nghĩa | Giá trị khuyên dùng |
|---|---|---|
| `SECURITY_ALLOW_SELF_REGISTRATION` | `false` = khóa tự đăng ký (chỉ Admin tạo nhân sự); `true` = hiện nút Đăng ký tự do ngoài trang Login. | `false` cho doanh nghiệp thật; đổi thành `true` nếu muốn người xem CV tự đăng ký trải nghiệm. |
| `RATE_LIMITING_AI_PERMIT_LIMIT`<br>`RATE_LIMITING_AI_WINDOW_SECONDS` | Giới hạn mỗi người dùng gọi tối đa bao nhiêu câu AI trong bao nhiêu giây (chống spam tốn token). | `15` câu trong `60` giây |
| `JWT_EXPIRATION_MINUTES`<br>`JWT_REFRESH_DAYS` | Thời hạn sống của Access Token (phút) và Refresh Token (ngày). | `60` phút và `7` ngày |

### 2.4. Biến môi trường phía Frontend (`FeManagement`)

Frontend chỉ có **1 biến duy nhất**:
- **`VITE_API_BASE_URL`**: đặt bằng `https://api.yourdomain.com` (không có `/api/v1` ở đuôi, không có `/` cuối).

---

## 3. Quy trình triển khai từng bước lên VPS Ubuntu

### Bước 1: Chuẩn bị VPS & Trỏ tên miền (DNS)
1. Thuê 1 VPS Ubuntu 22.04 / 24.04 (khuyến nghị tối thiểu **2 vCPU, 2–4 GB RAM**).
2. Vào trang quản lý tên miền (Cloudflare / Nhân Hòa / Mắt Bão...), tạo bản ghi DNS kiểu `A` trỏ về IP của VPS:
   - `api.yourdomain.com` → `IP_VPS` *(bắt buộc cho Backend API)*
   - `yourdomain.com` và `www.yourdomain.com` → `IP_VPS` *(nếu đặt cả Frontend trên VPS; nếu đặt Frontend trên Vercel thì trỏ theo hướng dẫn Vercel)*.
   - *Lưu ý nếu dùng Cloudflare:* Tắt đám mây vàng sang xám (**DNS only**) trong lúc xin chứng chỉ Certbot lần đầu, hoặc bật SSL mode **Full (Strict)** sau khi đã có chứng chỉ.
3. SSH vào VPS, cài Docker Engine + Compose + Git + Nginx + Certbot:
   ```bash
   sudo apt update && sudo apt upgrade -y
   sudo apt install -y ca-certificates curl gnupg git nginx certbot python3-certbot-nginx ufw

   # Cài Docker chính thức
   curl -fsSL https://get.docker.com | sudo sh
   sudo usermod -aG docker $USER

   # Mở tường lửa đúng 3 cổng: SSH, HTTP, HTTPS (KHÔNG mở 5432 hay 5000)
   sudo ufw allow OpenSSH
   sudo ufw allow 'Nginx Full'
   sudo ufw --force enable
   ```
   *(Đăng xuất SSH rồi đăng nhập lại 1 lần để quyền nhóm `docker` có hiệu lực).*

---

### Bước 2: Clone Backend, điền `.env` và chạy Docker Compose
> Đường dẫn `/var/www/enterprise-task` khớp sẵn với file CI/CD [`.github/workflows/deploy-backend.yml`](./.github/workflows/deploy-backend.yml).

```bash
sudo mkdir -p /var/www/enterprise-task
sudo chown -R $USER:$USER /var/www/enterprise-task
cd /var/www/enterprise-task

# Clone repo Backend (nhánh main)
git clone <LINK_GITHUB_REPO_BACKEND_CUA_BAN> .

# Tạo file .env từ file mẫu và khóa quyền đọc chỉ cho chủ sở hữu
cp .env.example .env
chmod 600 .env
nano .env
```
- Điền đầy đủ các biến ở **Mục 2** vào `nano .env`, bấm `Ctrl+O` → `Enter` để lưu và `Ctrl+X` để thoát.
- Khởi chạy PostgreSQL (`pgvector`) + Backend API:
```bash
docker compose up -d --build

# Kiểm tra cả 2 container đều "Up (healthy)"
docker compose ps

# Kiểm tra API kết nối PostgreSQL thành công (trả về Healthy)
curl --fail http://127.0.0.1:5000/health
```
*(Nếu cần xem chi tiết quá trình tự chạy Migration & tạo tài khoản Admin ban đầu: `docker compose logs -f backend`).*

---

### Bước 3: Cấp SSL miễn phí (HTTPS) & Cấu hình Nginx Reverse Proxy
> **Lưu ý quan trọng:** File mẫu [deploy/nginx-production.conf](./deploy/nginx-production.conf) đã trỏ sẵn tới `/etc/letsencrypt/live/...`. Bạn phải chạy Certbot lấy chứng chỉ **trước** rồi mới nạp file cấu hình đó để `nginx -t` không báo thiếu file `.pem`.

1. **Xin chứng chỉ SSL bằng Certbot:**
   ```bash
   sudo systemctl stop nginx
   # Nếu chỉ đặt Backend trên VPS (Frontend đặt trên Vercel):
   sudo certbot certonly --standalone -d api.yourdomain.com

   # (Hoặc nếu đặt CẢ Frontend + Backend trên cùng VPS):
   # sudo certbot certonly --standalone -d yourdomain.com -d www.yourdomain.com -d api.yourdomain.com
   sudo systemctl start nginx
   ```
2. **Kích hoạt cấu hình Nginx cho Backend (+ SignalR WebSocket `/hubs/`):**
   ```bash
   sudo cp /var/www/enterprise-task/deploy/nginx-production.conf /etc/nginx/sites-available/mh-work.conf
   sudo nano /etc/nginx/sites-available/mh-work.conf
   ```
   - Trong file này, thay `api.yourdomain.com` (và `yourdomain.com` nếu dùng chung VPS) bằng tên miền thật của bạn. *(Nếu Frontend để trên Vercel thì xóa khối `server` số 1 của `yourdomain.com`, chỉ giữ khối `server` số 2 của `api.yourdomain.com`).*
   - Bật site và reload Nginx:
   ```bash
   sudo rm -f /etc/nginx/sites-enabled/default
   sudo ln -sf /etc/nginx/sites-available/mh-work.conf /etc/nginx/sites-enabled/mh-work.conf
   sudo nginx -t
   sudo systemctl reload nginx
   ```
   - Mở trình duyệt truy cập `https://api.yourdomain.com/health` → thấy phản hồi xanh là Backend đã lên HTTPS thành công!

---

### Bước 4: Triển khai Frontend (`FeManagement`)

#### Cách A: Deploy Frontend lên Vercel (Nhanh nhất, tự động cập nhật khi push)
1. Trong repo `FeManagement`, mở file `vercel.json`: thay `https://api.yourdomain.com` và `wss://api.yourdomain.com` trong header `Content-Security-Policy-Report-Only` thành domain API thật của bạn, rồi commit & push lên GitHub.
2. Vào [Vercel](https://vercel.com/) → **Add New Project** → chọn repo `FeManagement`.
3. Ở mục **Environment Variables**, thêm đúng 1 biến:
   - Name: `VITE_API_BASE_URL`
   - Value: `https://api.yourdomain.com`
4. Bấm **Deploy**. Sau khi Vercel cấp link (ví dụ `https://mh-work.vercel.app`), quay lại file `.env` trên VPS đảm bảo:
   ```env
   FRONTEND_BASE_URL=https://mh-work.vercel.app
   CORS_ORIGIN_0=https://mh-work.vercel.app
   ```
   rồi chạy `docker compose up -d` trong `/var/www/enterprise-task` để áp dụng CORS.

#### Cách B: Đặt Frontend trên cùng VPS Ubuntu với Nginx
1. Ở máy cá nhân, build bản production với domain API thật:
   ```powershell
   cd D:\FeManagement
   npm ci
   $env:VITE_API_BASE_URL = "https://api.yourdomain.com"
   npm run build
   ```
2. Tạo thư mục `/var/www/etm-frontend/dist` trên VPS và tải toàn bộ ruột thư mục `D:\FeManagement\dist\*` lên đó (bằng `scp` hoặc FileZilla/WinSCP):
   ```powershell
   scp -r D:\FeManagement\dist\* user@IP_VPS:/var/www/etm-frontend/dist/
   ```

---

## 4. Cài đặt tự động Deploy CI/CD (GitHub Actions)

Để mỗi khi bạn sửa code Backend ở máy nhà và `git push origin main`, GitHub tự động chạy bộ test, SSH vào VPS cập nhật container và kiểm tra `/health`:

Vào GitHub repository của Backend → **Settings → Secrets and variables → Actions → New repository secret**, điền 5 khóa sau:

| Tên Secret trên GitHub | Điền giá trị gì? |
|---|---|
| `VPS_HOST` | Địa chỉ IP của VPS (ví dụ `103.xxx.xxx.xxx`) |
| `VPS_USER` | Tên user SSH trên VPS (ví dụ `ubuntu` hoặc `root`) |
| `VPS_SSH_KEY` | Toàn bộ nội dung **Private SSH Key** (`-----BEGIN OPENSSH PRIVATE KEY----- ...`) mà tương ứng Public Key đã nằm trong `~/.ssh/authorized_keys` trên VPS |
| `VPS_SSH_PASSPHRASE` | Mật khẩu bảo vệ SSH key (để trống nếu lúc `ssh-keygen` không đặt passphrase) |
| `VPS_PORT` | Cổng SSH của VPS (thường là `22`) |

---

## 5. Kiểm tra nghiệm thu sau khi lên sóng & Sao lưu dữ liệu

### 5.1. Checklist bấm thử 5 phút ngay sau khi deploy
1. Mở trang Web, đăng nhập bằng tài khoản `SEED_ADMIN_USERNAME` / `SEED_ADMIN_PASSWORD` vừa đặt trong `.env`.
2. Tạo Phòng ban → Chức vụ → Thêm 1 Nhân viên mới (hoặc import file CSV mẫu 5 thành viên) → kiểm tra email gửi về hộp thư thật.
3. Tạo 1 Dự án → Tạo công việc → Kéo thả Kanban → Mở 2 tab trình duyệt kiểm tra đồng bộ **SignalR realtime** và kiểm tra giữ bản nháp khi sửa trùng **`409 Conflict`**.
4. Bấm thử **Chatbot AI** / **AI Tạo việc nhanh** và tải lên 1 tệp đính kèm (kiểm tra Gemini + Cloudinary).

### 5.2. Lệnh quản lý & Sao lưu Database định kỳ
- **Trên VPS Ubuntu (Docker):**
  ```bash
  # Sao lưu toàn bộ database PostgreSQL ra file nén .dump
  docker exec etm_postgres_db pg_dump -U etm_admin -Fc EnterpriseTaskDb > ~/backup_mhwork_$(date +%Y%m%d_%H%M).dump

  # Xem 100 dòng log gần nhất của Backend (hoặc xem file trong /var/www/enterprise-task/logs/)
  docker compose logs --tail=100 backend
  ```
  > **Cảnh báo an toàn:** Lệnh `docker compose down` chỉ tắt container và **giữ nguyên dữ liệu**. Tuyệt đối **KHÔNG** gõ `docker compose down -v` trên VPS thật vì cờ `-v` sẽ xóa sạch volume chứa toàn bộ dữ liệu PostgreSQL!

- **Trên máy Windows / Server chạy PostgreSQL trực tiếp:**
  - Sao lưu DB + thư mục đính kèm: chạy [scripts/backup-system.ps1](./scripts/backup-system.ps1).
  - Khôi phục từ bản sao lưu: chạy [scripts/restore-system.ps1](./scripts/restore-system.ps1).
