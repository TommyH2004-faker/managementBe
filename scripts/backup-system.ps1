param(
    [Parameter(Mandatory = $false)]
    [string]$PgHost = "localhost",

    [Parameter(Mandatory = $false)]
    [int]$PgPort = 5432,

    [Parameter(Mandatory = $false)]
    [string]$Database = "EnterpriseTaskManagement",

    [Parameter(Mandatory = $false)]
    [string]$Username = "postgres",

    [Parameter(Mandatory = $false)]
    [string]$BackupRoot = "d:\Backups\EnterpriseTaskManagement",

    [Parameter(Mandatory = $false)]
    [string]$AttachmentsPath = "d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\wwwroot",

    [Parameter(Mandatory = $false)]
    [int]$RetentionDays = 14
)

$ErrorActionPreference = "Stop"

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$targetDir = Join-Path $BackupRoot $timestamp
New-Item -ItemType Directory -Path $targetDir -Force | Out-Null

$pgDumpCmd = Get-Command "pg_dump" -ErrorAction SilentlyContinue
if (-not $pgDumpCmd) {
    throw "Không tìm thấy lệnh 'pg_dump'. Vui lòng cài PostgreSQL Client Tools và thêm thư mục bin vào PATH."
}

$dbDumpFile = Join-Path $targetDir "$Database`_$timestamp.dump"
Write-Host "[1/3] Đang sao lưu PostgreSQL '$Database' -> $dbDumpFile ..." -ForegroundColor Cyan

& pg_dump `
    --host=$PgHost `
    --port=$PgPort `
    --username=$Username `
    --format=custom `
    --blobs `
    --no-owner `
    --file=$dbDumpFile `
    $Database

if ($LASTEXITCODE -ne 0) {
    throw "pg_dump thất bại với mã lỗi $LASTEXITCODE."
}

Write-Host "[2/3] Đang sao lưu tệp đính kèm / thư mục tĩnh (nếu có)..." -ForegroundColor Cyan
$attachmentsZip = Join-Path $targetDir "attachments_$timestamp.zip"
if (Test-Path $AttachmentsPath) {
    $items = Get-ChildItem -Path $AttachmentsPath -Force
    if ($items.Count -gt 0) {
        Compress-Archive -Path (Join-Path $AttachmentsPath "*") -DestinationPath $attachmentsZip -Force
        Write-Host "Đã nén tệp đính kèm -> $attachmentsZip" -ForegroundColor Green
    } else {
        Write-Host "Thư mục '$AttachmentsPath' đang trống, bỏ qua nén tệp cục bộ (lưu ý: tệp trên Cloudinary vẫn được tham chiếu qua DB)." -ForegroundColor Yellow
    }
} else {
    Write-Host "Không có thư mục cục bộ '$AttachmentsPath' (hệ thống đang lưu file qua Cloudinary; metadata URL nằm trong PostgreSQL)." -ForegroundColor Yellow
}

Write-Host "[3/3] Ghi thông tin bản sao lưu & dọn bản cũ (> $RetentionDays ngày)..." -ForegroundColor Cyan
$manifest = @{
    CreatedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
    Database     = $Database
    PgHost       = $PgHost
    PgPort       = $PgPort
    DumpFile     = (Split-Path $dbDumpFile -Leaf)
    Attachments  = if (Test-Path $attachmentsZip) { (Split-Path $attachmentsZip -Leaf) } else { $null }
} | ConvertTo-Json -Depth 3

Set-Content -Path (Join-Path $targetDir "manifest.json") -Value $manifest -Encoding UTF8

if ($RetentionDays -gt 0 -and (Test-Path $BackupRoot)) {
    $cutoff = (Get-Date).AddDays(-$RetentionDays)
    Get-ChildItem -Path $BackupRoot -Directory | Where-Object { $_.CreationTime -lt $cutoff } | Remove-Item -Recurse -Force
}

Write-Host "HOÀN TẤT SAO LƯU tại: $targetDir" -ForegroundColor Green
