$exe = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist\PashaLabsPro.exe"
$dir = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal\dist"

$action = New-ScheduledTaskAction -Execute $exe -WorkingDirectory $dir
$principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive
Register-ScheduledTask -TaskName "LaunchPashaLabApp" -Action $action -Principal $principal -Force | Out-Null
Start-ScheduledTask -TaskName "LaunchPashaLabApp"
Start-Sleep -Seconds 3

$task = Get-ScheduledTaskInfo -TaskName "LaunchPashaLabApp"
Write-Host "Task LastTaskResult: $($task.LastTaskResult)"

$proc = Get-Process -Name PashaLabsPro -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "SUCCESS: PashaLabsPro is running with PID: $($proc.Id), SessionId: $($proc.SessionId), WorkingSet: $($proc.WorkingSet)"
} else {
    Write-Host "PashaLabsPro not found in process list."
}

