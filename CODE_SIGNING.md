# Code Signing Policy

TariffGlow is an open-source project distributed under the MIT License.

Free code signing provided by [SignPath.io](https://signpath.io), certificate
by [SignPath Foundation](https://signpath.org).

## What is signed

Release artifacts published from this repository — the Windows executable and
the Windows installer — are signed through SignPath.io from a GitHub Actions
build. Private signing keys remain inside SignPath and are not stored in this
repository or exposed to contributors.

Only artifacts built from the public repository at
https://github.com/DimonQuest/tariff-glow from a reviewed release commit are
eligible for signing.

## Update verification

TariffGlow's built-in updater accepts an update only when:

- its SHA-256 matches the `latest.json` manifest from the latest GitHub Release;
- Windows `WinVerifyTrust` reports a valid Authenticode signature; and
- the signing certificate subject is `SIGNPATH FOUNDATION`.

The updater never applies unsigned or self-signed builds. A failed verification
is shown to the user and logged locally.

## Verification

On Windows you can inspect an artifact's signature with:

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
Get-AuthenticodeSignature .\TariffGlow-Setup-1.0.0.exe
```

A valid release signature should show the SignPath Foundation certificate and
the SignPath.io timestamp.

## Roles

- **Maintainer and release approver:** DimonQuest
- **Signing service and certificate holder:** SignPath Foundation / SignPath.io
- **Build system:** GitHub Actions

The maintainer reviews release changes and approves a signing request only for
artifacts produced by the public build.

## Privacy

See [PRIVACY.md](PRIVACY.md). TariffGlow collects no telemetry and sends no
personal information to the project author.
