# Hướng dẫn cấu hình và triển khai

Tài liệu này hướng dẫn chạy backend MH Work bằng Docker Compose ở máy local và triển khai backend lên VPS Ubuntu. Frontend nằm trong repository riêng `FeManagement`; workflow deploy hiện tại chỉ build, kiểm thử và triển khai backend.

## `.env.example` và `.env` khác nhau thế nào?

- `.env.example` là **file mẫu được đưa lên Git**. Các giá trị bí mật được để trống để người triển khai tự điền.
- Docker Compose **không tự đọc `.env.example`**. Compose tự đọc file tên `.env` ở thư mục gốc repository để thay các biến `${...}` trong `docker-compose.yml`.
- Hãy sao chép mẫu thành `.env`, rồi điền giá trị thật. `.env` đã được `.gitignore` bỏ qua; không commit hoặc gửi file này lên GitHub.
- ASP.NET Core khi chạy trực tiếp bằng `dotnet run` **không tự nạp file `.env`**. Khi đó, cấu hình lấy từ `appsettings.json`, `appsettings.Development.json`, User Secrets hoặc biến môi trường của hệ điều hành.
- Với Docker Compose, các biến được khai báo rõ trong `docker-compose.yml` sẽ được truyền vào container backend. Biến có hai dấu gạch dưới, ví dụ `JwtOptions__SecretKey`, là cách .NET ánh xạ thành cấu hình lồng nhau `JwtOptions:SecretKey`.

Tạo file `.env` từ thư mục gốc repository:

```powershell
Copy-Item .env.example .env
```

Trên Ubuntu:

```bash
cp .env.example .env
chmod 600 .env
```

Mở `.env` vừa tạo để nhập giá trị. Không điền secrets vào `.env.example`.

## Các biến cần điền

| Nhóm | Cách sử dụng |
|---|---|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Tạo tài khoản/database PostgreSQL cho ứng dụng. Mật khẩu database là bắt buộc. |
| `JWT_SECRET_KEY` | Khóa ký token, tối thiểu 32 ký tự; tạo khóa ngẫu nhiên riêng cho từng môi trường. |
| `SEED_ADMIN_USERNAME`, `SEED_ADMIN_EMAIL`, `SEED_ADMIN_PASSWORD` | Thông tin tài khoản quản trị khởi tạo. Đặt mật khẩu mạnh và đổi thông tin mẫu trước khi đưa lên VPS. |
| `BACKEND_BASE_URL`, `FRONTEND_BASE_URL` | URL public của API và frontend. Local dùng URL localhost; VPS dùng domain HTTPS thực tế. |
| `CORS_ORIGIN_0..2` | Các origin frontend được phép gọi API, gồm scheme và domain, không kèm path. Local thường là `http://localhost:5173`. |
| `GEMINI_API_KEY` | API key Google AI Studio cho các tính năng AI. Để trống nếu không sử dụng AI. |
| `CLOUDINARY_CLOUD_NAME`, `CLOUDINARY_API_KEY`, `CLOUDINARY_API_SECRET` | Thông tin Cloudinary để lưu ảnh/tệp. Để trống nếu không cấu hình dịch vụ này. |
| `EMAIL_HOST`, `EMAIL_PORT`, `EMAIL_ENABLE_SSL`, `EMAIL_FROM_NAME`, `EMAIL_USERNAME`, `EMAIL_PASSWORD`, `EMAIL_FROM_EMAIL` | Cấu hình máy chủ SMTP gửi email (mặc định `smtp.gmail.com:587`). Tài khoản, mật khẩu (với Gmail dùng App Password) và địa chỉ From để trống trong mẫu, chỉ nhập vào `.env` khi deploy. |
| `SECURITY_ALLOW_SELF_REGISTRATION` | `false` khóa tự đăng ký; `true` cho phép đăng ký công khai. Nên để `false` cho hệ thống nội bộ. |
| `RATE_LIMITING_AI_PERMIT_LIMIT`, `RATE_LIMITING_AI_WINDOW_SECONDS` | Giới hạn số yêu cầu AI trên mỗi người dùng và khoảng thời gian tính bằng giây. |
| `JWT_EXPIRATION_MINUTES`, `JWT_REFRESH_DAYS` | Thời hạn access token và refresh token. Có thể giữ giá trị mẫu nếu chính sách hệ thống phù hợp. |

Một số tích hợp như Gemini, Cloudinary và SMTP chỉ cần điền khi bật chức năng tương ứng. Không dùng chung mật khẩu hoặc khóa giữa local, staging và production.

