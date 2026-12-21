$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$brainDir = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

# 1. Copy both PDFs to Desktop and Brain directory
Copy-Item "reports\PashaLab_All_Tests_Letterhead_Report.pdf" -Destination (Join-Path $desktop "PashaLab_All_Tests_Letterhead_Report.pdf") -Force
Copy-Item "reports\PashaLab_All_Tests_Without_Letterhead_Report.pdf" -Destination (Join-Path $desktop "PashaLab_All_Tests_Without_Letterhead_Report.pdf") -Force

Copy-Item "reports\PashaLab_All_Tests_Letterhead_Report.pdf" -Destination (Join-Path $brainDir "PashaLab_All_Tests_Letterhead_Report.pdf") -Force
Copy-Item "reports\PashaLab_All_Tests_Without_Letterhead_Report.pdf" -Destination (Join-Path $brainDir "PashaLab_All_Tests_Without_Letterhead_Report.pdf") -Force

# 2. Render first 3 pages and the final page of All Tests Letterhead Report to PNG
powershell -ExecutionPolicy Bypass -File .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Letterhead_Report.pdf" -OutputDir "Generated_Sample_Reports" -FilePrefix "AllTests_Letterhead" -PagesToRender @(0, 1, 2)

# Copy rendered PNGs to brain dir
Get-ChildItem -Path "Generated_Sample_Reports" -Filter "AllTests_Letterhead_Page_*.png" | ForEach-Object {
    Copy-Item $_.FullName -Destination (Join-Path $brainDir $_.Name) -Force
}

# 3. Open the PDF on the user's screen
$desktopPdf = Join-Path $desktop "PashaLab_All_Tests_Letterhead_Report.pdf"
if (Test-Path $desktopPdf) {
    Start-Process -FilePath $desktopPdf
}

Write-Host "All Tests reports prepared and opened successfully!"
