$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$brainDir = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"
$dotnet = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\dotnet\dotnet.exe"

Write-Host "--- 0. Regenerating All Sample Reports & Receipts via dotnet run ---"
& $dotnet run --project "SampleReportGenerator\SampleReportGenerator.csproj"

Write-Host "--- 1. Rendering All Tests Letterhead Report PDF to PNG ---"
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Letterhead_Report.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "AllTests_Letterhead" -PagesToRender @(0)

Write-Host "--- 2. Rendering All Tests Letterhead Receipt PDF to PNG ---"
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Letterhead_Receipt.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "AllTests_Letterhead_Receipt" -PagesToRender @(0)

Write-Host "--- 3. Rendering All Tests Without-Letterhead Receipt PDF to PNG ---"
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Without_Letterhead_Receipt.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "AllTests_Without_Letterhead_Receipt" -PagesToRender @(0)

Write-Host "--- 4. Rendering Semen Analysis Letterhead PDF to PNG ---"
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_Semen_Test_Letterhead_Report.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "Semen_Test_Letterhead" -PagesToRender @(0)

Write-Host "--- 4b. Rendering HbA1c Single Test Letterhead PDF to PNG ---"
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_Single_Test_Letterhead_Report.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "HbA1c_Single_Test_Letterhead" -PagesToRender @(0)

Write-Host "--- 5. Copying images and PDFs to Brain Directory and Sample Reports Folder ---"
Stop-Process -Name "Photos" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 500

$desktopSampleDir = Join-Path $desktop "Sample reports"
if (-not (Test-Path $desktopSampleDir)) {
    New-Item -ItemType Directory -Path $desktopSampleDir | Out-Null
}

$workspaceSampleDir = Join-Path (Get-Location) "Sample reports"
if (-not (Test-Path $workspaceSampleDir)) {
    New-Item -ItemType Directory -Path $workspaceSampleDir | Out-Null
}

$desktopPreviewDir = Join-Path $desktopSampleDir "Previews"
if (-not (Test-Path $desktopPreviewDir)) {
    New-Item -ItemType Directory -Path $desktopPreviewDir | Out-Null
}

$copyFiles = @(
    "reports\PashaLab_All_Tests_Letterhead_Report.pdf",
    "reports\PashaLab_All_Tests_Without_Letterhead_Report.pdf",
    "reports\PashaLab_All_Tests_Letterhead_Receipt.pdf",
    "reports\PashaLab_All_Tests_Without_Letterhead_Receipt.pdf",
    "reports\PashaLab_Sample_Letterhead_Receipt.pdf",
    "reports\PashaLab_Sample_Without_Letterhead_Receipt.pdf",
    "reports\PashaLab_Sample_Letterhead_Report.pdf",
    "reports\PashaLab_Sample_Without_Letterhead_Report.pdf",
    "reports\PashaLab_Semen_Test_Letterhead_Report.pdf",
    "reports\PashaLab_Semen_Test_Without_Letterhead_Report.pdf",
    "reports\PashaLab_Single_Test_Letterhead_Report.pdf",
    "reports\PashaLab_Single_Test_Without_Letterhead_Report.pdf",
    "reports\PashaLab_HbA1c_Letterhead_Report.pdf",
    "reports\PashaLab_HbA1c_Without_Letterhead_Report.pdf"
)

foreach ($f in $copyFiles) {
    if (Test-Path $f) {
        Copy-Item $f -Destination (Join-Path $brainDir (Split-Path $f -Leaf)) -Force
        Copy-Item $f -Destination (Join-Path $desktopSampleDir (Split-Path $f -Leaf)) -Force
        Copy-Item $f -Destination (Join-Path $workspaceSampleDir (Split-Path $f -Leaf)) -Force
        Write-Host "Copied $f to 'Sample reports'."
    }
}

$copyImages = @(
    "Generated_Sample_Reports\AllTests_Letterhead_Page_1.png",
    "Generated_Sample_Reports\AllTests_Letterhead_Receipt_Page_1.png",
    "Generated_Sample_Reports\AllTests_Without_Letterhead_Receipt_Page_1.png",
    "Generated_Sample_Reports\HbA1c_Single_Test_Letterhead_Page_1.png",
    "Generated_Sample_Reports\Semen_Test_Letterhead_Page_1.png"
)

foreach ($img in $copyImages) {
    if (Test-Path $img) {
        Copy-Item $img -Destination (Join-Path $brainDir (Split-Path $img -Leaf)) -Force
        Copy-Item $img -Destination (Join-Path $desktopPreviewDir (Split-Path $img -Leaf)) -Force
        Write-Host "Copied $img to Brain and Previews."
    }
}

Write-Host "--- 6. Stopping old PashaLabsPro process and re-publishing executable ---"
Get-Process -Name "PashaLabsPro" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

& $dotnet publish PathoLabProCSharp\PathoLabProCSharp.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist

if (Test-Path "dist\PashaLabsPro.exe") {
    Copy-Item "dist\PashaLabsPro.exe" -Destination (Join-Path $desktop "PashaLabsPro.exe") -Force
    Copy-Item "dist\PashaLabsPro.exe" -Destination "Client_Release\PashaLabsPro.exe" -Force
    Write-Host "Updated desktop executable."
    powershell -ExecutionPolicy Bypass -File .\launch_task.ps1
}
else {
    Write-Error "Build failed: dist\PashaLabsPro.exe not found!"
}

Write-Host "--- ALL TASKS COMPLETED SUCCESSFULLY ---"
