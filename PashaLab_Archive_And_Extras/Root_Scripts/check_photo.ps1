Add-Type -AssemblyName System.Drawing
$img = [System.Drawing.Image]::FromFile((Resolve-Path "C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779\.user_uploaded\media_1795516871857_bdf8292d.jpg"))
Write-Output "Photo Width: $($img.Width), Height: $($img.Height)"
$img.Dispose()
