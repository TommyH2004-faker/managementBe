# Hướng Dẫn Cấu Hình Backup 3-2-1 & Giám Sát Hệ Thống (Grafana Cloud + Telegram)

Tài liệu này liệt kê **tất cả các key cần đăng ký và điền** sau khi bạn deploy bản cập nhật Backup & Monitoring lên VPS Ubuntu (`/opt/etm/.env`) và Vercel.

> **Lưu ý:** Tất cả biến dưới đây đều là **tùy chọn** — nếu chưa điền biến nào, hệ thống vẫn chạy bình thường, phần đó tự động tắt an toàn.

---

## Phần 1 — Danh sách đầy đủ các Key cần đăng ký & điền vào `/opt/etm/.env` trên VPS

Mở file `/opt/etm/.env` trên VPS (`nano /opt/etm/.env`) và thêm khối sau vào cuối file (thay các giá trị mẫu bằng khóa thật của bạn):

```env
# =====================================================================
# 1. BACKUP TỰ ĐỘNG HÀNG ĐÊM (02:00 SÁNG) & MÃ HÓA AES-256
# =====================================================================
# Mật khẩu riêng để mã hóa file backup trước khi đẩy lên Cloud (tự đặt ≥ 20 ký tự, LƯU RIÊNG VÀO BITWARDEN/1PASSWORD!)
BACKUP_PASSPHRASE=THAY_BANG_MAT_KHAU_MA_HOA_BACKUP_MANH

# Đích lưu trữ rclone (tạo ở Phần 2 bên dưới). Ví dụ:
# - Dùng Backblaze B2: b2:mhwork-backups/etm
# - Dùng Cloudflare R2: r2:mhwork-backups/etm
BACKUP_RCLONE_DEST=b2:mhwork-backups/etm

# Số ngày giữ bản backup trên Cloud (mặc định 30) và trên VPS (mặc định 3)
CLOUD_RETENTION_DAYS=30
LOCAL_DAILY_KEEP=3
# Bật true để báo Telegram mỗi sáng 02:00 khi backup xong; đặt false nếu chỉ muốn báo khi LỖI
BACKUP_NOTIFY_ON_SUCCESS=true

# =====================================================================
# 2. CẢNH BÁO TELEGRAM BOT (DÙNG CHUNG CHO BACKUP + GRAFANA + UPTIME)
# =====================================================================
TELEGRAM_BOT_TOKEN=THAY_BANG_TOKEN_TU_BOTFATHER
TELEGRAM_CHAT_ID=THAY_BANG_CHAT_ID_CUA_BAN

# =====================================================================
# 3. GIÁM SÁT HỆ THỐNG OPENTELEMETRY -> GRAFANA CLOUD FREE (OTLP)
# =====================================================================
OTEL_SERVICE_NAME=mh-work-backend
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
# Lấy từ Grafana Cloud -> Connections -> OpenTelemetry -> OTLP Endpoint
OTEL_EXPORTER_OTLP_ENDPOINT=https://otlp-gateway-prod-ap-southeast-1.grafana.net/otlp
# Lấy từ Grafana Cloud (dạng: Authorization=Basic <BASE64_INSTANCEID_COLON_TOKEN>)
OTEL_EXPORTER_OTLP_HEADERS=Authorization=Basic THAY_BANG_BASE64_TU_GRAFANA_CLOUD
```

**Trên Vercel (Frontend — tùy chọn, để hiện nút "Mở Grafana Cloud" trong trang `/system-monitor`):**
- Thêm biến môi trường:
  - `VITE_GRAFANA_URL` = `https://<ten-stack-cua-ban>.grafana.net`

---

## Phần 2 — Hướng dẫn đăng ký & lấy từng loại Key (Mất ~10 phút)

### 2.1. Tạo Telegram Bot nhận cảnh báo (1 phút)
1. Mở Telegram, tìm **`@BotFather`** → gửi `/newbot` → đặt tên bot (vd: `MH Work Monitor`) → nhận **`TELEGRAM_BOT_TOKEN`**.
2. Bấm vào link bot vừa tạo và bấm **Start** (gửi 1 tin nhắn bất kỳ như `hi`).
3. Mở trình duyệt truy cập: `https://api.telegram.org/bot<TELEGRAM_BOT_TOKEN>/getUpdates` → tìm `"chat":{"id": 123456789}` → đó là **`TELEGRAM_CHAT_ID`**.

