# Privacy Policy

Effective: 2026-12-27

TariffGlow is a local Windows desktop widget. It does not collect telemetry,
analytics, crash reports, or personal information, and it does not send any
data to the project author.

## Data stored on your computer

TariffGlow stores the following files locally under `%LOCALAPPDATA%\TariffGlow`:

- `settings.json` — selected theme, UTC/local clock mode, and window position;
- `holidays-YYYY.json` — cached public holiday data for the current and next
  year;
- `updates/` — downloaded update files, helper copies and update plans used
  while applying an update;
- `app.log` — local diagnostic messages, which may include local file paths and
  technical error details.

These files are not uploaded anywhere. The installer and uninstaller do not
transmit data.

## Network requests

TariffGlow makes network requests only for:

- **Public holiday data** — downloading JSON files for the current and next
  year from `holiday-cn` mirrors on jsDelivr and GitHub. The requests do not
  include account information, settings, or any custom user data.
- **Application updates** — TariffGlow loads `latest.json` from GitHub Releases
  at startup and once a day. When you confirm an update, it downloads the
  installer or portable executable from GitHub. The downloaded file is checked
  against the manifest SHA-256 and its Authenticode signature before use. Like
  any HTTPS request, this exposes standard connection metadata such as your IP
  address and user agent to GitHub.

TariffGlow does not call the DeepSeek API and does not transmit API keys or
prompts. It only displays the published pricing schedule. Update checks use
GitHub without signing in; they do not send account credentials or settings.

## Logs and diagnostics

Logs are written locally and are never sent automatically. If you report a bug,
you choose whether to include the relevant log excerpt in the issue.

## Contact

Questions or requests about this policy can be opened at:

https://github.com/DimonQuest/tariff-glow/issues
