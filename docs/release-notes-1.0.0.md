# TariffGlow 1.0.0

Дата: 2026-12-27

## Русский

TariffGlow — неофициальный виджет рабочего стола Windows, который показывает
**Дешёвое** или **Дорогое время** DeepSeek API и время до **Следующего
переключения**. Проект не связан с DeepSeek.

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
- Установленная версия обновляется через установщик, portable — заменой
  `TariffGlow.exe`; после обновления приложение перезапускается.
- Тёмная, светлая и прозрачная темы, часы местного времени/UTC, обратный
  отсчёт до **Следующего переключения**, **Государственные праздники Китая**
  на 2026–2027 годы и их онлайн-обновление.
- Русский интерфейс, масштабирование Per-Monitor V2, сохранение позиции,
  темы и режима UTC.
- Нет телеметрии, аналитики и автоматической отправки логов.
- MIT-лицензия; third-party notices для `holiday-cn`; политики приватности и
  подписи кода.

### Требования

- Windows 10 или Windows 11, x64;
- .NET Framework 4.8;
- права администратора не требуются.

### Файлы релиза

- `TariffGlow-Setup-1.0.0.exe` — установщик;
- `TariffGlow-1.0.0-portable.zip` — portable-версия;
- `TariffGlow.exe` — отдельный исполняемый файл;
- `latest.json` — манифест автообновления;
- `SHA256SUMS.txt` — контрольные суммы.

Проверка подписи:

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
Get-AuthenticodeSignature .\TariffGlow-Setup-1.0.0.exe
```

Ожидается `Status = Valid` и подписант `SIGNPATH FOUNDATION`.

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

TariffGlow is an unofficial Windows desktop widget that shows whether DeepSeek
API pricing is currently in **Cheap** or **Expensive** time and how long remains
until the **Next switch**. The project is not affiliated with DeepSeek.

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
- Installed builds update through the installer; portable builds replace
  `TariffGlow.exe`. The application restarts after the update.
- Dark, light and transparent themes, local/UTC clock, countdown to the **Next
  switch**, Chinese public holidays for 2026–2027 and online holiday refresh.
- Russian UI, Per-Monitor V2 scaling, saved window position, theme and UTC mode.
- No telemetry, analytics or automatic log upload.
- MIT License, third-party notices for `holiday-cn`, and privacy / code signing
  policies.

### Requirements

- Windows 10 or Windows 11, x64;
- .NET Framework 4.8;
- administrator rights are not required.

### Release assets

- `TariffGlow-Setup-1.0.0.exe` — installer;
- `TariffGlow-1.0.0-portable.zip` — portable build;
- `TariffGlow.exe` — standalone executable;
- `latest.json` — update manifest;
- `SHA256SUMS.txt` — checksums.

Signature check:

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
Get-AuthenticodeSignature .\TariffGlow-Setup-1.0.0.exe
```

Expect `Status = Valid` and a `SIGNPATH FOUNDATION` signer.

### Limitations

- Notifications, sound and animations on the **Next switch** are out of scope.
- No system tray icon or minimize-to-tray.
- Russian-only UI; the README and these notes are available in Russian and
  English.
- No DeepSeek API prices, balance, token usage or other account data.
- The pricing schedule is fixed in code; only holidays are refreshed online.
- No NTP time synchronization: the app uses the Windows system clock.
