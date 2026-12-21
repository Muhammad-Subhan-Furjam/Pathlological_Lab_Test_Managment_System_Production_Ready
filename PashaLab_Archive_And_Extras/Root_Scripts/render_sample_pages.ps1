param(
    [string]$PdfPath = "reports\PashaLab_All_Tests_Letterhead_Report.pdf",
    [string]$OutputDir = "Generated_Sample_Reports",
    [string]$FilePrefix = "AllTests_Letterhead",
    [int[]]$PagesToRender = @(0, 1, 2, 3)
)

Add-Type -AssemblyName System.Runtime.WindowsRuntime
[Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime] | Out-Null
[Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime] | Out-Null

$asTaskGeneric = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.IsGenericMethod
} | Select-Object -First 1

$asTaskNonGeneric = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and -not $_.IsGenericMethod
} | Select-Object -First 1

function Await-Op($asyncOp, $type) {
    $asTask = $asTaskGeneric.MakeGenericMethod($type)
    $netTask = $asTask.Invoke($null, @($asyncOp))
    $netTask.Wait(-1) | Out-Null
    return $netTask.Result
}

function Await-Action($asyncAction) {
    $netTask = $asTaskNonGeneric.Invoke($null, @($asyncAction))
    $netTask.Wait(-1) | Out-Null
}

$fullPdfPath = [System.IO.Path]::GetFullPath($PdfPath)
$fullOutDir = [System.IO.Path]::GetFullPath($OutputDir)
if (-not (Test-Path $fullOutDir)) {
    [System.IO.Directory]::CreateDirectory($fullOutDir) | Out-Null
}

$file = Await-Op ([Windows.Storage.StorageFile]::GetFileFromPathAsync($fullPdfPath)) ([Windows.Storage.StorageFile])
$doc = Await-Op ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($file)) ([Windows.Data.Pdf.PdfDocument])

Write-Host "Total Pages in PDF: $($doc.PageCount)"

foreach ($idx in $PagesToRender) {
    if ($idx -lt $doc.PageCount) {
        $page = $doc.GetPage($idx)
        $outImgName = "${FilePrefix}_Page_$($idx + 1).png"
        $outImgPath = [System.IO.Path]::Combine($fullOutDir, $outImgName)

        $renderOptions = New-Object Windows.Data.Pdf.PdfPageRenderOptions
        $renderOptions.DestinationWidth = 1654
        $renderOptions.DestinationHeight = 2338

        $folder = Await-Op ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync($fullOutDir)) ([Windows.Storage.StorageFolder])
        $imgStorageFile = Await-Op ($folder.CreateFileAsync($outImgName, [Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile])
        $stream = Await-Op ($imgStorageFile.OpenAsync([Windows.Storage.FileAccessMode]::ReadWrite)) ([Windows.Storage.Streams.IRandomAccessStream])

        Await-Action ($page.RenderToStreamAsync($stream, $renderOptions))
        Await-Op ($stream.FlushAsync()) ([System.Boolean])
        $stream.Dispose()

        Write-Host "Rendered Page $($idx + 1) -> $outImgPath"
    }
}
