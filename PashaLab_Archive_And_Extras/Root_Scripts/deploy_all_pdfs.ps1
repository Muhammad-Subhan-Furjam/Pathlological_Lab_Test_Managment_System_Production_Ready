$desktopSample = "C:\Users\Hurmet Fatima\OneDrive\Desktop\Sample reports"
if (-not (Test-Path $desktopSample)) {
    New-Item -ItemType Directory -Path $desktopSample -Force | Out-Null
}

$brain = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

# Copy images to brain
Copy-Item "Sample_Page_Previews\Sample_Letterhead_V3_Page_1.png" -Destination "$brain\Sample_Letterhead_V3_Page_1.png" -Force
Copy-Item "Sample_Page_Previews\AllTests_Receipt_V3_Page_1.png" -Destination "$brain\AllTests_Receipt_V3_Page_1.png" -Force
Copy-Item "Sample_Page_Previews\AllTests_Report_V3_Page_1.png" -Destination "$brain\AllTests_Report_V3_Page_1.png" -Force

# Copy all PDFs to brain and Desktop
$pdfFiles = @(
    "PashaLab_All_Tests_Letterhead_Report.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Report.pdf",
    "PashaLab_All_Tests_Letterhead_Receipt.pdf",
    "PashaLab_All_Tests_Without_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Letterhead_Report.pdf",
    "PashaLab_Sample_Without_Letterhead_Report.pdf",
    "PashaLab_Sample_Letterhead_Receipt.pdf",
    "PashaLab_Sample_Without_Letterhead_Receipt.pdf"
)

foreach ($f in $pdfFiles) {
    $src = "reports\$f"
    if (Test-Path $src) {
        Copy-Item $src -Destination "$brain\$f" -Force
        Copy-Item $src -Destination "$desktopSample\$f" -Force
        Write-Host "Copied $f"
    }
}

Write-Host "All files deployed successfully."
