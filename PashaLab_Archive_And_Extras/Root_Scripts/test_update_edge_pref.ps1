param(
    [string]$PaperSize = "A4",
    [int]$Scale = 102,
    [string]$IsColorStr = "true"
)
$IsColor = [System.Convert]::ToBoolean($IsColorStr)

$prefPath = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\Edge\User Data\Default\Preferences"
if (-not (Test-Path $prefPath)) {
    Write-Host "Edge preferences file not found at $prefPath"
    exit
}

$raw = Get-Content -LiteralPath $prefPath -Raw
$json = ConvertFrom-Json $raw

if (-not $json.printing) {
    $json | Add-Member -MemberType NoteProperty -Name "printing" -Value ([PSCustomObject]@{})
}
if (-not $json.printing.print_preview_sticky_settings) {
    $json.printing | Add-Member -MemberType NoteProperty -Name "print_preview_sticky_settings" -Value ([PSCustomObject]@{})
}

$existingAppState = $json.printing.print_preview_sticky_settings.appState
$appObj = if ($existingAppState) { ConvertFrom-Json $existingAppState } else { [PSCustomObject]@{} }

# Update settings
$appObj | Add-Member -Force -MemberType NoteProperty -Name "version" -Value 2
$appObj | Add-Member -Force -MemberType NoteProperty -Name "scalingType" -Value 3
$appObj | Add-Member -Force -MemberType NoteProperty -Name "scaling" -Value "$Scale"
$appObj | Add-Member -Force -MemberType NoteProperty -Name "isColorEnabled" -Value $IsColor

$mediaSizeObj = [PSCustomObject]@{
    height_microns = 297000
    width_microns = 210000
    name = "ISO_A4"
    custom_display_name = "A4"
}
$appObj | Add-Member -Force -MemberType NoteProperty -Name "mediaSize" -Value $mediaSizeObj

$json.printing.print_preview_sticky_settings.appState = ($appObj | ConvertTo-Json -Compress)

$updatedRaw = $json | ConvertTo-Json -Depth 32
Set-Content -LiteralPath $prefPath -Value $updatedRaw -Encoding UTF8

Write-Host "Successfully updated Edge printing preferences: Paper=$PaperSize, Scale=$Scale%, IsColor=$IsColor"
