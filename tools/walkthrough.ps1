# Maintainer utility. Requires a test build and FFmpeg. No real desktop or user input.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    & .\build\Checks.exe --walkthrough
    if ($LASTEXITCODE) { throw "Could not draw the practice walkthrough" }
    foreach ($lang in @('en','zh')) {
        $list = "build/tour-$lang/frames.txt"
        $filter = 'fps=10,split[a][b];[a]palettegen=stats_mode=full:max_colors=256[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle'
        & ffmpeg.exe -v error -nostdin -y -f concat -safe 1 -i $list -filter_complex $filter -loop 0 "docs/brand/replay-$lang.gif"
        if ($LASTEXITCODE) { throw "Could not encode $lang walkthrough" }
    }
} finally { Pop-Location }
