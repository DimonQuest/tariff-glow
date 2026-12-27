[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$distRoot = Join-Path $root 'dist'
$appExe = Join-Path $distRoot 'TariffGlow.exe'
$assemblyInfoPath = Join-Path $root 'src\TariffGlow\Properties\AssemblyInfo.cs'

function Find-Iscc {
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            return $candidate
        }
    }

    $command = Get-Command 'iscc.exe' -ErrorAction SilentlyContinue
    if ($command) {
        return $command.Source
    }

    throw 'Inno Setup 6 (ISCC.exe) не найден. Установите Inno Setup 6.'
}

if (-not $SkipBuild) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'build.ps1') -NoShortcut
    if ($LASTEXITCODE -ne 0) {
        throw 'Сборка приложения не удалась.'
    }
}

if (-not (Test-Path -LiteralPath $appExe)) {
    throw ('Не найден собранный exe: ' + $appExe)
}

$assemblyInfo = [System.IO.File]::ReadAllText($assemblyInfoPath)
$versionMatch = [regex]::Match($assemblyInfo, 'AssemblyVersion\("(\d+\.\d+\.\d+)')
if (-not $versionMatch.Success) {
    throw 'Не удалось определить версию из AssemblyInfo.cs.'
}
$version = $versionMatch.Groups[1].Value

New-Item -ItemType Directory -Force -Path $distRoot | Out-Null

$portableRoot = Join-Path $distRoot 'TariffGlow-portable'
if (Test-Path -LiteralPath $portableRoot) {
    Remove-Item -LiteralPath $portableRoot -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $portableRoot | Out-Null

Copy-Item -LiteralPath $appExe -Destination (Join-Path $portableRoot 'TariffGlow.exe') -Force
foreach ($document in @('README.md', 'README.en.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md', 'PRIVACY.md')) {
    $source = Join-Path $root $document
    if (Test-Path -LiteralPath $source) {
        Copy-Item -LiteralPath $source -Destination (Join-Path $portableRoot $document) -Force
    }
}

$zipPath = Join-Path $distRoot ('TariffGlow-' + $version + '-portable.zip')
if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Compress-Archive -Path (Join-Path $portableRoot '*') -DestinationPath $zipPath -CompressionLevel Optimal

$iscc = Find-Iscc
& $iscc ('/DMyAppVersion=' + $version) (Join-Path $root 'installer\TariffGlow.iss')
if ($LASTEXITCODE -ne 0) {
    throw 'Не удалось собрать установщик.'
}

$installerPath = Join-Path $distRoot ('TariffGlow-Setup-' + $version + '.exe')
if (-not (Test-Path -LiteralPath $installerPath)) {
    throw ('Установщик не найден: ' + $installerPath)
}

Write-Host ''
Write-Host ('Портативный ZIP: ' + $zipPath)
Write-Host ('Установщик:      ' + $installerPath)
