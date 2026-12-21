$outDir = "Sample_Page_Previews"
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

# Render Sample Letterhead Report Page 1
& .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_Sample_Letterhead_Report.pdf" -OutputDir $outDir -FilePrefix "Sample_Letterhead_V3" -PagesToRender @(0)

# Render All Tests Receipt Page 1
& .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Letterhead_Receipt.pdf" -OutputDir $outDir -FilePrefix "AllTests_Receipt_V3" -PagesToRender @(0)

# Render All Tests Report Page 1
& .\render_sample_pages.ps1 -PdfPath "reports\PashaLab_All_Tests_Letterhead_Report.pdf" -OutputDir $outDir -FilePrefix "AllTests_Report_V3" -PagesToRender @(0)

Write-Host "V3 Previews rendered successfully."
