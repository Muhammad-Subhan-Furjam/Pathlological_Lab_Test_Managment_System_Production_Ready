$exe = "C:\Users\Hurmet Fatima\OneDrive\Desktop\PashaLabsPro.exe"
$workingDir = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist"

$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $exe
$psi.WorkingDirectory = $workingDir
$psi.UseShellExecute = $true

$proc = [System.Diagnostics.Process]::Start($psi)
Write-Host "Started PashaLabsPro.exe with PID: $($proc.Id)"