### 2.2. Tạo kho Backup ngoài VPS bằng Backblaze B2 (Miễn phí 10 GB, không cần thẻ) hoặc Cloudflare R2
**Cách dùng Backblaze B2 (khuyên dùng nếu không muốn gắn thẻ):**
1. Đăng ký miễn phí tại [backblaze.com/cloud-storage](https://www.backblaze.com/cloud-storage).
2. Vào **Buckets → Create a Bucket** → đặt tên (vd: `mhwork-backups`), chọn **Private**.
3. Vào **Application Keys → Add a New Application Key** → chọn đúng bucket `mhwork-backups`, quyền `Read and Write` → lưu lại **`keyID`** và **`applicationKey`**.
4. Trên VPS Ubuntu, cài `rclone` và tạo remote tên `b2`:
   ```bash
   sudo apt update && sudo apt install -y rclone
   rclone config
   ```
   - Chọn `n` (New remote) → đặt tên `b2` → chọn loại `b2` (Backblaze B2) → dán `keyID` (account) và `applicationKey` (key) → Enter mặc định các bước còn lại → `q` thoát.
   - Kiểm tra kết nối: `rclone lsd b2:` (thấy bucket `mhwork-backups` là thành công!).

*(Nếu dùng **Cloudflare R2**: trong `rclone config` chọn loại `s3` → provider `Cloudflare` → nhập `Access Key ID`, `Secret Access Key` và `Endpoint` của R2, đặt tên remote là `r2`, rồi điền `BACKUP_RCLONE_DEST=r2:<ten-bucket>/etm`.)*

### 2.3. Đăng ký Grafana Cloud Free & lấy Key OpenTelemetry (3 phút)
1. Đăng ký miễn phí tại [grafana.com](https://grafana.com/) → chọn region gần Việt Nam nhất (vd: **Singapore `ap-southeast-1`**).
2. Mở trang Grafana của bạn (`https://<ten>.grafana.net`) → menu trái chọn **Connections → Add new connection → OpenTelemetry (OTLP)** → bấm **Configure**.
3. Bấm **Generate now** để tạo API Token → Grafana sẽ in sẵn 3 dòng chuẩn:
   - `OTEL_EXPORTER_OTLP_ENDPOINT`
   - `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf`
   - `OTEL_EXPORTER_OTLP_HEADERS=Authorization=Basic ...`
4. Copy 3 dòng đó dán vào `/opt/etm/.env` trên VPS!
5. Khởi động lại container Backend để bắt đầu đẩy Metrics + Traces + Logs lên Grafana:
   ```bash
   cd /opt/etm
   BACKEND_IMAGE=$(cat /opt/etm/current-image.txt) docker compose --env-file /opt/etm/.env -f /opt/etm/docker-compose.production.yml up -d --force-recreate backend
   ```
6. Sau 1 phút:
   - Vào web **MH Work** bằng tài khoản `SUPER_ADMIN` → mở menu **Giám sát hệ thống (`/system-monitor`)** → thấy mục **OpenTelemetry → Grafana Cloud** báo xanh **Đang đẩy dữ liệu**.
   - Vào **Grafana Cloud → Explore** (chọn Prometheus / Tempo / Loki) hoặc **Application Observability** để xem biểu đồ API, SQL chậm và log theo thời gian thực.

### 2.4. Bật Cronjob Backup tự động 02:00 sáng trên VPS (1 phút)
1. Chạy thử tay 1 lần trước để xác nhận mọi thứ xanh:
   ```bash
   /opt/etm/scripts/backup-production.sh
   ```
   *(Kiểm tra Telegram nhận được tin nhắn `✅ [MH Work Backup] Thành công` và trên Backblaze B2 / R2 xuất hiện file `daily_...dump.enc`.)*
2. Gắn lịch chạy tự động lúc **02:00 sáng giờ Việt Nam** mỗi ngày:
   ```bash
   (crontab -l 2>/dev/null | grep -v 'backup-production.sh'; echo 'CRON_TZ=Asia/Ho_Chi_Minh'; echo '0 2 * * * /opt/etm/scripts/backup-production.sh >/dev/null 2>&1') | crontab -
   crontab -l
   ```

### 2.5. Cách khôi phục khẩn cấp 1 lệnh khi cần
```bash
# Khôi phục từ file backup cục bộ trên VPS:
/opt/etm/scripts/restore-production.sh /opt/etm/backups/daily_YYYYMMDD_HHMMSS.dump

# Hoặc tải bản mã hóa từ Cloud về rồi khôi phục (tự giải mã bằng BACKUP_PASSPHRASE trong /opt/etm/.env):
rclone copy b2:mhwork-backups/etm/daily_YYYYMMDD_HHMMSS.dump.enc /tmp/
/opt/etm/scripts/restore-production.sh /tmp/daily_YYYYMMDD_HHMMSS.dump.enc
```

### 2.6. Gắn UptimeRobot canh sập Web & SSL 24/7 (2 phút, miễn phí)
1. Tạo tài khoản miễn phí tại [uptimerobot.com](https://uptimerobot.com/).
2. Thêm 2 HTTP(s) Monitor (kiểm tra mỗi 5 phút):
   - `https://api.minhhiep2534.id.vn/health`
   - `https://www.minhhiep2534.id.vn`
3. Gắn kênh cảnh báo Email hoặc Telegram để nhận báo ngay nếu web mất phản hồi.
