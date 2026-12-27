param([string] $FFmpeg = 'ffmpeg')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$source = Join-Path $root 'Artifacts/FactoryTwin-Raw.mp4'
$captions = Join-Path $root 'Docs/FactoryTwin-Tour.srt'
$build = Join-Path $root 'Builds'
$movie = Join-Path $build 'FactoryTwin-Tour.mp4'
if (-not (Test-Path -LiteralPath $source)) { throw 'Run RecordTour.Run in the editor first.' }
[void][System.IO.Directory]::CreateDirectory($build)

# Unity's capture has limited-range HD samples without a primaries tag.
# Copy the encoded pictures, mark Rec.709 and set the level of the recorded machinery track.
# MediaEncoder begins the picture track one frame after the first audio sample.
& $FFmpeg -hide_banner -loglevel error -y -itsoffset -0.033333 -i $source -i $source -i $captions `
    -t 60 -map 0:v:0 -map 1:a:0 -map 2:s:0 -c:s mov_text -metadata:s:s:0 language=kor -disposition:s:0 0 `
    -c:v copy -bsf:v 'h264_metadata=colour_primaries=1:transfer_characteristics=1:matrix_coefficients=1:video_full_range_flag=0' `
    -color_primaries bt709 -color_trc bt709 -colorspace bt709 -color_range tv `
    -c:a aac -b:a 192k -af 'volume=13dB,afade=t=in:st=0:d=0.25,afade=t=out:st=59.4:d=0.6' `
    -movflags '+faststart+write_colr' $movie
if ($LASTEXITCODE) { throw "FFmpeg encoding failed ($LASTEXITCODE)" }
& $FFmpeg -hide_banner -loglevel error -xerror -i $movie -f null -
if ($LASTEXITCODE) { throw "Decode verification failed ($LASTEXITCODE)" }
Copy-Item -LiteralPath $captions -Destination $build
Get-Item -LiteralPath $movie | Select-Object FullName, Length
