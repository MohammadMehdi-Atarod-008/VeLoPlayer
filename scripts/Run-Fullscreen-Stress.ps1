[CmdletBinding()]
param(
    [string]$MediaFile
)

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Exe = Join-Path $Root 'dist\publish\VeLoPlayer.exe'
if (-not (Test-Path $Exe)) { throw "VeLoPlayer.exe was not found. Run scripts\Build-Windows.ps1 first." }
if ($MediaFile -and -not (Test-Path $MediaFile)) { throw "Media file not found: $MediaFile" }

$ProcessArguments = @('--fullscreen-stress-test')
if ($MediaFile) { $ProcessArguments += ('"' + $MediaFile + '"') }
Start-Process -FilePath $Exe -ArgumentList $ProcessArguments
Write-Host 'Started the built-in 30-cycle fullscreen diagnostic.' -ForegroundColor Green
Write-Host 'The application writes VeLoPlayer-Fullscreen-Test.log to the Desktop.'
Write-Host 'The diagnostic checks one stable MainWindow HWND and one visible top-level window; it does not measure rendered duplicate frames or audio output.' -ForegroundColor Yellow
