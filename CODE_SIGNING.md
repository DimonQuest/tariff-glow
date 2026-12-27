# Code Signing Policy

TariffGlow is an open-source project distributed under the MIT License.

Free code signing provided by [SignPath.io](https://signpath.io), certificate
by [SignPath Foundation](https://signpath.org).

## What is signed

Release artifacts published from this repository — the Windows executable and
the Windows installer — are signed through SignPath.io from a GitHub Actions
build, starting with the 1.0.1 release. Private signing keys remain inside
SignPath and are not stored in this repository or exposed to contributors.

Release 1.0.0 is an initial unsigned release published before SignPath
Foundation approval. The built-in updater rejects unsigned artifacts.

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

## Team roles and members

- **Authors and committers:** DimonQuest
- **Reviewers:** DimonQuest
- **Approvers:** DimonQuest
- **Signing service and certificate holder:** SignPath Foundation / SignPath.io
- **Build system:** GitHub Actions

DimonQuest maintains the source code, reviews release changes and approves each
signing request only for artifacts produced by the public build. Every signing
request is approved manually.

## Current release status

Release 1.0.0 is unsigned. Signed releases begin with 1.0.1 after SignPath
Foundation approval. The 1.0.0 release can update to a newer signed release
through the built-in updater.

## Privacy

See [PRIVACY.md](PRIVACY.md). TariffGlow collects no telemetry and sends no
personal information to the project author.
