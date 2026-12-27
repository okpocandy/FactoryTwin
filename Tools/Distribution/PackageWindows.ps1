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