## Chạy backend local bằng Docker Compose

Cần cài Docker Desktop (Windows/macOS) hoặc Docker Engine cùng Docker Compose plugin (Linux).

1. Tạo `.env` theo hướng dẫn trên.
2. Điền tối thiểu `POSTGRES_PASSWORD`, `JWT_SECRET_KEY` và `SEED_ADMIN_PASSWORD`. Để các URL trong email và CORS trỏ đúng về máy local, đặt `BACKEND_BASE_URL=http://localhost:5000`, `FRONTEND_BASE_URL=http://localhost:5173` và `CORS_ORIGIN_0=http://localhost:5173`. Điền các key dịch vụ nếu muốn thử tích hợp tương ứng.
3. Từ thư mục gốc backend, chạy:

   ```bash
   docker compose up -d --build
   ```

4. Kiểm tra trạng thái và endpoint health:

   ```bash
   docker compose ps
   curl http://localhost:5000/health
   ```

   Trên Windows PowerShell có thể dùng `Invoke-RestMethod http://localhost:5000/health`.

5. Xem log nếu cần:

   ```bash
   docker compose logs -f backend
   docker compose logs -f db
   ```

Compose chạy backend ở `Production` mode, API tại `http://localhost:5000` và PostgreSQL tại `localhost:5432`. Hai cổng được bind vào loopback, không mở trực tiếp ra mạng ngoài. Swagger chỉ được cấu hình cho môi trường Development; không nên kỳ vọng giao diện Swagger sẽ hiện khi chạy bằng Compose này.

Frontend là repository riêng. Khi chạy Vite local, cấu hình API URL là `http://localhost:5000`; mã frontend hiện đã dùng địa chỉ này làm mặc định nếu không đặt `VITE_API_BASE_URL`.

### Nếu chạy backend trực tiếp bằng `dotnet run`

`dotnet run` dùng profile Development trong `EnterpriseTaskManagement.API/Properties/launchSettings.json`, nhưng không đọc `.env` ở thư mục gốc. Hãy đặt cấu hình local bằng User Secrets, `appsettings.Development.json` (file local, không commit) hoặc biến môi trường. Database connection khi chạy API ngoài container phải trỏ tới `localhost`, không phải hostname nội bộ Compose là `db`.

Ví dụ cấu hình .NET tương ứng với các biến Compose:

- `ConnectionStrings__DefaultConnection` → `ConnectionStrings:DefaultConnection`
- `JwtOptions__SecretKey` → `JwtOptions:SecretKey`
- `Security__AllowSelfRegistration` → `Security:AllowSelfRegistration`
- `AI__Gemini__ApiKey` → `AI:Gemini:ApiKey`

## Chuẩn bị VPS Ubuntu

Trước khi deploy, cần có VPS Ubuntu, domain đã trỏ DNS đến VPS, Docker/Compose, Git, Nginx và chứng chỉ TLS. Chỉ mở các cổng cần thiết: SSH (`22` hoặc cổng bạn cấu hình), HTTP (`80`) và HTTPS (`443`). Không mở PostgreSQL (`5432`) ra Internet.

### Khởi tạo lần đầu

1. Tạo thư mục `/var/www/enterprise-task` và clone repository backend vào đó bằng phương thức xác thực Git phù hợp với repository của bạn. Workflow GitHub Actions yêu cầu thư mục này đã có repository và remote `origin` trỏ đúng repository/nhánh `main`.
2. Tạo `.env` ngay trên VPS:

   ```bash
   cd /var/www/enterprise-task
   cp .env.example .env
   nano .env
   chmod 600 .env
   ```

3. Điền secrets production mới, không sao chép secrets local. Cấu hình URL, ví dụ `BACKEND_BASE_URL=https://api.example.com`, `FRONTEND_BASE_URL=https://example.com`, và origin frontend tương ứng trong `CORS_ORIGIN_0`. Thay domain ví dụ bằng domain thật.
4. Khởi chạy và kiểm tra backend:

   ```bash
   docker compose up -d --build
   docker compose ps
   curl --fail http://127.0.0.1:5000/health
   ```

   Compose tạo volume `postgres_data` để lưu database và mount `./logs` để lưu log backend.
