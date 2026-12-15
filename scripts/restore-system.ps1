param(
    [Parameter(Mandatory = $true)]
    [string]$BackupFolder,

    [Parameter(Mandatory = $false)]
    [string]$PgHost = "localhost",

    [Parameter(Mandatory = $false)]
    [int]$PgPort = 5432,

    [Parameter(Mandatory = $false)]
    [string]$Database = "EnterpriseTaskManagement",

    [Parameter(Mandatory = $false)]
    [string]$Username = "postgres",

    [Parameter(Mandatory = $false)]
    [string]$AttachmentsPath = "d:\EnterpriseTaskManagement\EnterpriseTaskManagement.API\wwwroot"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupFolder)) {
    throw "Không tìm thấy thư mục backup: $BackupFolder"
}

$pgRestoreCmd = Get-Command "pg_restore" -ErrorAction SilentlyContinue
if (-not $pgRestoreCmd) {
    throw "Không tìm thấy lệnh 'pg_restore'. Vui lòng cài PostgreSQL Client Tools và thêm thư mục bin vào PATH."
}

$dumpFile = Get-ChildItem -Path $BackupFolder -Filter "*.dump" | Select-Object -First 1
if (-not $dumpFile) {
    throw "Không tìm thấy file .dump trong thư mục '$BackupFolder'."
}

Write-Host "[1/2] Đang khôi phục PostgreSQL '$Database' từ $($dumpFile.FullName) ..." -ForegroundColor Cyan
Write-Warning "Thao tác này sẽ ghi đè dữ liệu hiện tại trong database '$Database'!"

& pg_restore `
    --host=$PgHost `
    --port=$PgPort `
    --username=$Username `
    --dbname=$Database `
    --clean `
    --if-exists `
    --no-owner `
    $dumpFile.FullName

if ($LASTEXITCODE -ne 0) {
    throw "pg_restore thất bại với mã lỗi $LASTEXITCODE."
}

$attachmentsZip = Get-ChildItem -Path $BackupFolder -Filter "attachments_*.zip" | Select-Object -First 1
if ($attachmentsZip) {
    Write-Host "[2/2] Đang khôi phục tệp đính kèm vào '$AttachmentsPath'..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $AttachmentsPath -Force | Out-Null
    Expand-Archive -Path $attachmentsZip.FullName -DestinationPath $AttachmentsPath -Force
} else {
    Write-Host "[2/2] Không có file attachments_*.zip trong bản sao lưu (bỏ qua)." -ForegroundColor Yellow
}

Write-Host "HOÀN TẤT KHÔI PHỤC!" -ForegroundColor Green
