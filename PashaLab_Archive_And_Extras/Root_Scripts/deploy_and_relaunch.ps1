$dotnet = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\dotnet\dotnet.exe"
$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"

Write-Host "1. Stopping existing PashaLabsPro process..."
Get-Process -Name "PashaLabsPro" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

Write-Host "2. Building & Publishing PashaLabsPro to dist..."
& $dotnet publish PathoLabProCSharp\PathoLabProCSharp.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist

if (-not (Test-Path "dist\PashaLabsPro.exe")) {
    Write-Error "Build failed: dist\PashaLabsPro.exe was not created."
    exit 1
}

Write-Host "3. Updating Client_Release and Desktop binaries..."
if (Test-Path "Client_Release") {
    Copy-Item "dist\PashaLabsPro.exe" -Destination "Client_Release\PashaLabsPro.exe" -Force
}
if (Test-Path (Join-Path $desktop "PashaLabsPro.exe")) {
    Copy-Item "dist\PashaLabsPro.exe" -Destination (Join-Path $desktop "PashaLabsPro.exe") -Force
}

Write-Host "4. Re-generating latest Sample & All-Tests Reports & Receipts..."
& $dotnet build SampleReportGenerator -c Debug
& $dotnet "SampleReportGenerator\bin\Debug\net10.0-windows\SampleReportGenerator.dll"

Write-Host "5. Deploying PDFs and images to brain and desktop..."
powershell -ExecutionPolicy Bypass -File .\deploy_all_pdfs.ps1

Write-Host "6. Relaunching PashaLabsPro on PC (Interactive Session)..."
powershell -ExecutionPolicy Bypass -File .\launch_task.ps1

Start-Sleep -Seconds 2
$proc = Get-Process -Name "PashaLabsPro" -ErrorAction SilentlyContinue
if ($proc) {
    Write-Host "SUCCESS: PashaLabsPro relaunched successfully! PID: $($proc.Id)"
} else {
    Write-Warning "PashaLabsPro process not detected."
}
