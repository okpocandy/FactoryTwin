# Package only the locally built desktop player, the loopback simulator and the Korean guide.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$directory = Join-Path $root 'Builds/FactoryTwin-Windows'
$destination = Join-Path $root 'Builds/FactoryTwin-Windows.zip'
$required = @('Player/FactoryTwin.exe', 'Player/UnityPlayer.dll', 'Player/FactoryTwin_Data/Managed/Assembly-CSharp.dll',
    'Server/FactoryTwin.Server.exe', 'Server/FactoryTwin.Server.runtimeconfig.json', 'Server/coreclr.dll')
foreach ($name in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $directory $name) -PathType Leaf)) { throw "Missing $name" }
}
Copy-Item -LiteralPath (Join-Path $root 'Docs/PLAY.txt') -Destination $directory
$files = @(Get-Item -LiteralPath (Join-Path $directory 'PLAY.txt'))
# Include the original notices from the exact runtime packs resolved for this server.
$licenses = Join-Path $directory 'Licenses'
[void][IO.Directory]::CreateDirectory($licenses)
$font = Join-Path $root 'Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt'
$files += Copy-Item -LiteralPath $font -Destination $licenses -PassThru
$assets = Get-Content -Raw -LiteralPath (Join-Path $root 'Server/FactoryTwin.Server/obj/project.assets.json') | ConvertFrom-Json
$server = Get-Content -Raw -LiteralPath (Join-Path $directory 'Server/FactoryTwin.Server.runtimeconfig.json') | ConvertFrom-Json
foreach ($framework in $server.runtimeOptions.includedFrameworks) {
    $id = $framework.name.ToLowerInvariant() + '.runtime.win-x64/' + $framework.version
    $pack = $assets.packageFolders.PSObject.Properties.Name | ForEach-Object { Join-Path $_ $id } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Container } | Select-Object -First 1
    if (-not $pack) { throw "Publish the Windows server to restore runtime pack $id" }
    foreach ($notice in 'LICENSE.txt','THIRD-PARTY-NOTICES.txt') {
        $name = $framework.name + '-' + $notice
        $files += Copy-Item -LiteralPath (Join-Path $pack $notice) -Destination (Join-Path $licenses $name) -PassThru
    }
}
foreach ($section in 'Player', 'Server') {
    $files += Get-ChildItem -LiteralPath (Join-Path $directory $section) -Recurse -File |
        Where-Object { $_.FullName -notmatch '[/\\](Captures|[^/\\]*BackUpThisFolder[^/\\]*|[^/\\]*BurstDebugInformation[^/\\]*)[/\\]' -and
            $_.Extension -notin @('.pdb','.log','.tmp') }
}
$stream = [IO.File]::Open($destination, [IO.FileMode]::Create, [IO.FileAccess]::Write)
try {
    $archive = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($file in $files) {
            $relative = $file.FullName.Substring($directory.Length + 1).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $relative, [IO.Compression.CompressionLevel]::Optimal)
        }
    } finally { $archive.Dispose() }
} finally { $stream.Dispose() }

$reference = [IO.Compression.ZipFile]::OpenRead($destination)
try {
    if ($reference.Entries.Count -ne $files.Count) { throw 'Archive entry count mismatch' }
    foreach ($item in $reference.Entries) {
        $local = Join-Path $directory $item.FullName
        $entry = $item.Open()
        try { $inside = (Get-FileHash -InputStream $entry -Algorithm SHA256).Hash }
        finally { $entry.Dispose() }
        if ($inside -ne (Get-FileHash -LiteralPath $local -Algorithm SHA256).Hash) {
            throw "Archive mismatch for $local"
        }
    }
    "Verified $($reference.Entries.Count) archived files."
} finally { $reference.Dispose() }
Get-FileHash -LiteralPath $destination -Algorithm SHA256 | Format-List Path, Hash
