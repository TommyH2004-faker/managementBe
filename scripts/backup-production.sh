#!/usr/bin/env bash
# =============================================================================
# MH Work — Production Automated Daily Backup (PostgreSQL -> Verify -> AES-256 -> Off-site rclone)
# Chạy định kỳ bằng cron (ví dụ: 0 2 * * * /opt/etm/scripts/backup-production.sh)
# Không giữ RAM thường trực; tự khóa chống chạy chồng và tự gửi cảnh báo Telegram.
# =============================================================================
set -euo pipefail

APP_DIR="${APP_DIR:-/opt/etm}"
ENV_FILE="${ENV_FILE:-${APP_DIR}/.env}"
BACKUP_DIR="${BACKUP_DIR:-${APP_DIR}/backups}"
LOG_FILE="${LOG_FILE:-${APP_DIR}/logs/backup.log}"
LOCK_FILE="/tmp/etm_backup_daily.lock"
PG_CONTAINER="${PG_CONTAINER:-etm_postgres_db}"
LOCAL_DAILY_KEEP="${LOCAL_DAILY_KEEP:-3}"
CLOUD_RETENTION_DAYS="${CLOUD_RETENTION_DAYS:-30}"

mkdir -p "${BACKUP_DIR}" "$(dirname "${LOG_FILE}")"

log() {
  local level="$1"
  shift
  printf '%s [%s] %s\n' "$(TZ='Asia/Ho_Chi_Minh' date '+%Y-%m-%d %H:%M:%S +07:00')" "${level}" "$*" | tee -a "${LOG_FILE}"
}

send_telegram() {
  local message="$1"
  if [ -n "${TELEGRAM_BOT_TOKEN:-}" ] && [ -n "${TELEGRAM_CHAT_ID:-}" ]; then
    curl -fsS --max-time 10 \
      -X POST "https://api.telegram.org/bot${TELEGRAM_BOT_TOKEN}/sendMessage" \
      -d "chat_id=${TELEGRAM_CHAT_ID}" \
      --data-urlencode "text=${message}" \
      >/dev/null 2>&1 || log "WARN" "Không thể gửi thông báo Telegram."
  fi
}

on_error() {
  local exit_code=$?
  local line_no=$1
  log "ERROR" "Backup thất bại tại dòng ${line_no} (exit=${exit_code})."
  send_telegram "❌ [MH Work Backup] THẤT BẠI lúc $(TZ='Asia/Ho_Chi_Minh' date '+%d/%m/%Y %H:%M') tại dòng ${line_no} (exit=${exit_code}). Kiểm tra ${LOG_FILE} trên VPS."
  exit "${exit_code}"
}
trap 'on_error $LINENO' ERR

# Chống chạy chồng nếu lần trước chưa xong
exec 9>"${LOCK_FILE}"
if ! flock -n 9; then
  log "WARN" "Một tiến trình backup khác đang chạy, bỏ qua lượt này."
  exit 0
fi

