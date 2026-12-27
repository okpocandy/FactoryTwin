param(
    [string]$Player = 'Builds/FactoryTwin-Windows/Player/FactoryTwin.exe',
    [ValidateSet('Default', 'D3D11', 'D3D12')][string]$Graphics = 'Default',
    [ValidateSet(1280, 1600, 1920)][int]$Width = 1600
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$exe = (Resolve-Path -LiteralPath (Join-Path $root $Player)).Path
$captures = Join-Path (Split-Path -Parent $exe) 'Captures'
$artifacts = Join-Path $root 'Artifacts'
[void][IO.Directory]::CreateDirectory($artifacts)
$log = Join-Path $artifacts "export-$Graphics-$Width.log"
$before = @(Get-ChildItem -LiteralPath $captures -Directory -ErrorAction SilentlyContinue | ForEach-Object Name)
$height = [int]($Width * 9 / 16)
$options = @('-screen-width', $Width, '-screen-height', $height, '-screen-fullscreen', 0,
    '-logFile', ('"' + $log + '"'), '-exportPortfolio')
if ($Graphics -ne 'Default') { $options += "-force-$($Graphics.ToLowerInvariant())" }
$game = Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $options -PassThru
"Export test PID $($game.Id) | $Width x $height | $Graphics"
if (-not $game.WaitForExit(105000)) { throw "Player $($game.Id) did not exit. See $log" }
if ($game.ExitCode -ne 0) { throw "Exit code $($game.ExitCode). See $log" }
$events = Get-Content -LiteralPath $log -Raw
if ($events -notmatch 'FactoryTwin export completed: 15 images' -or $events -match '(?i)exception|fatal error|shader error|crash!!!') {
    throw "Incomplete export or runtime errors. See $log"
}
$created = @(Get-ChildItem -LiteralPath $captures -Directory | Where-Object { $before -notcontains $_.Name })
if ($created.Count -ne 1) { throw "Found $($created.Count) new capture directories" }
$folder = $created[0].FullName
$frames = Import-Csv -LiteralPath (Join-Path $folder 'frames.csv')
if ($frames.Count -ne 15 -or ($frames.file | Sort-Object -Unique).Count -ne 15) { throw 'Incomplete tour' }
foreach ($frame in $frames) {
    $image = [System.Drawing.Image]::FromFile((Join-Path $folder $frame.file))
    try {
        if ($image.Width -ne $Width -or $image.Height -ne $height) { throw "Size changed at $($frame.file)" }
    } finally { $image.Dispose() }
}
$products = Join-Path $folder 'products.csv'
$rows = Import-Csv -LiteralPath $products
$shipped = @($rows | Where-Object shipped_s)
$result = $frames | Where-Object screen -eq 'Summary'
$rejected = $rows | Where-Object unit_id -eq 'FT-0011'
if ($rows.Count -ne 18 -or $shipped.Count -ne 11 -or $result.shipped -ne '11' -or $result.good -ne '13' -or
    $result.quality_percent -ne '92' -or $rejected.inspection -ne 'NG' -or $rejected.shipped_s) {
    throw 'Product audit does not match first contract'
}
"PASS | exit $($game.ExitCode) | 15 PNGs | 18 started | 11 shipped | tick $($result.tick) | $folder"
Get-Content -LiteralPath (Join-Path $folder 'performance.txt')
"products.csv SHA256 $((Get-FileHash -LiteralPath $products).Hash)"
