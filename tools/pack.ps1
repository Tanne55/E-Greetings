<#
Đóng gói bài nộp thành <Out>\E-Greetings_Submission.zip:
  Source\      mã nguồn của commit hiện tại (không có bin, App_Data, logs vì Git không theo dõi chúng)
  Database\    script tạo CSDL, bản sao lưu chỉ có dữ liệu mẫu, mật khẩu Admin của bản sao lưu đó
  Documents\   SRS, User Guide, Installation Guide, Project Report (mỗi loại hai thứ tiếng)
Cần SQL Server ở localhost, đăng nhập bằng tài khoản Windows.
Chạy: powershell -ExecutionPolicy Bypass -File tools/pack.ps1 -Out <thư mục>
#>
param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$id = [guid]::NewGuid().ToString('N').Substring(0, 8)
$work = Join-Path $env:TEMP "EGreetings_Pack_$id"          # nơi ghép gói, xoá khi xong
$db = "EGreetings_Pack_$id"                                 # CSDL tạm, không đụng tới CSDL thật
$zip = Join-Path (New-Item -ItemType Directory -Force $Out).FullName 'E-Greetings_Submission.zip'
$app = $null

# Chạy một lệnh SQL trên máy chủ localhost
function Invoke-Sql([string]$Sql) {
    $c = New-Object System.Data.SqlClient.SqlConnection 'Server=localhost;Database=master;Integrated Security=True;TrustServerCertificate=True'
    $c.Open()
    try { $q = $c.CreateCommand(); $q.CommandTimeout = 120; $q.CommandText = $Sql; [void]$q.ExecuteNonQuery() } finally { $c.Close() }
}

# Dừng ngay nếu chương trình bên ngoài vừa chạy báo lỗi
function Assert-Ok([string]$What) { if ($LASTEXITCODE -ne 0) { throw "$What bị lỗi (mã $LASTEXITCODE)" } }

# Gói lấy từ commit, nên thay đổi chưa commit sẽ bị thiếu mà không ai biết
if (git -C $root status --porcelain) { throw 'Còn thay đổi chưa commit. Commit trước rồi đóng gói.' }

try {
    'Source', 'Database', 'Documents' | ForEach-Object { [void](New-Item -ItemType Directory -Force "$work\zip\$_") }

    # 1. Mã nguồn. Tài liệu Word đã có thư mục riêng; docs/superpowers là ghi chép nội bộ
    git -C $root archive --format=zip -o "$work\source.zip" HEAD -- . ':(exclude)*.docx' ':(exclude)docs/superpowers'
    Assert-Ok 'git archive'
    Expand-Archive "$work\source.zip" "$work\zip\Source"

    # 2. CSDL mẫu: chạy ứng dụng vừa giải nén (bản sao riêng, để bin và App_Data không lọt vào gói).
    #    Môi trường Testing không đọc User Secrets, nên không dùng khoá thật và không gửi email
    Copy-Item "$work\zip\Source" "$work\run" -Recurse
    dotnet build "$work\run\src\EGreetings.Web" -c Release -o "$work\bin" --nologo -v q
    Assert-Ok 'dotnet build'
    $port = Get-Random -Minimum 20000 -Maximum 40000
    $app = Start-Process dotnet -PassThru -WindowStyle Hidden -WorkingDirectory "$work\run\src\EGreetings.Web" -ArgumentList @(
        "`"$work\bin\EGreetings.Web.dll`"", '--environment=Testing', "--urls=http://localhost:$port", '--DailyCards:Enabled=false', '--Seed:AdminPassword=',
        "`"--ConnectionStrings:Default=Server=localhost;Database=$db;Trusted_Connection=True;TrustServerCertificate=True`"")
    $ready = $false
    for ($i = 0; $i -lt 60 -and -not $ready -and -not $app.HasExited; $i++) {
        Start-Sleep 1
        try { $ready = (Invoke-WebRequest "http://localhost:$port/" -UseBasicParsing -TimeoutSec 5).StatusCode -eq 200 } catch { }
    }
    if (-not $ready) { throw 'Ứng dụng không khởi động được để tạo dữ liệu mẫu' }
    Stop-Process $app -Force; $app.WaitForExit(); $app = $null

    # Dịch vụ SQL Server tự ghi file .bak bằng tài khoản của nó (S-1-5-80-0 = mọi dịch vụ Windows)
    $bak = New-Item -ItemType Directory "$work\bak"
    icacls $bak.FullName /grant '*S-1-5-80-0:(OI)(CI)M' /q | Out-Null
    Assert-Ok 'icacls'
    Invoke-Sql "BACKUP DATABASE [$db] TO DISK = N'$($bak.FullName)\EGreetingsDb.bak' WITH INIT, CHECKSUM"
    [IO.File]::WriteAllBytes("$work\zip\Database\EGreetingsDb.bak", [IO.File]::ReadAllBytes("$($bak.FullName)\EGreetingsDb.bak"))
    Copy-Item "$root\database\EGreetingsDb.sql" "$work\zip\Database"
    Copy-Item "$work\run\src\EGreetings.Web\App_Data\admin-login.txt" "$work\zip\Database"

    # 3. Tài liệu: đủ 4 loại x 2 thứ tiếng mới đóng gói
    foreach ($doc in 'SRS', 'UserGuide', 'InstallationGuide', 'ProjectReport') {
        foreach ($lang in 'VI', 'EN') { Copy-Item "$root\E-Greetings_${doc}_$lang.docx" "$work\zip\Documents" }
    }

    # Compress-Archive của PowerShell 5.1 ghi đường dẫn bằng dấu \, máy Mac và Linux giải nén sai; tar của Windows thì không
    if (Test-Path $zip) { Remove-Item $zip }
    & "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C "$work\zip" Source Database Documents
    Assert-Ok 'tar'
    "$zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
}
finally {
    if ($app -and -not $app.HasExited) { Stop-Process $app -Force; $app.WaitForExit() }
    if (Test-Path $work) { Remove-Item $work -Recurse -Force -ErrorAction Continue }
    # SQL Server không kết nối được thì chỉ cảnh báo, để lỗi gốc ở trên vẫn hiện ra
    try { Invoke-Sql "IF DB_ID('$db') IS NOT NULL BEGIN ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db] END" }
    catch { Write-Warning "Chưa xoá được CSDL tạm ${db}: $_" }
}
