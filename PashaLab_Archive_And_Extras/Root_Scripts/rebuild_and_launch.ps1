$dotnet = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\dotnet\dotnet.exe"
$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"

Write-Host "Stopping running PashaLabsPro process..."
Get-Process -Name "PashaLabsPro" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

Write-Host "Publishing PashaLabsPro..."
& $dotnet publish PathoLabProCSharp\PathoLabProCSharp.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist

if (Test-Path "dist\PashaLabsPro.exe") {
    Copy-Item "dist\PashaLabsPro.exe" -Destination (Join-Path $desktop "PashaLabsPro.exe") -Force
    Copy-Item "dist\PashaLabsPro.exe" -Destination "Client_Release\PashaLabsPro.exe" -Force
    Write-Host "Updated desktop executable."

    Write-Host "Launching updated application..."
    powershell -ExecutionPolicy Bypass -File .\launch_task.ps1
} else {
    Write-Error "Build failed: dist\PashaLabsPro.exe not found!"
}
