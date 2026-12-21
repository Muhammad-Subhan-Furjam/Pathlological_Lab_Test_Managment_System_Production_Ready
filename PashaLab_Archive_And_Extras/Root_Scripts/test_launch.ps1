$exePath = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist\PathoLabPro.exe"
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $exePath
$psi.WorkingDirectory = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist"
$psi.UseShellExecute = $false
$psi.RedirectStandardError = $true
$psi.RedirectStandardOutput = $true

$proc = [System.Diagnostics.Process]::Start($psi)
$stdout = $proc.StandardOutput.ReadToEndAsync()
$stderr = $proc.StandardError.ReadToEndAsync()

$proc.WaitForExit(10000)
Write-Host "Process HasExited: $($proc.HasExited)"
Write-Host "Process ExitCode: $($proc.ExitCode)"
Write-Host "STDOUT: $($stdout.Result)"
Write-Host "STDERR: $($stderr.Result)"
