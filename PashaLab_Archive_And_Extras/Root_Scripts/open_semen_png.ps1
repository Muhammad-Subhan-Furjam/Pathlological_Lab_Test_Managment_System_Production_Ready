$desktop = "C:\Users\Hurmet Fatima\OneDrive\Desktop"
$brain = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

Copy-Item "Generated_Sample_Reports\Semen_Test_Final_Letterhead_Page_1.png" -Destination (Join-Path $desktop "PashaLab_Semen_Analysis_Letterhead.png") -Force
Copy-Item "Generated_Sample_Reports\Semen_Test_Final_Without_Letterhead_Page_1.png" -Destination (Join-Path $desktop "PashaLab_Semen_Analysis_Without_Letterhead.png") -Force
Copy-Item "reports\PashaLab_Semen_Test_Letterhead_Report.pdf" -Destination (Join-Path $desktop "PashaLab_Semen_Test_Letterhead_Report.pdf") -Force
Copy-Item "reports\PashaLab_Semen_Test_Without_Letterhead_Report.pdf" -Destination (Join-Path $desktop "PashaLab_Semen_Test_Without_Letterhead_Report.pdf") -Force

Copy-Item "Generated_Sample_Reports\Semen_Test_Final_Letterhead_Page_1.png" -Destination (Join-Path $brain "Semen_Test_Letterhead_Page_1.png") -Force
Copy-Item "Generated_Sample_Reports\Semen_Test_Final_Without_Letterhead_Page_1.png" -Destination (Join-Path $brain "Semen_Test_Without_Letterhead_Page_1.png") -Force
Copy-Item "reports\PashaLab_Semen_Test_Letterhead_Report.pdf" -Destination (Join-Path $brain "PashaLab_Semen_Test_Letterhead_Report.pdf") -Force
Copy-Item "reports\PashaLab_Semen_Test_Without_Letterhead_Report.pdf" -Destination (Join-Path $brain "PashaLab_Semen_Test_Without_Letterhead_Report.pdf") -Force

Start-Process (Join-Path $desktop "PashaLab_Semen_Analysis_Letterhead.png")

Write-Host "Files copied and Semen Analysis PNG opened on Desktop!"
