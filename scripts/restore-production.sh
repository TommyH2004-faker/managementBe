#!/usr/bin/env bash
# =============================================================================
# MH Work — Production Safe 1-Command Database Restore
# Cách dùng:
#   /opt/etm/scripts/restore-production.sh /opt/etm/backups/daily_20261227_020000.dump --yes
#   /opt/etm/scripts/restore-production.sh /tmp/daily_20261227_020000.dump.enc --yes
# =============================================================================
set -euo pipefail

APP_DIR="${APP_DIR:-/opt/etm}"
ENV_FILE="${ENV_FILE:-${APP_DIR}/.env}"
BACKUP_DIR="${BACKUP_DIR:-${APP_DIR}/backups}"
PG_CONTAINER="${PG_CONTAINER:-etm_postgres_db}"
API_CONTAINER="${API_CONTAINER:-etm_backend_api}"

if [ $# -lt 1 ]; then
  echo "Cách dùng: $0 <duong_dan_file_.dump_hoac_.dump.enc> [--yes]"
  exit 1
fi

INPUT_FILE="$1"
AUTO_CONFIRM="${2:-}"

if [ ! -f "${INPUT_FILE}" ]; then
  echo "ERROR: Không tìm thấy file '${INPUT_FILE}'."
  exit 1
fi

if [ ! -f "${ENV_FILE}" ]; then
  echo "ERROR: Không tìm thấy file môi trường '${ENV_FILE}'."
  exit 1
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

load_dotenv "${ENV_FILE}"

TEMP_DUMP=""
cleanup() {
  if [ -n "${TEMP_DUMP}" ] && [ -f "${TEMP_DUMP}" ]; then
    rm -f "${TEMP_DUMP}"
  fi
}
trap cleanup EXIT

DUMP_TO_RESTORE="${INPUT_FILE}"

# 1. Giải mã nếu là file .enc
if [[ "${INPUT_FILE}" == *.enc ]]; then
  if [ -z "${BACKUP_PASSPHRASE:-}" ]; then
    echo "ERROR: File được mã hóa (.enc) nhưng chưa có biến BACKUP_PASSPHRASE trong ${ENV_FILE} hoặc môi trường."
    exit 1
  fi
  TEMP_DUMP="/tmp/etm_restore_$(date +%s).dump"
  echo "[1/6] Đang giải mã file AES-256..."
  openssl enc -d -aes-256-cbc -pbkdf2 -iter 100000 \
    -in "${INPUT_FILE}" \
    -out "${TEMP_DUMP}" \
    -pass env:BACKUP_PASSPHRASE
  DUMP_TO_RESTORE="${TEMP_DUMP}"
else
  echo "[1/6] File dump không mã hóa, bỏ qua bước giải mã."
fi

# 2. Kiểm tra file hợp lệ TRƯỚC KHI chạm vào DB đang chạy
echo "[2/6] Kiểm tra tính toàn vẹn file backup bằng pg_restore --list..."
ENTRY_COUNT=$(docker exec -i "${PG_CONTAINER}" pg_restore --list < "${DUMP_TO_RESTORE}" | wc -l)
if [ "${ENTRY_COUNT}" -lt 10 ]; then
  echo "ERROR: File backup không hợp lệ hoặc bị hỏng (${ENTRY_COUNT} mục). Đã hủy khôi phục — DB hiện tại không bị ảnh hưởng."
  exit 1
fi
echo "      -> Hợp lệ (${ENTRY_COUNT} mục)."

# 3. Xác nhận an toàn
if [ "${AUTO_CONFIRM}" != "--yes" ]; then
  echo ""
  echo "CẢNH BÁO: Thao tác này sẽ GHI ĐÈ toàn bộ dữ liệu hiện tại của database '${POSTGRES_DB}'!"
  read -r -p "Nhập đúng tên database '${POSTGRES_DB}' để xác nhận khôi phục: " CONFIRM_DB
  if [ "${CONFIRM_DB}" != "${POSTGRES_DB}" ]; then
    echo "Đã hủy thao tác khôi phục."
    exit 1
  fi
fi

# 4. Dừng tạm Backend API & tạo bản sao lưu cứu hộ trước khi ghi đè
echo "[3/6] Tạm dừng container ${API_CONTAINER}..."
docker stop "${API_CONTAINER}" >/dev/null || true

SAFETY_FILE="${BACKUP_DIR}/safety_before_restore_$(TZ='Asia/Ho_Chi_Minh' date '+%Y%m%d_%H%M%S').dump"
mkdir -p "${BACKUP_DIR}"
echo "[4/6] Tạo bản sao lưu cứu hộ DB hiện tại -> ${SAFETY_FILE}..."
docker exec "${PG_CONTAINER}" sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc --no-owner' > "${SAFETY_FILE}"

# 5. Ngắt kết nối treo & chạy pg_restore
echo "[5/6] Đang khôi phục dữ liệu vào PostgreSQL '${POSTGRES_DB}'..."
docker exec "${PG_CONTAINER}" sh -c 'psql -U "$POSTGRES_USER" -d postgres -c "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '\''$POSTGRES_DB'\'' AND pid <> pg_backend_pid();"' >/dev/null

docker exec -i "${PG_CONTAINER}" sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists --no-owner --exit-on-error' < "${DUMP_TO_RESTORE}"

# 6. Khởi động lại Backend API & kiểm tra /health
echo "[6/6] Khởi động lại ${API_CONTAINER} và kiểm tra /health..."
docker start "${API_CONTAINER}" >/dev/null

for attempt in $(seq 1 30); do
  if curl --fail --silent --max-time 5 http://127.0.0.1:5000/health >/dev/null; then
    echo "✅ KHÔI PHỤC HOÀN TẤT! Backend /health trả 200 OK (lần thử ${attempt})."
    echo "   Bản sao lưu cứu hộ trước khôi phục: ${SAFETY_FILE}"
    exit 0
  fi
  sleep 2
done

echo "⚠️ Khôi phục DB xong nhưng /health chưa phản hồi 200. Kiểm tra log: docker logs --tail=80 ${API_CONTAINER}"
exit 1
