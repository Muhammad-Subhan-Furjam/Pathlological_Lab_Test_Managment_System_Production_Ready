$desktopSample = "C:\Users\Hurmet Fatima\OneDrive\Desktop\Sample reports"
if (-not (Test-Path $desktopSample)) {
    New-Item -ItemType Directory -Path $desktopSample -Force | Out-Null
}

$brain = "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779"

Copy-Item "PashaLab_Official_Rate_And_Reference_List.xlsx" -Destination "$brain\PashaLab_Official_Rate_And_Reference_List.xlsx" -Force
Copy-Item "PashaLab_Official_Rate_And_Reference_List.xlsx" -Destination "$desktopSample\PashaLab_Official_Rate_And_Reference_List.xlsx" -Force

Write-Host "Deployed xlsx to brain and Desktop successfully."
