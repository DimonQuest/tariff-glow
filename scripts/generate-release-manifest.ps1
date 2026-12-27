[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [string]$Tag = '',

    [string]$Repository = 'DimonQuest/tariff-glow',

    [string]$DistDirectory = ''
)

$ErrorActionPreference = 'Stop'

if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Version must have three numeric parts, for example 1.0.0.'
}

if ([string]::IsNullOrEmpty($Tag)) {
    $Tag = 'v' + $Version
}

$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrEmpty($DistDirectory)) {
    $DistDirectory = Join-Path $root 'dist'
}
elseif (-not [System.IO.Path]::IsPathRooted($DistDirectory)) {
    $DistDirectory = Join-Path $root $DistDirectory
}

$installerName = 'TariffGlow-Setup-' + $Version + '.exe'
$portableName = 'TariffGlow.exe'
$portableZipName = 'TariffGlow-' + $Version + '-portable.zip'

$installerPath = Join-Path $DistDirectory $installerName
$portablePath = Join-Path $DistDirectory $portableName
$zipPath = Join-Path $DistDirectory $portableZipName

foreach ($path in @($installerPath, $portablePath, $zipPath)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw ('Release artifact not found: ' + $path)
    }
}

$baseUrl = 'https://github.com/' + $Repository + '/releases/download/' + $Tag
$installerHash = (Get-FileHash -LiteralPath $installerPath -Algorithm SHA256).Hash.ToLowerInvariant()
$portableHash = (Get-FileHash -LiteralPath $portablePath -Algorithm SHA256).Hash.ToLowerInvariant()
$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()

$manifest = [ordered]@{
    schema = 1
    version = $Version
    installer = [ordered]@{
        name = $installerName
        url = $baseUrl + '/' + $installerName
        sha256 = $installerHash
    }
    portable = [ordered]@{
        name = $portableName
        url = $baseUrl + '/' + $portableName
        sha256 = $portableHash
    }
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
$json = $manifest | ConvertTo-Json -Depth 6
$manifestPath = Join-Path $DistDirectory 'latest.json'
[System.IO.File]::WriteAllText($manifestPath, $json + [Environment]::NewLine, $utf8)

$checksumLines = @(
    ($installerHash + '  ' + $installerName),
    ($portableHash + '  ' + $portableName),
    ($zipHash + '  ' + $portableZipName)
)
$checksumsPath = Join-Path $DistDirectory 'SHA256SUMS.txt'
[System.IO.File]::WriteAllText(
    $checksumsPath,
    ($checksumLines -join "`n") + "`n",
    $utf8)

Write-Host ('Release manifest: ' + $manifestPath)
Write-Host ('Checksums:        ' + $checksumsPath)