5. Cấp chứng chỉ TLS (Let's Encrypt) và cấu hình Nginx:
   - **Lưu ý quan trọng khi cài VPS lần đầu:** File mẫu [deploy/nginx-production.conf](./deploy/nginx-production.conf) đã khai báo sẵn đường dẫn `/etc/letsencrypt/live/...`. Nếu nạp ngay file này khi chưa xin chứng chỉ, lệnh `sudo nginx -t` sẽ báo lỗi không tìm thấy file `.pem`.
   - Quy trình chuẩn không lỗi trên Ubuntu mới:
     1. Đảm bảo DNS của `example.com` và `api.example.com` đã trỏ về IP của VPS, và cổng `80`/`443` đã mở.
     2. Cài Certbot (`sudo apt install -y nginx certbot python3-certbot-nginx`) và xin chứng chỉ trước (ví dụ dùng chế độ standalone khi Nginx tạm dừng, hoặc tạo block HTTP cổng 80 tối giản rồi chạy `sudo certbot --nginx -d example.com -d www.example.com -d api.example.com`).
     3. Sau khi thư mục `/etc/letsencrypt/live/...` đã được tạo, sao chép [deploy/nginx-production.conf](./deploy/nginx-production.conf) vào `/etc/nginx/sites-available/mh-work.conf`, thay `yourdomain.com` / `api.yourdomain.com` bằng domain thật và kiểm tra đường dẫn thư mục frontend `dist` (mặc định `/var/www/etm-frontend/dist`; backend được proxy tới `127.0.0.1:5000`, bao gồm WebSocket dưới `/hubs/`).
     4. Tạo symlink sang `/etc/nginx/sites-enabled/`, kiểm tra cấu hình rồi nạp lại Nginx:

   ```bash
   sudo ln -sf /etc/nginx/sites-available/mh-work.conf /etc/nginx/sites-enabled/mh-work.conf
   sudo nginx -t
   sudo systemctl reload nginx
   ```

Frontend không được build hoặc tải lên bởi workflow backend này. Hãy build repository `FeManagement` riêng. Ví dụ trong PowerShell, đặt API URL **trước khi build** vì Vite đóng giá trị này vào bundle:

```powershell
cd D:\FeManagement
npm ci
$env:VITE_API_BASE_URL = "https://api.example.com"
npm run build
```

Sau đó chuyển nội dung thư mục `dist` lên `/var/www/etm-frontend/dist` (hoặc cập nhật đường dẫn `root` trong Nginx cho khớp). `.env` của backend không cấu hình frontend.

### Tự động cập nhật qua GitHub Actions

Workflow [`.github/workflows/deploy-backend.yml`](./.github/workflows/deploy-backend.yml) chạy khi có push lên nhánh `main`. Nó restore, build và chạy test (loại các test cần PostgreSQL live), sau đó SSH vào VPS, `git pull origin main`, chạy `docker compose up -d --build` và kiểm tra `/health`.

Thêm các GitHub Actions Secrets sau trong repository:

| Secret | Nội dung |
|---|---|
| `VPS_HOST` | IP hoặc hostname VPS |
| `VPS_USER` | Tài khoản SSH có quyền chạy Docker và truy cập thư mục deploy |
| `VPS_SSH_KEY` | Private SSH key của tài khoản deploy |
| `VPS_SSH_PASSPHRASE` | Passphrase của key nếu key có đặt; để trống nếu không có |
| `VPS_PORT` | Cổng SSH; workflow mặc định dùng `22` nếu không đặt |

`.env` production phải được tạo và giữ riêng trên VPS. Không đưa nội dung `.env` vào GitHub Actions Secrets trừ khi sau này chủ động thay đổi cách triển khai. GitHub Actions hiện dùng Secrets để kết nối SSH; ứng dụng đọc cấu hình runtime từ `.env` trên VPS.

## Thao tác thường dùng và lưu ý dữ liệu

```bash
docker compose ps
docker compose logs --tail=100 backend
docker compose up -d --build
```

`docker compose down` dừng container nhưng giữ volume database. **Không chạy `docker compose down -v` nếu chưa chủ động muốn xóa dữ liệu PostgreSQL.** Thay đổi biến môi trường trong `.env` cần tạo lại container bằng `docker compose up -d`; riêng đổi `POSTGRES_PASSWORD` trong `.env` không tự đổi mật khẩu của database đã khởi tạo trong volume.

Để xem thêm hướng dẫn nhập dữ liệu mẫu 5 thành viên ban đầu và script sao lưu / khôi phục PostgreSQL định kỳ, tham khảo [docs/DEPLOYMENT_AND_BACKUP_GUIDE.md](./docs/DEPLOYMENT_AND_BACKUP_GUIDE.md).
