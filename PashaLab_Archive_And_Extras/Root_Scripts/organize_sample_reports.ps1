$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$sampleDir = Join-Path $desktop "Sample reports"
if (-not (Test-Path $sampleDir)) {
    New-Item -ItemType Directory -Path $sampleDir | Out-Null
}

$workspaceSampleDir = Join-Path (Get-Location) "Sample reports"
if (-not (Test-Path $workspaceSampleDir)) {
    New-Item -ItemType Directory -Path $workspaceSampleDir | Out-Null
}

# List of latest report files from reports\
$latestReports = Get-ChildItem "reports" -Filter "PashaLab*.pdf"

foreach ($r in $latestReports) {
    Copy-Item $r.FullName -Destination (Join-Path $sampleDir $r.Name) -Force
    Copy-Item $r.FullName -Destination (Join-Path $workspaceSampleDir $r.Name) -Force
    Write-Host "Placed latest report in 'Sample reports': $($r.Name)"
}

# Also copy latest preview PNGs into a Previews folder inside Sample reports
$previewDir = Join-Path $sampleDir "Previews"
if (-not (Test-Path $previewDir)) {
    New-Item -ItemType Directory -Path $previewDir | Out-Null
}
$pngs = @(
    "Generated_Sample_Reports\AllTests_Letterhead_Page_1.png",
    "Generated_Sample_Reports\AllTests_Letterhead_Receipt_Page_1.png",
    "Generated_Sample_Reports\AllTests_Without_Letterhead_Receipt_Page_1.png",
    "Generated_Sample_Reports\HbA1c_Single_Test_Letterhead_Page_1.png",
    "Generated_Sample_Reports\Semen_Test_Letterhead_Page_1.png"
)
foreach ($p in $pngs) {
    if (Test-Path $p) {
        Copy-Item $p -Destination (Join-Path $previewDir (Split-Path $p -Leaf)) -Force
        Write-Host "Placed preview in 'Sample reports\Previews': $(Split-Path $p -Leaf)"
    }
}

# Now clean up loose sample report PDFs and loose preview PNGs from Desktop root
$looseDesktopFiles = @(
    "PashaLab_All_Tests_Letterhead_Receipt.pdf",
    "PashaLab_All_Tests_Letterhead_Report.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Receipt.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Report.pdf",
    "PashaLab_Sample_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Letterhead_Report.pdf",
    "PashaLab_Sample_Without_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Without_Letterhead_Report.pdf",
    "PashaLab_Semen_Test_Letterhead_Report.pdf",
    "PashaLab_Semen_Test_Without_Letterhead_Report.pdf",
    "PashaLab_Single_Test_Letterhead_Report.pdf",
    "PashaLab_Single_Test_Without_Letterhead_Report.pdf",
    "AllTests_Letterhead_Page_1.png",
    "AllTests_Letterhead_Receipt_Page_1.png",
    "AllTests_Without_Letterhead_Receipt_Page_1.png",
    "PashaLab_Semen_Analysis_Letterhead.png",
    "PashaLab_Semen_Analysis_Without_Letterhead.png",
    "Semen_Test_Letterhead_Page_1.png"
)

foreach ($f in $looseDesktopFiles) {
    $target = Join-Path $desktop $f
    if (Test-Path $target) {
        Remove-Item $target -Force -ErrorAction SilentlyContinue
        Write-Host "Removed loose desktop file: $f"
    }
}

# Also clean up loose sample report PDFs from workspace root
$looseWorkspaceFiles = @(
    "PashaLab_All_Tests_Letterhead_Receipt.pdf",
    "PashaLab_All_Tests_Letterhead_Report.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Receipt.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Report.pdf",
    "PashaLab_Letterhead_Report_Sample.pdf",
    "PashaLab_Sample_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Letterhead_Report.pdf",
    "PashaLab_Sample_Without_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Without_Letterhead_Report.pdf",
    "PashaLab_Semen_Test_Letterhead_Report.pdf",
    "PashaLab_Semen_Test_Without_Letterhead_Report.pdf",
    "PashaLab_Single_Test_Letterhead_Report.pdf",
    "PashaLab_Single_Test_Without_Letterhead_Report.pdf",
    "Sample_PashaLab_Receipt.pdf",
    "Sample_PashaLab_Report.pdf"
)

foreach ($f in $looseWorkspaceFiles) {
    if (Test-Path $f) {
        Remove-Item $f -Force -ErrorAction SilentlyContinue
        Write-Host "Removed loose workspace file: $f"
    }
}

Write-Host "--- Successfully organized all latest reports into 'Sample reports' ---"
