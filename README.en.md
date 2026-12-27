# TariffGlow

<img src="assets/TariffGlow.png" width="96" alt="TariffGlow icon">

[Русская версия](README.md) · [Project site](https://dimonquest.github.io/tariff-glow/)

TariffGlow is a small Windows desktop widget that shows whether DeepSeek API
pricing is currently in **Cheap time** (off-peak) or **Expensive time** (peak),
and how long remains until the **Next switch**. Project terminology is defined
in [GLOSSARY.md](GLOSSARY.md) (Russian).

> **Unofficial project.** TariffGlow is not affiliated with, sponsored by, or
> endorsed by DeepSeek. The DeepSeek name is used only to describe compatibility
> with the DeepSeek API pricing schedule. DeepSeek is a trademark of its owner.

## Features

- A compact borderless 340×230 widget. On first launch it opens in the bottom-right
  corner of the primary working area; afterwards it restores the saved position.
  A saved position outside the visible area is clamped to the nearest available
  screen area.
- Normal z-order: it is not always-on-top, appears in the taskbar and closes with
  the × button. Drag it by the background; controls do not start a drag.
- Three themes: dark (default), light and transparent. The top-right button
  cycles dark → light → transparent → dark; the icon and Russian tooltip show
  the next theme. In the transparent theme the card background is 75% opaque
  (`#12171D`) while the clock, text, badge and controls are fully opaque.
- A 24-hour clock (`HH:MM:SS`) updated every second. The local system time is
  shown by default; the UTC checkbox changes only the displayed clock and zone
  label, not the pricing period or the countdown.
- **Expensive time** is 01:00–04:00 and 06:00–10:00 UTC on weekdays, excluding
  **Chinese public holidays**. All other time — including weekends, Chinese
  public holidays and make-up working weekends — is **Cheap time**.
- Chinese public holiday data for 2026–2027 is embedded. For the current and next
  year it is fetched automatically from
  [holiday-cn](https://github.com/NateScarlet/holiday-cn), cached for 24 hours and
  used offline. Background refresh runs at startup and once a day while the
  window is open.
- Countdown to the opposite period: `HH:MM:SS` under 24 hours and
  `N d HH:MM:SS` from 24 hours, rounded up.
- Green or red glow on the window, clock and status badge
  «ДЕШЁВОЕ ВРЕМЯ» / «ДОРОГОЕ ВРЕМЯ».
- Autostart checkbox (off by default). It writes the current exe path to
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` under the value
  `TariffGlow` and updates the path on every launch when enabled.
- Stable-path check for autostart: temporary folders, Downloads, removable and
  network drives are rejected. A registry error or unsuitable path shows an
  error message with the reason and the log path; the checkbox keeps its
  previous state.
- Single instance: launching again activates the existing widget instead of
  opening a second window.
- Auto-update: background GitHub Releases check at startup and once a day, an
  “Update X.Y.Z” notice, user confirmation, SHA-256 and SignPath Foundation
  Authenticode verification, installation and restart.
- Theme, UTC mode and window position are stored in
  `%LOCALAPPDATA%\TariffGlow\settings.json`.
- Russian UI and Per-Monitor V2 DPI scaling.
- Per-user installer without administrator rights and a separate portable ZIP.
  The installer creates Start Menu and desktop shortcuts and provides an
  uninstaller.
- No telemetry, analytics or automatic log upload.

## Requirements

- Windows 10 or Windows 11, x64;
- .NET Framework 4.8 (normally already present on Windows 10/11);
- Windows PowerShell 5.1 or PowerShell 7 for building;
- Inno Setup 6 for building the installer (for example
  `winget install --id JRSoftware.InnoSetup --exact`).

Neither installation nor normal use requires administrator rights.

## Installation

Downloads are available on the [releases page](https://github.com/DimonQuest/tariff-glow/releases). **Release 1.0.0 is the initial unsigned release; a signed 1.0.1 is planned after SignPath Foundation approval.** Use either:

- **Installer:** run `TariffGlow-Setup-<version>.exe`. It installs per-user into
  `%LOCALAPPDATA%\Programs\TariffGlow`, creates shortcuts and can be removed
  through Windows Settings → Apps.
- **Portable ZIP:** extract to a permanent folder and run `TariffGlow.exe`.
  Autostart from temporary folders, Downloads, removable or network drives is
  rejected.

Uninstalling the installed version removes its autostart registry value. User
data in `%LOCALAPPDATA%\TariffGlow` is not removed automatically.

## Building

From the repository root:

```powershell
.\build.cmd
```

This compiles and runs the console tests, builds `dist\TariffGlow.exe` and creates
a desktop shortcut. To build without the shortcut:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -NoShortcut
```

Build the installer and portable ZIP:

```powershell
.\package.ps1
```

This runs the build and tests and produces:

```text
dist\TariffGlow-<version>-portable.zip
dist\TariffGlow-Setup-<version>.exe
```

`package.ps1` needs `ISCC.exe` from Inno Setup 6. It searches standard install
locations, including `%LOCALAPPDATA%\Programs\Inno Setup 6`. Pass `-SkipBuild` to
skip a repeated build when `dist\TariffGlow.exe` is already present.

The CI workflow in `.github/workflows/ci.yml` installs Inno Setup, runs tests,
builds both packages and uploads them as artifacts.

Publishing is done through GitHub Actions → **Release** → **Run workflow** on
`main` with a version without `v` (for example `1.0.0`). The workflow builds and
tests the app, signs the exe and installer through SignPath, verifies both
signatures and the installer, creates `latest.json`, `SHA256SUMS.txt`, a tag and
a GitHub Release. Configure SignPath and the GitHub variables according to
[signpath/README.md](signpath/README.md); it also includes the interactive
`signpath/setup-wizard.ps1` helper.

## Tests

`build.cmd` and `package.ps1` run the tests automatically. To run them manually:

```powershell
.\artifacts\TariffGlow.Tests.exe
```

Tests are deterministic: they do not touch the real system clock, network,
registry or WinForms. Through public seams they cover pricing boundaries,
weekends, Chinese public holidays, cross-year switching, countdown formatting,
UTC/local display, holiday parsing and caching, settings, window placement,
themes, autostart results, stable-path checks, update versions, `latest.json`
parsing, asset selection, SHA-256, signature results, helper plans, update
notice hit testing and single-instance behavior.

Real HTTPS downloads, WinForms rendering, dragging, z-order, real themes, real
registry writes, the installer, shortcuts and error dialogs are verified manually
and through integration checks. In CI, `tests/test-installer.ps1` performs a
silent install, checks installed files, uninstalls and verifies autostart cleanup.

## Autostart

The checkbox is off by default. When enabled, it writes:

- key: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`;
- value name: `TariffGlow`;
- value: the full path to the current `.exe`, quoted, for example
  `"C:\Apps\TariffGlow\TariffGlow.exe"`.

Enabling creates or overwrites the value; disabling removes it. Access to HKCU
does not require administrator rights. When enabled, each launch updates the
stored path to the current `.exe`.

A path is accepted only on a fixed local drive. Temporary folders, Downloads,
removable drives, network drives and UNC paths are rejected. On a registry
failure or unsuitable path, an error message shows the reason and the `app.log`
path, the failure is logged, and the checkbox remains in its previous state.

Manual check:

```powershell
reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v "TariffGlow"
```

Uninstalling the installed version removes the `TariffGlow` value from `Run`.

## Auto-update

TariffGlow checks GitHub Releases in the background at startup and once a day:

- the source is `latest.json` from the latest stable release;
- if the manifest version is newer than the installed version, an
  “Обновление X.Y.Z” strip appears at the bottom of the widget;
- clicking it opens a confirmation; nothing is downloaded without confirmation;
- after confirmation it downloads the installer for an installed build or
  `TariffGlow.exe` for a portable build;
- the file is verified against the SHA-256 in `latest.json` and an Authenticode
  signature through `WinVerifyTrust`; the certificate must belong to SignPath
  Foundation;
- an installed build runs the signed installer silently; a portable build
  replaces `TariffGlow.exe` with a backup;
- a helper copy of the app waits for the main process to exit, verifies the file
  again, applies the update and starts the new version;
- on failure an error is shown and the app starts again; settings and data are
  preserved.

Unsigned builds or builds without a matching `latest.json` are not updated.
Before the first signed release, checks may log a 404 in `app.log`, but no
notice appears. See [ADR 0005](docs/adr/0005-auto-update.md).

## User data

All user data is stored under `%LOCALAPPDATA%\TariffGlow`:

| File | Purpose |
| --- | --- |
| `settings.json` | Theme, UTC mode and saved window position (`left`, `top`). |
| `holidays-YYYY.json` | Cache of Chinese public holidays for a year; fresh for 24 hours. |
| `updates/` | Downloaded update files, helper copies and update plans. |
| `app.log` | Holiday download/parsing errors, autostart registry errors, update errors and diagnostic events. |

No files are created next to the `.exe`. A missing or damaged `settings.json`
falls back to defaults (dark theme, local time, default position). Autostart is
not stored in `settings.json`; its state is read from the real registry value.

## Chinese public holidays

Online data comes from [holiday-cn](https://github.com/NateScarlet/holiday-cn),
MIT License, Copyright (c) 2019 NateScarlet. The full license and attribution are
in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

`holiday-cn` collects data from official notices of the Chinese State Council and
publishes one JSON file per year. Each file contains `papers` with official
notice links and a `days` array with `name`, `date` and `isOffDay`. TariffGlow
uses only `isOffDay = true` days; make-up working weekends and ordinary weekends
remain **Cheap time**, matching DeepSeek’s rule.

Official notices used by the embedded 2026–2027 data:

- 2026: [State Council notice](https://www.gov.cn/zhengce/zhengceku/202511/content_7047091.htm);
- 2027: [State Council notice](https://www.gov.cn/zhengce/zhengceku/202611/content_7085102.htm).

Online refresh:

- loads the current and next year — `holiday-cn` files are named after the year
  of the notice, so December dates can be described in the next year’s file;
- primary URL: jsDelivr
  `https://cdn.jsdelivr.net/gh/NateScarlet/holiday-cn@master/{year}.json`;
  fallback: raw GitHub
  `https://raw.githubusercontent.com/NateScarlet/holiday-cn/master/{year}.json`;
- HTTPS only; no credentials or user data are sent;
- each year is cached in `%LOCALAPPDATA%\TariffGlow\holidays-YYYY.json` for
  24 hours;
- fresh cache skips the network. On network error, timeout, invalid JSON or 404
  the fallback chain is: fresh cache → network (jsDelivr, then raw GitHub) →
  stale cache → embedded 2026–2027 data → weekday-only rule without Chinese
  public holidays for that year.

The schedule of **Expensive time** is fixed in code according to the
[official DeepSeek pricing documentation](https://api-docs.deepseek.com/quick_start/pricing/).
The app does not scrape the pricing page or download the schedule; if DeepSeek
changes the intervals, the code must be updated.

## Code signing policy

**Free code signing provided by SignPath.io, certificate by SignPath Foundation.**

- Authors, committers and reviewers: **DimonQuest**.
- Approvers: **DimonQuest**.
- Full code signing policy: [CODE_SIGNING.md](CODE_SIGNING.md).
- Privacy policy: [PRIVACY.md](PRIVACY.md).

TariffGlow collects no telemetry and does not upload logs. Network access is
used for holiday data, GitHub Releases update checks and downloads of a confirmed
update. See [PRIVACY.md](PRIVACY.md).

Release 1.0.0 is published without a digital signature; a signed 1.0.1 is
planned after SignPath Foundation approval. The built-in updater accepts signed
builds only.

## Status and limitations

The first public release, 1.0.0, is available and is unsigned. CI builds and
verifies the installer; auto-update is implemented and tested. SignPath
Foundation approval and a signed 1.0.1 release are pending.

Out of scope for the current version:

- notifications, sound or animations on the **Next switch**;
- system tray icon and minimizing to tray;
- prices, balance, token usage or other DeepSeek API data;
- downloading the pricing schedule from the internet;
- editing the holiday list or configuring a custom proxy in the UI;
- multiple independent windows on different monitors;
- macOS, Linux, mobile or browser versions;
- UI languages other than Russian (README is available in Russian and English);
- adjustable transparency: only the fixed “Transparent” mode is available;
- full keyboard navigation and screen-reader support;
- system time synchronization / NTP: the app uses Windows’ own clock.

## Structure

```text
src/TariffGlow/WorkTime/        pure state engine and holiday loader
src/TariffGlow/Infrastructure/  data paths, log, autostart, single-instance
src/TariffGlow/Updates/         update checks, verification and helper
src/TariffGlow/Settings/        settings model and store
src/TariffGlow/UI/              WinForms window, custom drawing, themes, geometry
src/TariffGlow/Program.cs       entry point and update helper mode
tests/TariffGlow.Tests/         console test runner and holiday fixtures
assets/                         application icon
tools/IconGenerator.cs          icon generator
installer/TariffGlow.iss        Inno Setup script
docs/adr/                       architecture decision records
scripts/                        latest.json and checksum generation
signpath/                       SignPath artifact configurations and guide
build.cmd / build.ps1           application and test build
package.ps1 / package.cmd       installer and portable ZIP build
.github/workflows/release.yml   SignPath signing and release publishing
```

Architecture decisions:

- [ADR 0001: native WinForms on .NET Framework 4.8](docs/adr/0001-native-winforms.md);
- [ADR 0002: China holiday data source](docs/adr/0002-china-holiday-source.md);
- [ADR 0003: public distribution, signing and auto-update](docs/adr/0003-public-distribution.md);
- [ADR 0004: the TariffGlow product name](docs/adr/0004-product-name.md);
- [ADR 0005: auto-update through latest.json and a helper](docs/adr/0005-auto-update.md).

## License

Project code is licensed under the [MIT License](LICENSE). Third-party data and
trademarks are described in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
