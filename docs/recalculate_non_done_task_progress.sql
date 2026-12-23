-- =============================================================================
-- Script tính lại / chuẩn hóa cột Progress cho dữ liệu cũ trong PostgreSQL
-- Quy tắc B:
--   1. Mọi task chưa ở trạng thái Done (Status <> 4) có Progress tối đa 95%.
--   2. Mọi task đã Done (Status = 4) có Progress = 100%.
-- An toàn chạy lại nhiều lần (idempotent).
-- =============================================================================

BEGIN;

-- 1. Chặn trần 95% cho tất cả task chưa Done (gồm cả leaf task và parent task)
UPDATE "TaskItems"
SET "Progress" = 95,
    "UpdatedAt" = NOW() AT TIME ZONE 'UTC'
WHERE "IsDeleted" = FALSE
  AND "Status" <> 4
  AND "Progress" > 95;

-- 2. Đảm bảo task đã Done luôn đạt 100%
UPDATE "TaskItems"
SET "Progress" = 100,
    "UpdatedAt" = NOW() AT TIME ZONE 'UTC'
WHERE "IsDeleted" = FALSE
  AND "Status" = 4
  AND "Progress" <> 100;

COMMIT;
