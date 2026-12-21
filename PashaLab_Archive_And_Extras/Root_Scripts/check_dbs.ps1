Add-Type -AssemblyName System.Data
$connStr1 = "Data Source=PathoLabProCSharp\patholab.db"
$connStr2 = "Data Source=dist\patholab.db"
Write-Host "Files exist:" (Test-Path 'PathoLabProCSharp\patholab.db') (Test-Path 'dist\patholab.db')
