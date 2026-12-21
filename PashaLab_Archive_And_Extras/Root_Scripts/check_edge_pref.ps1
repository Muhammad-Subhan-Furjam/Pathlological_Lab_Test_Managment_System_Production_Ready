$prefPath = "C:\Users\Hurmet Fatima\AppData\Local\Microsoft\Edge\User Data\Default\Preferences"
if (Test-Path $prefPath) {
    $content = Get-Content -LiteralPath $prefPath -Raw
    $json = ConvertFrom-Json $content
    if ($json.printing) {
        Write-Host "Printing node found:"
        $json.printing | ConvertTo-Json -Depth 6
    } else {
        Write-Host "No printing node in Edge Preferences yet."
    }
}
