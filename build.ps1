[CmdletBinding()]
param(
    [switch]$NoShortcut,
    [string]$ShortcutDirectory = ''
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $frameworkRoot 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
    $csc = Join-Path $frameworkRoot 'csc.exe'
}
if (-not (Test-Path -LiteralPath $csc)) {
    throw 'Не найден компилятор C# из .NET Framework 4.8 (csc.exe). Установите .NET Framework 4.8.'
}

$sourceRoot = Join-Path $root 'src\DeepSeekWorkTime'
$workTimeRoot = Join-Path $sourceRoot 'WorkTime'
$settingsRoot = Join-Path $sourceRoot 'Settings'
$infrastructureRoot = Join-Path $sourceRoot 'Infrastructure'
$windowPlacementSource = Join-Path $sourceRoot 'UI\WindowPlacement.cs'
$widgetThemeSource = Join-Path $sourceRoot 'UI\WidgetTheme.cs'
$widgetLayoutSource = Join-Path $sourceRoot 'UI\WidgetLayout.cs'
$testsRoot = Join-Path $root 'tests\DeepSeekWorkTime.Tests'
$artifactsRoot = Join-Path $root 'artifacts'
$distRoot = Join-Path $root 'dist'
$testExe = Join-Path $artifactsRoot 'DeepSeekWorkTime.Tests.exe'
$appExe = Join-Path $distRoot 'DeepSeekWorkTime.exe'
$manifest = Join-Path $sourceRoot 'app.manifest'

New-Item -ItemType Directory -Force -Path $artifactsRoot | Out-Null
New-Item -ItemType Directory -Force -Path $distRoot | Out-Null

if (Test-Path -LiteralPath $testExe) {
    Remove-Item -LiteralPath $testExe -Force
}
if (Test-Path -LiteralPath $appExe) {
    Remove-Item -LiteralPath $appExe -Force
}

$compilerArgs = @('/nologo', '/platform:anycpu', '/optimize+', '/codepage:65001')
$testSources = @()
$testSources += Get-ChildItem -LiteralPath $workTimeRoot -Filter '*.cs' | ForEach-Object { $_.FullName }
$testSources += Get-ChildItem -LiteralPath $settingsRoot -Filter '*.cs' | ForEach-Object { $_.FullName }
$testSources += Get-ChildItem -LiteralPath $infrastructureRoot -Filter '*.cs' | ForEach-Object { $_.FullName }
$testSources += $windowPlacementSource
$testSources += $widgetThemeSource
$testSources += $widgetLayoutSource
$testSources += Get-ChildItem -LiteralPath $testsRoot -Filter '*.cs' | ForEach-Object { $_.FullName }

Write-Host 'Компиляция тестов...'
& $csc @compilerArgs '/target:exe' `
    '/r:System.dll' '/r:System.Core.dll' '/r:System.Drawing.dll' '/r:System.Runtime.Serialization.dll' `
    ("/out:" + $testExe) @testSources
if ($LASTEXITCODE -ne 0) {
    throw 'Не удалось скомпилировать тесты.'
}

Write-Host 'Запуск тестов...'
& $testExe
if ($LASTEXITCODE -ne 0) {
    throw 'Тесты не пройдены; сборка приложения остановлена.'
}

$appSources = @(Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })

Write-Host 'Сборка DeepSeekWorkTime.exe...'
& $csc @compilerArgs '/target:winexe' `
    ("/win32manifest:" + $manifest) `
    '/r:System.dll' '/r:System.Core.dll' '/r:System.Drawing.dll' '/r:System.Windows.Forms.dll' '/r:System.Runtime.Serialization.dll' `
    ("/out:" + $appExe) @appSources
if ($LASTEXITCODE -ne 0) {
    throw 'Не удалось собрать приложение.'
}

Write-Host ''
Write-Host ('Готово: ' + $appExe)

if (-not $NoShortcut) {
    try {
        if ([string]::IsNullOrEmpty($ShortcutDirectory)) {
            $ShortcutDirectory = [Environment]::GetFolderPath(
                [Environment+SpecialFolder]::DesktopDirectory)
        }
        if ([string]::IsNullOrEmpty($ShortcutDirectory)) {
            throw 'Не удалось определить папку рабочего стола.'
        }

        New-Item -ItemType Directory -Force -Path $ShortcutDirectory | Out-Null
        $shortcutPath = Join-Path $ShortcutDirectory 'DeepSeek WorkTime.lnk'
        $shortcutShell = New-Object -ComObject WScript.Shell
        $shortcut = $shortcutShell.CreateShortcut($shortcutPath)
        $shortcut.TargetPath = $appExe
        $shortcut.WorkingDirectory = $distRoot
        $shortcut.IconLocation = $appExe + ',0'
        $shortcut.Description = 'DeepSeek WorkTime — индикатор Дешёвого и Дорогого времени'
        $shortcut.Save()
        [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcut)
        [void][System.Runtime.InteropServices.Marshal]::FinalReleaseComObject($shortcutShell)
        Write-Host ('Ярлык на рабочем столе: ' + $shortcutPath + ' -> ' + $appExe)
    }
    catch {
        Write-Warning ('Не удалось создать ярлык на рабочем столе: ' + $_.Exception.Message)
    }
}
