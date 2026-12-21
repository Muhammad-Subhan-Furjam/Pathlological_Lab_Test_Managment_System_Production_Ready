$workspace = "c:\Users\Hurmet Fatima\Downloads\lab_orignal-20261107T140201Z-1-001\lab_orignal"
$releaseDir = Join-Path $workspace "Client_Release"
$desktopDir = "C:\Users\Hurmet Fatima\OneDrive\Desktop"

if (-not (Test-Path $releaseDir)) {
    New-Item -ItemType Directory -Force -Path $releaseDir | Out-Null
}

# 1. Copy files to Client_Release
$exeSource = if (Test-Path (Join-Path $workspace "dist\PashaLabsPro.exe")) {
    Join-Path $workspace "dist\PashaLabsPro.exe"
} else {
    Join-Path $workspace "dist\PathoLabPro.exe"
}

Copy-Item $exeSource (Join-Path $releaseDir "PashaLabsPro.exe") -Force
Copy-Item (Join-Path $workspace "dist\patholab.db") $releaseDir -Force
Copy-Item (Join-Path $workspace "dist\letterhead_bg.jpg") $releaseDir -Force

# 2. Copy standalone .exe directly to Desktop for quick sending
Copy-Item $exeSource (Join-Path $desktopDir "PashaLabsPro.exe") -Force

# 3. Create clean README for the client
$readme = @"
============================================================
           PASHA LAB & PASHA MEDICAL CENTRE
     Laboratory Information Management System (LIMS)
============================================================

1. QUICK START:
   - Double-click 'PashaLabsPro.exe' to launch the application.
   - The application is 100% standalone and self-contained (.NET 10).
   - No separate framework or runtime installation is required.

2. DEFAULT LOGIN CREDENTIALS:
   - Administrator Account:
       Username: admin
       Password: admin123
   - Staff / Technician Account:
       Username: employee
       Password: employee123

3. DATABASE & REPORTS:
   - The pre-populated 'patholab.db' contains all 108 diagnostic tests,
     reference ranges, parameters, and reporting formats.
   - Professional PDF reporting with modern letterhead is fully integrated.

4. ACTIVATION (If prompted on a new PC):
   - When launched on a new client machine, the software displays a unique Machine ID.
   - Send the Machine ID to your administrator/developer to generate your lifetime activation key.
============================================================
"@

Set-Content -Path (Join-Path $releaseDir "README_CLIENT.txt") -Value $readme -Encoding UTF8

# 4. Create ZIP package
$zipPath = Join-Path $releaseDir "PashaLab_Client_Standalone.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

$filesToZip = @(
    (Join-Path $releaseDir "PashaLabsPro.exe"),
    (Join-Path $releaseDir "patholab.db"),
    (Join-Path $releaseDir "letterhead_bg.jpg"),
    (Join-Path $releaseDir "README_CLIENT.txt")
)

Compress-Archive -Path $filesToZip -DestinationPath $zipPath -Force

# Copy ZIP package to Desktop too
Copy-Item $zipPath $desktopDir -Force

Write-Host "Packaging completed successfully!"
Write-Host "Files in Client_Release:"
Get-ChildItem $releaseDir | Select-Object Name, Length, LastWriteTime
Write-Host "`nDesktop Files:"
Get-ChildItem $desktopDir -Filter "*PashaLab*" | Select-Object Name, Length, LastWriteTime
Get-ChildItem $desktopDir -Filter "*PathoLab*" | Select-Object Name, Length, LastWriteTime

