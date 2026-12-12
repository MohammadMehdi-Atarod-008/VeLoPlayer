[CmdletBinding()]
param(
    [switch]$SkipInstaller,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root 'src\VeLoPlayer\VeLoPlayer.csproj'
$RequiredTfm = 'net10.0-windows10.0.17763.0'
$Dist = Join-Path $Root 'dist'
$Publish = Join-Path $Dist 'publish'
$PortableStage = Join-Path $Dist 'portable-stage'
$ZipPath = Join-Path $Dist 'VeLoPlayer_Portable_x64.zip'

function Write-Step([string]$Message) {
    Write-Host "`n==> $Message" -ForegroundColor Cyan
}

function Invoke-DotNet([string[]]$Arguments, [string]$Action) {
    & dotnet @Arguments
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        throw "$Action failed (exit code $code). The original compiler output is shown above."
    }
}

Write-Host 'VeLo Player - Windows x64 build' -ForegroundColor Green
Write-Host "Project: $Project"

if (-not (Test-Path -LiteralPath $Project)) {
    throw "Project file was not found: $Project. Extract the complete source archive before building."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET 10 SDK was not found. Install the .NET 10 SDK and run Build-Windows.cmd again.'
}

$Sdk = (& dotnet --version).Trim()
Write-Host "Detected .NET SDK: $Sdk"
if (-not $Sdk.StartsWith('10.')) {
    throw "This source targets .NET 10. Detected SDK '$Sdk'. Install the .NET 10 SDK."
}

[xml]$ProjectXml = Get-Content -LiteralPath $Project -Raw
$ActualTfm = [string]$ProjectXml.Project.PropertyGroup.TargetFramework
if ($ActualTfm -ne $RequiredTfm) {
    throw "Source package integrity check failed: expected '$RequiredTfm', found '$ActualTfm'. Do not edit the TargetFramework manually."
}
Write-Host "Target framework: $ActualTfm" -ForegroundColor Green

if ($Clean -and (Test-Path -LiteralPath $Dist)) {
    Remove-Item -LiteralPath $Dist -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $Dist | Out-Null
foreach ($path in @($Publish, $PortableStage, $ZipPath)) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Recurse -Force }
}

Write-Step 'Restore the pinned packages for Windows x64'
Invoke-DotNet @('restore', $Project, '--runtime', 'win-x64') 'NuGet restore'

Write-Step 'Publish self-contained Windows x64 application'
Invoke-DotNet @(
    'publish', $Project,
    '--configuration', 'Release',
    '--framework', $RequiredTfm,
    '--runtime', 'win-x64',
    '--self-contained', 'true',
    '--no-restore',
    '-p:Platform=x64',
    '-p:UseAppHost=true',
    '-p:PublishSingleFile=false',
    '-p:PublishTrimmed=false',
    '-p:DebugType=None',
    '-p:DebugSymbols=false',
    '-o', $Publish
) 'Self-contained publish'

foreach ($document in @('README.md', 'BUILDING_FA.md', 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'PROGRESS.md')) {
    $source = Join-Path $Root $document
    if (Test-Path -LiteralPath $source) { Copy-Item -LiteralPath $source -Destination $Publish -Force }
}
$licenseOutput = Join-Path $Publish 'licenses'
New-Item -ItemType Directory -Force -Path $licenseOutput | Out-Null
$velocityLicense = Join-Path $Root 'licenses\VeLoCity-MIT-LICENSE.txt'
if (Test-Path -LiteralPath $velocityLicense) {
    Copy-Item -LiteralPath $velocityLicense -Destination $licenseOutput -Force
}

Write-Step 'Create portable ZIP'
New-Item -ItemType Directory -Force -Path $PortableStage | Out-Null
Copy-Item -Path (Join-Path $Publish '*') -Destination $PortableStage -Recurse -Force
Compress-Archive -Path (Join-Path $PortableStage '*') -DestinationPath $ZipPath -CompressionLevel Optimal
Remove-Item -LiteralPath $PortableStage -Recurse -Force

if (-not $SkipInstaller) {
    Write-Step 'Check for Inno Setup 6'
    $programFilesX86 = [Environment]::GetFolderPath('ProgramFilesX86')
    $candidates = @(
        $env:INNO_SETUP_COMPILER,
        (Join-Path $programFilesX86 'Inno Setup 6\ISCC.exe'),
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) }

    if ($candidates.Count -gt 0) {
        $iscc = $candidates[0]
        $installerScript = Join-Path $Root 'installer\VeLoPlayer.iss'
        Write-Host "Using Inno Setup: $iscc"
        & $iscc $installerScript
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }
    }
    else {
        Write-Warning 'Inno Setup 6 was not found. Portable ZIP and publish folder are ready; Setup.exe was skipped. Install Inno Setup 6 to create the installer.'
    }
}

Write-Step 'Write SHA-256 manifest'
$manifest = Join-Path $Dist 'SHA256SUMS.txt'
Get-ChildItem -LiteralPath $Dist -File | Where-Object { $_.Name -ne 'SHA256SUMS.txt' } | ForEach-Object {
    $hash = Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256
    '{0}  {1}' -f $hash.Hash.ToLowerInvariant(), $_.Name
} | Set-Content -LiteralPath $manifest -Encoding UTF8

Write-Host "`nBuild outputs:" -ForegroundColor Green
Get-ChildItem -LiteralPath $Dist -File | Select-Object Name, Length | Format-Table -AutoSize
Write-Host "Published application: $Publish" -ForegroundColor Green
Write-Host 'Build script completed.' -ForegroundColor Green
