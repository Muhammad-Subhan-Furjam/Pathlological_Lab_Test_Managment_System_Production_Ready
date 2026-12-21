Add-Type -AssemblyName System.Drawing
$img = [System.Drawing.Image]::FromFile((Resolve-Path "PathoLabProCSharp\letterhead_bg.jpg"))
Write-Output "Image Width: $($img.Width), Height: $($img.Height), HRes: $($img.HorizontalResolution), VRes: $($img.VerticalResolution)"
$aspect = $img.Width / $img.Height
Write-Output "Image Aspect Ratio: $aspect"
$img.Dispose()

Write-Output "8.5 x 11.5 aspect ratio: $(8.5 / 11.5)"
Write-Output "A4 aspect ratio: $(210 / 297)"
Write-Output "Letter aspect ratio: $(8.5 / 11)"
