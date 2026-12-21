Add-Type -AssemblyName System.Drawing
$b = New-Object System.Drawing.Bitmap("C:\Users\Hurmet Fatima\.gemini\antigravity\brain\e1e3d691-67a5-42df-92f4-f7cb1f0e2779\.user_uploaded\media_1795516871857_bdf8292d.jpg")

# Find top edge of white paper around center X
$midX = [int]($b.Width / 2)
$topY = 0
for ($y = 0; $y -lt 300; $y++) {
    $c = $b.GetPixel($midX, $y)
    # Background tile is dark/gray, paper is white/light
    if ($c.R -gt 200 -and $c.G -gt 200 -and $c.B -gt 200) {
        $topY = $y
        break
    }
}

# Find bottom edge of white paper around center X
$bottomY = $b.Height - 1
for ($y = $b.Height - 1; $y -gt 500; $y--) {
    $c = $b.GetPixel($midX, $y)
    if ($c.R -gt 200 -and $c.G -gt 200 -and $c.B -gt 200) {
        $bottomY = $y
        break
    }
}

# Find left edge of white paper around mid Y
$midY = [int](($topY + $bottomY) / 2)
$leftX = 0
for ($x = 0; $x -lt 200; $x++) {
    $c = $b.GetPixel($x, $midY)
    if ($c.R -gt 200 -and $c.G -gt 200 -and $c.B -gt 200) {
        $leftX = $x
        break
    }
}

# Find right edge of white paper around mid Y
$rightX = $b.Width - 1
for ($x = $b.Width - 1; $x -gt 350; $x--) {
    $c = $b.GetPixel($x, $midY)
    if ($c.R -gt 200 -and $c.G -gt 200 -and $c.B -gt 200) {
        $rightX = $x
        break
    }
}

$paperW = $rightX - $leftX
$paperH = $bottomY - $topY
$ratio = $paperW / $paperH

Write-Output "Detected Paper: Left=$leftX, Right=$rightX, Top=$topY, Bottom=$bottomY"
Write-Output "Paper Width px: $paperW, Height px: $paperH, Ratio: $ratio"
Write-Output "A4 Ratio: $(210/297)"
Write-Output "8.5x11.5 Ratio: $(8.5/11.5)"
Write-Output "Letter Ratio: $(8.5/11)"
$b.Dispose()
