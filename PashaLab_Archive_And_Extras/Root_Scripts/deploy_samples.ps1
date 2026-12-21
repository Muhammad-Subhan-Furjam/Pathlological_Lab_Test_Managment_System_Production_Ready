$desktopSample = "C:\Users\Hurmet Fatima\OneDrive\Desktop\Sample reports"
if (-not (Test-Path $desktopSample)) {
    New-Item -ItemType Directory -Path $desktopSample -Force | Out-Null
}

$brain = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

Copy-Item "Sample_Page_Previews\Sample_WithoutLetterhead_V2_Page_1.png" -Destination "$brain\Sample_WithoutLetterhead_V2_Page_1.png" -Force
Copy-Item "reports\PashaLab_Sample_Letterhead_Report.pdf" -Destination "$brain\PashaLab_Sample_Letterhead_Report.pdf" -Force
Copy-Item "reports\PashaLab_Sample_Without_Letterhead_Report.pdf" -Destination "$brain\PashaLab_Sample_Without_Letterhead_Report.pdf" -Force

Copy-Item "reports\PashaLab_Sample_Letterhead_Report.pdf" -Destination "$desktopSample\PashaLab_Sample_Letterhead_Report.pdf" -Force
Copy-Item "reports\PashaLab_Sample_Without_Letterhead_Report.pdf" -Destination "$desktopSample\PashaLab_Sample_Without_Letterhead_Report.pdf" -Force

Write-Host "Deployed sample reports to brain and Desktop successfully."
