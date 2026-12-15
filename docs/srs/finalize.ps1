# Mở từng file SRS bằng Word để tính mục lục và số trang. Thêm -Pdf <thư mục> để xuất PDF xem thử.
# Chạy sau build.py:  powershell -ExecutionPolicy Bypass -File docs/srs/finalize.ps1
param([string[]]$Lang = @('VI','EN'), [string]$Pdf)
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$word = New-Object -ComObject Word.Application
$word.Visible = $false; $word.DisplayAlerts = 0
try {
  foreach ($l in $Lang) {
    $doc = $word.Documents.Open("$root\E-Greetings_SRS_$l.docx", $false, $false, $false)
    foreach ($t in $doc.TablesOfContents) { $t.Update() }
    $doc.Save()
    if ($Pdf) { $doc.ExportAsFixedFormat("$Pdf\$l.pdf", 17) }
    "$l : $($doc.ComputeStatistics(2)) trang"
    $doc.Close($false)
  }
} finally { $word.Quit(); [void][Runtime.InteropServices.Marshal]::ReleaseComObject($word) }
