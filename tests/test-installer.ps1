$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$distRoot = Join-Path $root 'dist'
$setup = Get-ChildItem -LiteralPath $distRoot -Filter 'TariffGlow-Setup-*.exe' |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $setup) {
    throw 'Installer not found in dist.'
}

$tempRoot = $env:RUNNER_TEMP
if ([string]::IsNullOrEmpty($tempRoot)) {
    $tempRoot = $env:TEMP
}
$installDir = Join-Path $tempRoot 'TariffGlowInstall'

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runName = 'TariffGlow'
$existingRunValue = $null
$hadRunValue = $false
if (Test-Path -LiteralPath $runKey) {
    $existing = Get-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue
    if ($existing) {
        $hadRunValue = $true
        $existingRunValue = $existing.$runName
    }
}

try {
    if (Test-Path -LiteralPath $installDir) {
        Remove-Item -LiteralPath $installDir -Recurse -Force
    }

    $installArgs = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /NOICONS /DIR="' + $installDir + '"'
    $install = Start-Process -FilePath $setup.FullName -ArgumentList $installArgs -Wait -PassThru
    if ($install.ExitCode -ne 0) {
        throw ('Installer exited with code ' + $install.ExitCode)
    }

    foreach ($file in @('TariffGlow.exe', 'README.md', 'README.en.md', 'LICENSE')) {
        if (-not (Test-Path -LiteralPath (Join-Path $installDir $file))) {
            throw ('Installed file missing: ' + $file)
        }
    }

    $uninstaller = Join-Path $installDir 'unins000.exe'
    if (-not (Test-Path -LiteralPath $uninstaller)) {
        throw 'Uninstaller not found.'
    }

    if (-not (Test-Path -LiteralPath $runKey)) {
        New-Item -Path $runKey -Force | Out-Null
    }
    Set-ItemProperty -Path $runKey -Name $runName -Value '"C:\Test\TariffGlow.exe"' -Type String

    $uninstall = Start-Process -FilePath $uninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait -PassThru
    if ($uninstall.ExitCode -ne 0) {
        throw ('Uninstaller exited with code ' + $uninstall.ExitCode)
    }

    $deadline = (Get-Date).AddSeconds(30)
    do {
        $directoryExists = Test-Path -LiteralPath $installDir
        $runValueAfter = Get-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue
        if (-not $directoryExists -and -not $runValueAfter) {
            break
        }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    if (Test-Path -LiteralPath $installDir) {
        throw 'Install directory still exists after uninstall.'
    }

    if (Get-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue) {
        throw 'Autostart registry value was not removed by uninstaller.'
    }

    Write-Host 'Installer smoke test passed.'
}
finally {
    if (Test-Path -LiteralPath $installDir) {
        try { Remove-Item -LiteralPath $installDir -Recurse -Force } catch { }
    }

    if ($hadRunValue) {
        if (-not (Test-Path -LiteralPath $runKey)) {
            New-Item -Path $runKey -Force | Out-Null
        }
        Set-ItemProperty -Path $runKey -Name $runName -Value $existingRunValue -Type String
    }
    else {
        $afterFailure = Get-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue
        if ($afterFailure) {
            Remove-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue
        }
    }
}
