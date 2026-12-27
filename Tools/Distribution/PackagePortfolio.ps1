# Keep source screenshots untouched. Use full-resolution JPEG streams only inside the shareable PDF.
param([string]$Python = 'python', [switch]$PdfOnly)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$evidence = Join-Path $root 'Docs/Evidence'
$cache = Join-Path $root 'tmp/pdfs/embedded'
[void][IO.Directory]::CreateDirectory($cache)
$codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$params = [Drawing.Imaging.EncoderParameters]::new(1)
$params.Param[0] = [Drawing.Imaging.EncoderParameter]::new([Drawing.Imaging.Encoder]::Quality, [long]94)
try {
    foreach ($shot in Get-ChildItem -LiteralPath $evidence -Filter '*.png' -File) {
        $image = [Drawing.Image]::FromFile($shot.FullName)
        try { $image.Save((Join-Path $cache ($shot.BaseName + '.jpg')), $codec, $params) }
        finally { $image.Dispose() }
    }
} finally { $params.Dispose() }
& $Python (Join-Path $PSScriptRoot 'Portfolio.py') --compact
if ($LASTEXITCODE -ne 0) { throw 'PDF composition failed' }
if ($PdfOnly) { return }
$builds = Join-Path $root 'Builds'
$bundle = Join-Path $builds 'FactoryTwin-Portfolio.zip'
$assets = @((Join-Path $root 'output/pdf/FactoryTwin-Portfolio.pdf'),
    (Join-Path $builds 'FactoryTwin-Tour.mp4'), (Join-Path $builds 'FactoryTwin-Tour.srt'), $evidence)
Compress-Archive -LiteralPath $assets -DestinationPath $bundle -CompressionLevel Fastest -Force
$archive = [IO.Compression.ZipFile]::OpenRead($bundle)
try {
    $sources = @{}
    foreach ($item in $assets) {
        if ($item -eq $evidence) {
            foreach ($file in Get-ChildItem -LiteralPath $evidence -File) {
                $sources['Evidence/' + $file.Name] = $file.FullName
            }
        } else { $sources[(Split-Path -Leaf $item)] = $item }
    }
    foreach ($entry in $archive.Entries) {
        if (-not $entry.Name) { continue }
        $key = $entry.FullName.Replace('\','/')
        if (-not $sources.ContainsKey($key)) { throw "Unexpected entry $key" }
        $stream = $entry.Open()
        try { $digest = (Get-FileHash -InputStream $stream).Hash }
        finally { $stream.Dispose() }
        if ($digest -ne (Get-FileHash -LiteralPath $sources[$key]).Hash) { throw "Archive mismatch for $key" }
        $sources.Remove($key)
    }
    if ($sources.Count) { throw "Missing entries $($sources.Keys)" }
    "Verified $($archive.Entries.Count) portfolio entries."
} finally { $archive.Dispose() }
Get-FileHash -LiteralPath $bundle | Format-List Path, Hash
