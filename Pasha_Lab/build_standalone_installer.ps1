$ErrorActionPreference = "Stop"
$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$desktopNative = "C:\Users\Hurmet Fatima\Desktop"
$brainDir = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
$dotnet = if ($dotnetCmd) { $dotnetCmd.Source } else { Join-Path $env:LOCALAPPDATA "Microsoft\dotnet\dotnet.exe" }
$workspace = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $workspace

$publishedDir = Join-Path $workspace "Published_Application"
$installerBuilderDir = Join-Path $workspace "Installer_Builder"
$setupPackageDir = Join-Path $workspace "Setup_Package"
$keyGenCompiledDir = Join-Path $workspace "Key_Generator_Tool\Compiled"
$activatorCompiledDir = Join-Path $workspace "Activation_Tool\Compiled"

foreach ($d in @($publishedDir, $setupPackageDir, $keyGenCompiledDir, $activatorCompiledDir)) {
    New-Item -ItemType Directory -Path $d -Force | Out-Null
}

Write-Host "============================================================"
Write-Host "  PASHA LAB PRO - CLEAN RELEASE & INSTALLER BUILDER         "
Write-Host "============================================================"

# 1. Close running instances
Write-Host "--- 1. Closing running instances ---"
Get-Process -Name "PashaLabsPro","PathoLabPro","PashaLab_KeyGen","PashaLab_Activator","PashaLab_Setup" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

# 2. Publish Core Application
Write-Host "--- 2. Publishing PashaLabsPro.exe to Published_Application ---"
& $dotnet publish (Join-Path $workspace "PathoLabProCSharp\PathoLabProCSharp.csproj") -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $publishedDir
if (-not (Test-Path (Join-Path $publishedDir "PashaLabsPro.exe"))) {
    throw "Build failed: Published_Application\PashaLabsPro.exe not found!"
}

# 3. Verify runtime assets
Write-Host "--- 3. Verifying runtime assets in Published_Application ---"
$assetSource = Join-Path $workspace "PathoLabProCSharp"
foreach ($asset in @("hba1c_chart.png", "letterhead_bg.jpg", "pasha_logo.png")) {
    $srcAsset = Join-Path $assetSource $asset
    if (Test-Path $srcAsset) {
        Copy-Item $srcAsset -Destination (Join-Path $publishedDir $asset) -Force
    }
}
$pubDb = Join-Path $publishedDir "patholab.db"
if (Test-Path $pubDb) {
    Copy-Item $pubDb -Destination (Join-Path $assetSource "patholab.db") -Force -ErrorAction SilentlyContinue
}

# 4. Build Licensing Tools into Separate Compiled Subfolders
Write-Host "--- 4. Publishing Key_Generator_Tool & Activation_Tool ---"
& $dotnet publish (Join-Path $workspace "Key_Generator_Tool\PashaLab_KeyGen.csproj") -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $keyGenCompiledDir
& $dotnet publish (Join-Path $workspace "Activation_Tool\PashaLab_Activator.csproj") -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $activatorCompiledDir

# 5. Create payload.zip for Installer_Builder
Write-Host "--- 5. Creating payload.zip for Installer_Builder ---"
$payloadZip = Join-Path $installerBuilderDir "payload.zip"
if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }

$candidatePayload = @(
    (Join-Path $publishedDir "PashaLabsPro.exe"),
    (Join-Path $publishedDir "patholab.db"),
    (Join-Path $publishedDir "letterhead_bg.jpg"),
    (Join-Path $publishedDir "hba1c_chart.png"),
    (Join-Path $publishedDir "pasha_logo.png"),
    (Join-Path $publishedDir "license.lic"),
    (Join-Path $setupPackageDir "README_CLIENT.md")
)
$payloadItems = @()
foreach ($item in $candidatePayload) {
    if (Test-Path $item) {
        $payloadItems += $item
        Write-Host "  -> Included: $(Split-Path $item -Leaf)"
    } else {
        Write-Warning "Payload item missing (skipped): $item"
    }
}

Compress-Archive -Path $payloadItems -DestinationPath $payloadZip -Force
Write-Host "Payload archive created: $payloadZip ($([math]::Round((Get-Item $payloadZip).Length / 1MB, 2)) MB)"

# 6. Publish Installer_Builder into Setup_Package\PashaLab_Setup.exe via temp staging
Write-Host "--- 6. Building Standalone Setup_Package\PashaLab_Setup.exe ---"
$stageDir = Join-Path $env:TEMP "PashaLab_Installer_Stage"
if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue }
& $dotnet publish (Join-Path $installerBuilderDir "PashaLabInstaller.csproj") -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o $stageDir

$setupExe = Join-Path $stageDir "PashaLab_Setup.exe"
if (-not (Test-Path $setupExe)) {
    throw "Installer build failed: $setupExe not found!"
}

Copy-Item $setupExe -Destination (Join-Path $setupPackageDir "PashaLab_Setup.exe") -Force
Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue

# Sync installer copy to Desktop / Brain artifacts if directories exist
foreach ($dest in @($desktop, $desktopNative, (Join-Path $brainDir "installer"))) {
    if (Test-Path $dest) {
        Copy-Item (Join-Path $setupPackageDir "PashaLab_Setup.exe") -Destination (Join-Path $dest "PashaLab_Setup.exe") -Force -ErrorAction SilentlyContinue
    }
}
foreach ($dest in @($desktop, $desktopNative)) {
    if (Test-Path $dest) {
        Copy-Item (Join-Path $publishedDir "PashaLabsPro.exe") -Destination (Join-Path $dest "PashaLabsPro.exe") -Force -ErrorAction SilentlyContinue
    }
}

Write-Host "============================================================"
Write-Host "  BUILD COMPLETE!"
Write-Host "  App:       $(Join-Path $publishedDir 'PashaLabsPro.exe')"
Write-Host "  Setup:     $(Join-Path $setupPackageDir 'PashaLab_Setup.exe')"
Write-Host "  KeyGen:    $(Join-Path $keyGenCompiledDir 'PashaLab_KeyGen.exe')"
Write-Host "  Activator: $(Join-Path $activatorCompiledDir 'PashaLab_Activator.exe')"
Write-Host "============================================================"
