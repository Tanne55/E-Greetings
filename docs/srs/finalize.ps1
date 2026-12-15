# Mở từng file Word để tính mục lục và số trang. Thêm -Pdf <thư mục> để xuất PDF xem thử.
# Chạy sau build.py:  powershell -ExecutionPolicy Bypass -File docs/srs/finalize.ps1
# -Doc chọn tài liệu: SRS (mặc định), UserGuide, InstallationGuide, ProjectReport hoặc all
param([string[]]$Lang = @('VI','EN'), [string]$Pdf, [string]$Doc = 'SRS')
$names = if ($Doc -eq 'all') { 'SRS','UserGuide','InstallationGuide','ProjectReport' } else { $Doc }
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$word = New-Object -ComObject Word.Application
$word.Visible = $false; $word.DisplayAlerts = 0
try {
  foreach ($n in $names) { foreach ($l in $Lang) {
    $file = $word.Documents.Open("$root\E-Greetings_${n}_$l.docx", $false, $false, $false)
    foreach ($t in $file.TablesOfContents) { $t.Update() }
    $file.Save()
    if ($Pdf) { $file.ExportAsFixedFormat("$Pdf\${n}_$l.pdf", 17) }
    "$n $l : $($file.ComputeStatistics(2)) trang"
    $file.Close($false)
  } }
} finally { $word.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($word) }
