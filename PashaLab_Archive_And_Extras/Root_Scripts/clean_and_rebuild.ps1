$ErrorActionPreference = "Stop"
$workspace = (Get-Location).Path
$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$dotnet = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\dotnet\dotnet.exe"

Write-Host "=========================================================="
Write-Host "   PASHA LAB PRO - CLEANUP & STANDALONE INSTALLER BUILD   "
Write-Host "=========================================================="

# 1. Stop any running processes
Write-Host "--- 1. Stopping any running PashaLab processes ---"
Get-Process -Name "PashaLabsPro", "PashaLab_Setup" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

# 2. Remove all previous sample PDFs from project directory
Write-Host "--- 2. Removing all previous sample PDFs from project directory ---"
$pdfFiles = Get-ChildItem -Path $workspace -Recurse -Filter "*.pdf" -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\\.git\\' }
foreach ($pdf in $pdfFiles) {
    try {
        Remove-Item -Path $pdf.FullName -Force -ErrorAction SilentlyContinue
        Write-Host "  Deleted PDF: $($pdf.FullName)"
    } catch {
        Write-Warning "Could not delete $($pdf.FullName): $_"
    }
}

# Remove sample report directories
$sampleDirs = @(
    "csharp_test_outputs",
    "test_outputs",
    "Sample reports",
    "Generated_Sample_Reports",
    "Integration_Test_Reports",
    "reports",
    "dist\reports"
)
foreach ($dir in $sampleDirs) {
    $fullDir = Join-Path $workspace $dir
    if (Test-Path $fullDir) {
        Remove-Item -Path $fullDir -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "  Removed folder: $dir"
    }
}

# 3. Remove all previous .exe files and standalone zip files from workspace & desktop
Write-Host "--- 3. Removing previous .exe and .zip files ---"
$cleanupFiles = @(
    (Join-Path $workspace "PashaLabInstaller\payload.zip"),
    (Join-Path $workspace "dist\PashaLabsPro.exe"),
    (Join-Path $workspace "dist\PashaLab_Setup.exe"),
    (Join-Path $workspace "dist_installer\PashaLab_Setup.exe"),
    (Join-Path $workspace "Client_Release\PashaLabsPro.exe"),
    (Join-Path $workspace "Client_Release\PashaLab_Setup.exe"),
    (Join-Path $workspace "Client_Release\PashaLab_Client_Standalone.zip"),
    (Join-Path $desktop "PashaLabsPro.exe"),
    (Join-Path $desktop "PashaLab_Setup.exe"),
    (Join-Path $desktop "PashaLab_Client_Standalone.zip")
)
foreach ($file in $cleanupFiles) {
    if (Test-Path $file) {
        Remove-Item -Path $file -Force -ErrorAction SilentlyContinue
        Write-Host "  Deleted: $file"
    }
}

# Remove Desktop 'Sample reports' folder if it exists
$desktopSampleReports = Join-Path $desktop "Sample reports"
if (Test-Path $desktopSampleReports) {
    Remove-Item -Path $desktopSampleReports -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  Removed Desktop folder: Sample reports"
}

# Clean dist_installer directory
$distInstallerDir = Join-Path $workspace "dist_installer"
if (Test-Path $distInstallerDir) {
    Remove-Item -Path $distInstallerDir -Recurse -Force -ErrorAction SilentlyContinue
}

# 4. Publish Single-File Release Executable PashaLabsPro.exe
Write-Host "--- 4. Publishing Single-File Release PashaLabsPro.exe ---"
& $dotnet publish PathoLabProCSharp\PathoLabProCSharp.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o dist
if (-not (Test-Path "dist\PashaLabsPro.exe")) {
    throw "Build failed: dist\PashaLabsPro.exe was not created!"
}
Write-Host "  Compiled dist\PashaLabsPro.exe successfully ($([math]::Round((Get-Item 'dist\PashaLabsPro.exe').Length / 1MB, 2)) MB)"

# 5. Ensure required runtime assets exist in dist
Write-Host "--- 5. Verifying runtime assets in dist ---"
$assetSource = "PathoLabProCSharp"
if (Test-Path "$assetSource\hba1c_chart.png") {
    Copy-Item "$assetSource\hba1c_chart.png" -Destination "dist\hba1c_chart.png" -Force
}
if (Test-Path "$assetSource\letterhead_bg.jpg") {
    Copy-Item "$assetSource\letterhead_bg.jpg" -Destination "dist\letterhead_bg.jpg" -Force
}
if (Test-Path "$assetSource\pasha_logo.png") {
    Copy-Item "$assetSource\pasha_logo.png" -Destination "dist\pasha_logo.png" -Force
}
if (Test-Path "Client_Release\README_CLIENT.txt") {
    Copy-Item "Client_Release\README_CLIENT.txt" -Destination "dist\README_CLIENT.txt" -Force
}

# 6. Create payload.zip for PashaLabInstaller
Write-Host "--- 6. Packaging payload.zip for Setup Installer ---"
$payloadZip = Join-Path $workspace "PashaLabInstaller\payload.zip"
if (Test-Path $payloadZip) {
    Remove-Item $payloadZip -Force
}

$payloadItems = @(
    (Join-Path $workspace "dist\PashaLabsPro.exe"),
    (Join-Path $workspace "dist\patholab.db"),
    (Join-Path $workspace "dist\letterhead_bg.jpg"),
    (Join-Path $workspace "dist\hba1c_chart.png"),
    (Join-Path $workspace "dist\pasha_logo.png"),
    (Join-Path $workspace "dist\license.lic"),
    (Join-Path $workspace "dist\README_CLIENT.txt")
)

foreach ($item in $payloadItems) {
    if (-not (Test-Path $item)) {
        throw "Critical payload item missing: $item"
    } else {
        Write-Host "  -> Included in payload: $(Split-Path $item -Leaf)"
    }
}

Compress-Archive -Path $payloadItems -DestinationPath $payloadZip -Force
Write-Host "  Created payload.zip ($([math]::Round((Get-Item $payloadZip).Length / 1MB, 2)) MB)"

# 7. Build and Publish Standalone PashaLab_Setup.exe
Write-Host "--- 7. Building PashaLab_Setup.exe Installer ---"
& $dotnet publish PashaLabInstaller\PashaLabInstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $distInstallerDir

$finalSetup = Join-Path $distInstallerDir "PashaLab_Setup.exe"
if (-not (Test-Path $finalSetup)) {
    throw "Installer compilation failed: $finalSetup not found!"
}

# 8. Deploy PashaLab_Setup.exe to Desktop and Client_Release
Write-Host "--- 8. Deploying PashaLab_Setup.exe ---"
$desktopSetup = Join-Path $desktop "PashaLab_Setup.exe"
$clientReleaseDir = Join-Path $workspace "Client_Release"
if (-not (Test-Path $clientReleaseDir)) {
    New-Item -ItemType Directory -Path $clientReleaseDir -Force | Out-Null
}
$clientReleaseSetup = Join-Path $clientReleaseDir "PashaLab_Setup.exe"

Copy-Item $finalSetup -Destination $desktopSetup -Force
Copy-Item $finalSetup -Destination $clientReleaseSetup -Force

Write-Host "=========================================================="
Write-Host "  BUILD AND DEPLOYMENT COMPLETED SUCCESSFULLY!"
Write-Host "  Installer Path (Desktop):        $desktopSetup"
Write-Host "  Installer Path (Client_Release): $clientReleaseSetup"
Write-Host "  File Size: $([math]::Round((Get-Item $desktopSetup).Length / 1MB, 2)) MB"
Write-Host "=========================================================="