load_dotenv() {
  local file="$1"
  while IFS= read -r line || [ -n "$line" ]; do
    line="${line%$'\r'}"
    [[ -z "${line//[[:space:]]/}" || "${line#"${line%%[![:space:]]*}"}" == \#* ]] && continue
    if [[ "$line" =~ ^[[:space:]]*([A-Za-z_][A-Za-z0-9_]*)=(.*)$ ]]; then
      local k="${BASH_REMATCH[1]}"
      local v="${BASH_REMATCH[2]}"
      if [[ "$v" =~ ^\"(.*)\"$ ]]; then
        v="${BASH_REMATCH[1]}"
      elif [[ "$v" =~ ^\'(.*)\'$ ]]; then
        v="${BASH_REMATCH[1]}"
      fi
      export "${k}=${v}"
    fi
  done < "$file"
}

# Nạp biến từ /opt/etm/.env an toàn (hỗ trợ cả giá trị chứa khoảng trắng hoặc ký tự đặc biệt)
if [ -f "${ENV_FILE}" ]; then
  load_dotenv "${ENV_FILE}"
else
  log "ERROR" "Không tìm thấy file môi trường ${ENV_FILE}."
  exit 1
fi

# Kiểm tra dung lượng ổ đĩa trống (cảnh báo nếu < 1 GB)
AVAIL_KB=$(df -Pk "${BACKUP_DIR}" | awk 'NR==2 {print $4}')
AVAIL_MB=$((AVAIL_KB / 1024))
if [ "${AVAIL_MB}" -lt 1024 ]; then
  log "WARN" "Dung lượng đĩa trống thấp (${AVAIL_MB} MB) trước khi backup."
  send_telegram "⚠️ [MH Work VPS] Ổ đĩa trống chỉ còn ${AVAIL_MB} MB trước khi chạy backup!"
fi

# Kiểm tra container PostgreSQL đang chạy
if ! docker ps --format '{{.Names}}' | grep -qx "${PG_CONTAINER}"; then
  log "ERROR" "Container PostgreSQL '${PG_CONTAINER}' không hoạt động."
  exit 1
fi

TIMESTAMP="$(TZ='Asia/Ho_Chi_Minh' date '+%Y%m%d_%H%M%S')"
DUMP_FILE="${BACKUP_DIR}/daily_${TIMESTAMP}.dump"
ENC_FILE="${DUMP_FILE}.enc"

cleanup_temp() {
  rm -f "${ENC_FILE}" 2>/dev/null || true
}
trap cleanup_temp EXIT

log "INFO" "Bắt đầu sao lưu PostgreSQL -> ${DUMP_FILE}"
docker exec "${PG_CONTAINER}" sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc --no-owner' > "${DUMP_FILE}"

if [ ! -s "${DUMP_FILE}" ]; then
  rm -f "${DUMP_FILE}"
  log "ERROR" "File backup rỗng!"
  exit 1
fi

# Kiểm chứng toàn vẹn bắt buộc bằng pg_restore --list
log "INFO" "Kiểm chứng tính toàn vẹn bằng pg_restore --list..."
TABLE_LINES=$(docker exec -i "${PG_CONTAINER}" pg_restore --list < "${DUMP_FILE}" | wc -l)
if [ "${TABLE_LINES}" -lt 10 ]; then
  rm -f "${DUMP_FILE}"
  log "ERROR" "pg_restore --list trả về quá ít mục (${TABLE_LINES}) — nghi ngờ file dump bị hỏng."
  exit 1
fi

DUMP_SIZE_HUMAN=$(du -h "${DUMP_FILE}" | awk '{print $1}')
log "INFO" "Dump & kiểm chứng thành công: ${DUMP_FILE} (${DUMP_SIZE_HUMAN}, ${TABLE_LINES} entries)."

# Mã hóa AES-256 & đẩy Off-site nếu đã cấu hình rclone
CLOUD_STATUS="Chưa cấu hình BACKUP_RCLONE_DEST (chỉ lưu nội bộ VPS)"
if [ -n "${BACKUP_RCLONE_DEST:-}" ]; then
  if ! command -v rclone >/dev/null 2>&1; then
    log "ERROR" "Đã cấu hình BACKUP_RCLONE_DEST nhưng chưa cài rclone trên VPS."
    exit 1
  fi

  UPLOAD_FILE="${DUMP_FILE}"
  if [ -n "${BACKUP_PASSPHRASE:-}" ]; then
    log "INFO" "Đang mã hóa AES-256 (PBKDF2) trước khi đẩy lên Cloud..."
    openssl enc -aes-256-cbc -salt -pbkdf2 -iter 100000 \
      -in "${DUMP_FILE}" \
      -out "${ENC_FILE}" \
      -pass env:BACKUP_PASSPHRASE
    UPLOAD_FILE="${ENC_FILE}"
  else
    log "WARN" "Chưa đặt BACKUP_PASSPHRASE — đẩy file chưa mã hóa lên ${BACKUP_RCLONE_DEST}."
  fi

  log "INFO" "Đang đẩy $(basename "${UPLOAD_FILE}") lên ${BACKUP_RCLONE_DEST}..."
  rclone copy "${UPLOAD_FILE}" "${BACKUP_RCLONE_DEST}" --stats-one-line --log-level ERROR

  log "INFO" "Dọn bản backup trên Cloud cũ hơn ${CLOUD_RETENTION_DAYS} ngày..."
  rclone delete "${BACKUP_RCLONE_DEST}" --min-age "${CLOUD_RETENTION_DAYS}d" --log-level ERROR || true

  CLOUD_STATUS="Đã đẩy lên ${BACKUP_RCLONE_DEST} (giữ ${CLOUD_RETENTION_DAYS} ngày)"
fi

# Dọn bản daily cũ trên VPS (chỉ giữ LOCAL_DAILY_KEEP bản mới nhất, KHÔNG đụng predeploy_*.dump)
ls -1t "${BACKUP_DIR}"/daily_*.dump 2>/dev/null | tail -n +"$((LOCAL_DAILY_KEEP + 1))" | xargs -r rm -f

DISK_AFTER=$(df -h "${BACKUP_DIR}" | awk 'NR==2 {print $4 " trống / " $2}')
log "INFO" "Hoàn tất backup. ${CLOUD_STATUS}. Đĩa còn: ${DISK_AFTER}."

if [ "${BACKUP_NOTIFY_ON_SUCCESS:-true}" = "true" ]; then
  send_telegram "✅ [MH Work Backup] Thành công lúc $(TZ='Asia/Ho_Chi_Minh' date '+%d/%m/%Y %H:%M')
• File: $(basename "${DUMP_FILE}") (${DUMP_SIZE_HUMAN})
• Kiểm chứng pg_restore: OK (${TABLE_LINES} mục)
• Off-site: ${CLOUD_STATUS}
• Ổ đĩa VPS: ${DISK_AFTER}"
fi
