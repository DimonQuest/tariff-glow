# TariffGlow 1.0.0 — initial unsigned release

Дата: 2026-12-27

## Русский

**Это первый публичный релиз TariffGlow. Он не подписан цифровой подписью.**
Windows может показать предупреждение SmartScreen «Неизвестный издатель» —
это ожидаемо. Установщик работает без прав администратора.

### Что вошло в 1.0.0

- Переименование продукта в **TariffGlow**, собственный значок и публичный
  репозиторий.
- Установщик для одного пользователя без прав администратора: ярлыки в меню
  «Пуск» и на рабочем столе, штатный деинсталлятор. Отдельно публикуется
  portable ZIP.
- Исправлен автозапуск: проверка постоянного пути, видимое сообщение об
  ошибке, обновление пути к `.exe` при запуске, удаление записи при
  деинсталляции.
- Повторный запуск активирует уже открытый виджет (single-instance).
- Автообновление: фоновая проверка GitHub Releases при запуске и раз в сутки,
  ненавязчивая полоса «Обновление X», подтверждение пользователя, проверка
  SHA-256 и подписи SignPath Foundation перед установкой.
- Тёмная, светлая и прозрачная темы, часы местного времени/UTC, обратный
  отсчёт до **Следующего переключения**, **Государственные праздники Китая**
  на 2026–2027 годы и их онлайн-обновление.
- Русский интерфейс, масштабирование Per-Monitor V2, сохранение позиции,
  темы и режима UTC.
- Нет телеметрии, аналитики и автоматической отправки логов.
- MIT-лицензия; third-party notices для `holiday-cn`; политики приватности и
  подписи кода.

### Про подпись и автообновление

- **1.0.0 не подписана.** Это стартовый релиз, чтобы проект уже был выпущен
  до окончательного одобрения SignPath Foundation.
- Встроенное автообновление принимает только подписанные обновления. Поэтому
  1.0.0 не будет автоматически заменена другой неподписанной сборкой.
- После одобрения SignPath Foundation планируется выпустить **1.0.1**,
  подписанную сертификатом SignPath Foundation. Установленная 1.0.0 сможет
  обновиться до неё через встроенное автообновление.
- До выпуска подписанной версии **не используйте 1.0.0 как окончательный
  production-релиз**, если для вас важна проверяемая подпись издателя.

### Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate
by [SignPath Foundation](https://signpath.org).

- Authors, committers and reviewers: **DimonQuest**.
- Approvers: **DimonQuest**.
- Code signing policy: [CODE_SIGNING.md](https://github.com/DimonQuest/tariff-glow/blob/main/CODE_SIGNING.md).
- Privacy policy: [PRIVACY.md](https://github.com/DimonQuest/tariff-glow/blob/main/PRIVACY.md).

Текущий релиз 1.0.0 не подписан; подписанные релизы начнутся с 1.0.1 после
одобрения SignPath Foundation. Каждый запрос на подпись одобряется вручную.

### Требования

- Windows 10 или Windows 11, x64;
- .NET Framework 4.8;
- права администратора не требуются.

### Файлы релиза

- `TariffGlow-Setup-1.0.0.exe` — установщик (неподписанный);
- `TariffGlow-1.0.0-portable.zip` — portable-версия (неподписанная);
- `TariffGlow.exe` — отдельный исполняемый файл (неподписанный);
- `latest.json` — манифест автообновления;
- `SHA256SUMS.txt` — контрольные суммы.

Проверить, что 1.0.0 действительно не подписана:

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
```

Ожидается `Status = NotSigned`. Это нормально для стартового релиза.

### Ограничения

- Уведомления, звук и анимации при **Следующем переключении** не входят в
  версию.
- Нет значка в системном трее и сворачивания в трей.
- Интерфейс только на русском языке; README и эти примечания — на русском и
  английском.
- Нет отображения цен, баланса, расхода токенов и других данных DeepSeek API.
- Расписание тарифов зафиксировано в коде; онлайн обновляются только
  праздники.
- Нет синхронизации времени по NTP: используются системные часы Windows.

---

## English

**This is the first public TariffGlow release. It is not digitally signed.**
Windows may show an “Unknown publisher” SmartScreen warning; that is expected.
The installer works without administrator rights.

### What's new in 1.0.0

- Product renamed to **TariffGlow**, with a new application icon and a public
  repository.
- Per-user installer without administrator rights: Start Menu and desktop
  shortcuts plus an uninstaller. A portable ZIP is also published.
- Fixed autostart: stable-path validation, visible error messages, path updates
  on launch and removal of the registry value on uninstall.
- A second launch activates the existing widget (single instance).
- Auto-update: background GitHub Releases check at startup and once a day, a
  subtle “Update X” notice, explicit user confirmation, and SHA-256 plus
  SignPath Foundation signature verification before applying.
- Dark, light and transparent themes, local/UTC clock, countdown to the **Next
  switch**, Chinese public holidays for 2026–2027 and online holiday refresh.
- Russian UI, Per-Monitor V2 scaling, saved window position, theme and UTC mode.
- No telemetry, analytics or automatic log upload.
- MIT License, third-party notices for `holiday-cn`, and privacy / code signing
  policies.

### Signing and auto-update

- **1.0.0 is unsigned.** It is an initial release so the project is already
  published while the final SignPath Foundation approval is pending.
- The built-in updater accepts only signed updates. Therefore 1.0.0 will not
  automatically be replaced by another unsigned build.
- After SignPath Foundation approval, a **1.0.1** release signed by the SignPath
  Foundation certificate is planned. An installed 1.0.0 can update to it through
  the built-in updater.
- Until the signed release is available, **do not treat 1.0.0 as the final
  production release** if a verifiable publisher signature matters to you.

### Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate
by [SignPath Foundation](https://signpath.org).

- Authors, committers and reviewers: **DimonQuest**.
- Approvers: **DimonQuest**.
- Code signing policy: [CODE_SIGNING.md](https://github.com/DimonQuest/tariff-glow/blob/main/CODE_SIGNING.md).
- Privacy policy: [PRIVACY.md](https://github.com/DimonQuest/tariff-glow/blob/main/PRIVACY.md).

This 1.0.0 release is unsigned; signed releases will start with 1.0.1 after
SignPath Foundation approval. Every signing request is approved manually.

### Requirements

- Windows 10 or Windows 11, x64;
- .NET Framework 4.8;
- administrator rights are not required.

### Release assets

- `TariffGlow-Setup-1.0.0.exe` — installer (unsigned);
- `TariffGlow-1.0.0-portable.zip` — portable build (unsigned);
- `TariffGlow.exe` — standalone executable (unsigned);
- `latest.json` — update manifest;
- `SHA256SUMS.txt` — checksums.

Check that 1.0.0 is indeed unsigned:

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
```

Expect `Status = NotSigned`. This is expected for the initial release.

### Limitations

- Notifications, sound and animations on the **Next switch** are out of scope.
- No system tray icon or minimize-to-tray.
- Russian-only UI; the README and these notes are available in Russian and
  English.
- No DeepSeek API prices, balance, token usage or other account data.
- The pricing schedule is fixed in code; only holidays are refreshed online.
- No NTP time synchronization: the app uses the Windows system clock.
