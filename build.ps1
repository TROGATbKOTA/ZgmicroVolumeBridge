param([switch]$NoAutostart, [switch]$NoSetup)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
if (-not (Test-Path $csc)) {
    throw 'csc.exe not found'
}

$outDir = Join-Path $env:LOCALAPPDATA 'ZgmicroVolumeBridge'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$out = Join-Path $outDir 'ZgmicroVolumeBridge.exe'
$manifest = Join-Path $root 'app.manifest'
$config = Join-Path $root 'App.config'

$sources = @(
    (Join-Path $root 'CoreAudio.cs'),
    (Join-Path $root 'Program.cs')
)

Get-Process -Name 'ZgmicroVolumeBridge' -ErrorAction SilentlyContinue | Stop-Process -Force

& $csc /nologo /target:winexe /platform:anycpu /optimize+ /debug- /win32manifest:"$manifest" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:"$out" $sources
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Copy-Item -Path $config -Destination ($out + '.config') -Force

if (-not $NoSetup) {
    $setup = Join-Path $outDir 'ZgmicroVolumeBridgeSetup.exe'
    Copy-Item -Path $out -Destination $setup -Force
    Copy-Item -Path $config -Destination ($setup + '.config') -Force
    Write-Host "Setup: $setup"

    # release folder for sharing (single exe)
    $dist = Join-Path $root 'dist'
    New-Item -ItemType Directory -Force -Path $dist | Out-Null
    Copy-Item -Path $setup -Destination $dist -Force
    Copy-Item -Path ($setup + '.config') -Destination $dist -Force
    Copy-Item -Path (Join-Path $root 'README.md') -Destination $dist -Force
    Write-Host "Dist:  $dist"
}

if (-not $NoAutostart) {
    $runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    Set-ItemProperty -Path $runKey -Name 'ZgmicroVolumeBridge' -Value ('"' + $out + '"')
    Write-Host 'Autostart enabled'
}

Write-Host "Built: $out"
