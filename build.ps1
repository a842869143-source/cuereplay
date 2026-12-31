[CmdletBinding()]
param(
    [switch] $Test,
    [switch] $Render,
    [switch] $Clips,
    [switch] $Probe,
    [switch] $Package
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
function Assert-LastTool([string]$operation) {
    if ($LASTEXITCODE -ne 0) { throw "$operation failed, exit code $LASTEXITCODE" }
}
if (-not [Environment]::Is64BitProcess -or [Environment]::OSVersion.Platform -ne 'Win32NT') {
    throw 'Use a 64-bit PowerShell on Windows.'
}
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $fx 'csc.exe'
    $metadata = Join-Path $env:WINDIR 'System32\WinMetadata'
    $build = Join-Path $PSScriptRoot 'build'
    $null = New-Item -ItemType Directory -Path $build -Force
    $common = @('/nologo','/platform:x64','/codepage:65001','/warn:4','/warnaserror+','/optimize+')
    & $compiler @common /r:System.Drawing.dll /out:build\Icon.exe tools\Icon.cs
    Assert-LastTool 'Icon compiler'
    & .\build\Icon.exe
    Assert-LastTool 'Icon generation'
    $references = @('/r:System.Runtime.dll','/r:System.Runtime.InteropServices.WindowsRuntime.dll',
        '/r:System.Runtime.WindowsRuntime.dll','/r:System.Collections.dll','/r:System.Threading.Tasks.dll',
        '/r:System.Runtime.Extensions.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Xaml.dll')
    foreach ($item in @('Foundation','Graphics','Storage','System','Media','Globalization')) {
        $file = Join-Path $metadata "Windows.$item.winmd"
        if (-not (Test-Path -LiteralPath $file)) { throw "Missing Windows metadata file $file" }
        $references += "/r:$file"
    }
    foreach ($item in @('WindowsBase','PresentationFramework','PresentationCore','System.Speech','UIAutomationProvider','UIAutomationTypes')) {
        $references += "/r:$fx\WPF\$item.dll"
    }
    $resources = @('/resource:src\UI\Theme.xaml,Theme.xaml','/resource:src\UI\Main.xaml,Main.xaml',
        '/resource:src\UI\Markup.xaml,Markup.xaml',
        '/resource:src\UI\WordSearch.xaml,WordSearch.xaml',
        '/resource:src\UI\StepWindow.xaml,StepWindow.xaml','/resource:src\Replay\Steps.html,Steps.html',
        '/resource:src\UI\StepReference.xaml,StepReference.xaml',
        '/resource:src\UI\Playback.xaml,Playback.xaml',
        '/resource:src\UI\Inspector.xaml,Inspector.xaml','/resource:src\UI\Bar.xaml,Bar.xaml','/resource:build\Logo.png,Logo.png',
        '/resource:docs\art\canyon.jpg,Canyon.jpg',
        '/win32icon:build\CueReplay.ico','/win32manifest:src\app.manifest')
    $sources = @(Get-ChildItem -LiteralPath 'src' -Filter '*.cs' -File -Recurse |
        Sort-Object FullName | ForEach-Object FullName)
    & $compiler @common @references @resources /target:winexe /out:build\CueReplay.exe @sources
    Assert-LastTool 'CueReplay compiler'
    Write-Output "Built $build\CueReplay.exe"

    if ($Test -or $Render -or $Clips -or $Probe -or $Package) {
        & $compiler @common @references @resources /define:CUEREPLAY_TEST /target:exe /main:CueReplay.Checks /out:build\Checks.exe @sources tests\*.cs
        Assert-LastTool 'Check compiler'
        if ($Render) { & .\build\Checks.exe --render } else { & .\build\Checks.exe }
        Assert-LastTool 'Core checks'
    }
    if ($Clips) {
        $short = Join-Path $build 'fixtures\test-5s.mp4'
        $long = Join-Path $build 'fixtures\test-20s.mp4'
        & ffmpeg.exe -nostdin -y -hide_banner -loglevel error -f lavfi -i 'testsrc2=s=960x540:rate=24:duration=5' -an -c:v libx264 -preset veryfast -crf 21 -movflags '+faststart' $short
        Assert-LastTool 'Synthetic video'
        & ffmpeg.exe -nostdin -y -hide_banner -loglevel error -stream_loop 3 -i $short -an -c copy $long
        Assert-LastTool 'Long synthetic video'
        & .\build\Checks.exe --clips $short $long
        Assert-LastTool 'Clip checks'
    }
    if ($Probe) {
        & .\build\Checks.exe --windows
        Assert-LastTool 'Native window and shortcut check'
        & .\build\Checks.exe --sound
        Assert-LastTool 'Synthesis and silent audio test'
        & .\build\Checks.exe --desktop --long
        Assert-LastTool 'Live capture of the synthetic test window'
    }
    if ($Package) {
        & node tests\docs.cjs
        Assert-LastTool 'Release version and guide links'
        & node --check docs\play.js
        Assert-LastTool 'Practice script syntax'
        & node tools\offline.cjs
        Assert-LastTool 'Offline practice'
        $utf8Bom = New-Object System.Text.UTF8Encoding($true)
        $intro = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'START-HERE.txt'))
        [IO.File]::WriteAllText((Join-Path $build 'START-HERE.txt'), $intro, $utf8Bom)
        Add-Type -AssemblyName System.IO.Compression
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zipPath = Join-Path $build 'CueReplay-win-x64.zip'
        $bundle = @('build\CueReplay.exe','build\CueReplay-Practice.html','build\START-HERE.txt','LICENSE')
        $stream = [IO.File]::Open($zipPath, [IO.FileMode]::Create)
        try {
            $zip = New-Object System.IO.Compression.ZipArchive($stream, [System.IO.Compression.ZipArchiveMode]::Create)
            try {
                foreach ($f in $bundle) {
                    $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                        $zip, (Join-Path $PSScriptRoot $f), (Split-Path -Leaf $f), [IO.Compression.CompressionLevel]::Optimal)
                }
            } finally { $zip.Dispose() }
        } finally { $stream.Dispose() }
        $check = [IO.Compression.ZipFile]::OpenRead($zipPath)
        try {
            if ($check.Entries.Count -ne $bundle.Count) { throw 'Unexpected file count' }
            foreach ($file in $bundle) {
                $entry = $check.GetEntry((Split-Path -Leaf $file))
                $inputStream = $entry.Open()
                try {
                    $actual = (Get-FileHash -InputStream $inputStream -Algorithm SHA256).Hash
                    if ($actual -ne (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash) { throw "Bundle differs for $file" }
                } finally { $inputStream.Dispose() }
            }
        } finally { $check.Dispose() }
        $sums = foreach ($item in @('CueReplay.exe','CueReplay-Practice.html','CueReplay-win-x64.zip')) {
            $hash = Get-FileHash -LiteralPath (Join-Path $build $item) -Algorithm SHA256
            $hash.Hash.ToLowerInvariant() + '  ' + $item
        }
        [IO.File]::WriteAllText((Join-Path $build 'SHA256SUMS.txt'), (($sums -join [char]10) + [char]10), [Text.Encoding]::ASCII)
        Write-Output 'ZIP contents verified. Release hashes follow.'
        Write-Output $sums
    }
} finally { Pop-Location }
