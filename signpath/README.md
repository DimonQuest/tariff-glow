# Настройка SignPath

SignPath Foundation бесплатно подписывает OSS-сборки. Для публикации
TariffGlow 1.0.0 нужно один раз настроить проект SignPath и выдать GitHub
Actions доступ к подписи.

Публичный репозиторий: <https://github.com/DimonQuest/tariff-glow>.

## Быстрый путь

Для однократной настройки из корня репозитория можно запустить интерактивный
wizard. Он откроет нужные страницы, спросит slug’и и Organization ID, скрыто
примет API token и сам запишет GitHub actions secret и repository variables.
Перед запуском убедись, что SignPath GitHub App установлен и проект/политика
созданы (шаги 1–3 ниже); wizard подскажет, что сделать.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\signpath\setup-wizard.ps1
```

Wizard меняет только GitHub secret `SIGNPATH_API_TOKEN` и пять variables.
Токен не сохраняется в файлы. Запуск Release workflow он предложит отдельным
подтверждением.

## 1. Организация и проект

1. Войди в <https://app.signpath.io/> под GitHub-аккаунтом `DimonQuest`.
2. Если заявка SignPath Foundation ещё не одобрена, подай её и укажи
   репозиторий `DimonQuest/tariff-glow`.
3. Создай проект со slug **`tariff-glow`** и укажи Repository URL
   `https://github.com/DimonQuest/tariff-glow`.
4. Установи [SignPath GitHub App](https://github.com/apps/signpath) на этот
   репозиторий.
5. В настройках организации добавь trusted build system **GitHub.com** и
   привяжи его к проекту `tariff-glow`.

## 2. Политика подписи

Создай signing policy со slug **`release-signing`**:

- Purpose: release signing;
- Certificate: сертификат SignPath Foundation (для OSS);
- Trusted build system verification: включено; разрешённый build system —
  GitHub.com;
- Origin verification: включено; Project repository URL должен совпадать с
  URL выше, allowed branches — `main`;
- Submitters: CI user из шага 4 (после его создания);
- Approval process: можно включить ручное одобрение. Workflow ждёт до 60 минут,
  пока запрос одобрят в SignPath. Для самодостаточного OSS-релиза можно
  разрешить self-approval.
- Malware scanning: оставь включённым, если SignPath его применяет.

Workflow релиза запускается вручную из ветки `main`, поэтому origin
verification для `main` достаточен. Тег `vX.Y.Z` создаётся только после
успешной подписи.

## 3. Artifact configurations

Создай две artifact configuration со slug’ами:

- **`portable-exe`** — содержимое
  [`artifact-config-portable-exe.xml`](artifact-config-portable-exe.xml);
- **`installer`** — содержимое
  [`artifact-config-installer.xml`](artifact-config-installer.xml).

Workflow загружает файлы через `actions/upload-artifact@v4`. Такой артефакт
хранится как ZIP, поэтому корневой элемент конфигурации — `<zip-file>`.
Внутри ZIP лежит ровно один PE-файл: `TariffGlow.exe` или
`TariffGlow-Setup.exe`.

## 4. CI user и API token

1. В SignPath создай CI user (например, `github-actions`).
2. Выдай ему право submit для signing policy `release-signing`.
3. Создай для него API token. Токен показывается один раз; не отправляй его
   в чат и не коммить.
4. Добавь токен в GitHub Actions secret `SIGNPATH_API_TOKEN`:

```powershell
gh secret set SIGNPATH_API_TOKEN --repo DimonQuest/tariff-glow
```

Команда запросит значение скрыто.

## 5. GitHub variables

Workflow читает пять несекретных значений из Repository variables. Значения
должны совпадать с тем, что создано в SignPath:

```powershell
gh variable set SIGNPATH_ORGANIZATION_ID --repo DimonQuest/tariff-glow --body "<organization id>"
gh variable set SIGNPATH_PROJECT_SLUG --repo DimonQuest/tariff-glow --body "tariff-glow"
gh variable set SIGNPATH_SIGNING_POLICY_SLUG --repo DimonQuest/tariff-glow --body "release-signing"
gh variable set SIGNPATH_ARTIFACT_CONFIG_EXE --repo DimonQuest/tariff-glow --body "portable-exe"
gh variable set SIGNPATH_ARTIFACT_CONFIG_SETUP --repo DimonQuest/tariff-glow --body "installer"
```

`SIGNPATH_ORGANIZATION_ID` — идентификатор организации из настроек SignPath
(не путать со slug проекта). Остальные значения можно изменить, если в
SignPath выбраны другие slug’и.

Проверить, что секрет и переменные заданы:

```powershell
gh secret list --repo DimonQuest/tariff-glow
gh variable list --repo DimonQuest/tariff-glow
```

## 6. Запуск релиза

После настройки запусти workflow **Release** из GitHub Actions (ветка `main`)
с версией `1.0.0`:

```powershell
gh workflow run release.yml --repo DimonQuest/tariff-glow -f version=1.0.0
```

Workflow:

1. проверит версию в `AssemblyInfo.cs` и отсутствие тега;
2. соберёт и протестирует приложение;
3. подпишет `TariffGlow.exe` через SignPath;
4. соберёт portable ZIP и установщик с подписанным exe;
5. подпишет установщик через SignPath;
6. проверит подписи и smoke-тестом установщика;
7. создаст `latest.json`, `SHA256SUMS.txt`, тег и GitHub Release.

Если в SignPath включено ручное одобрение, подтверди оба запроса
(сначала `TariffGlow.exe`, затем `TariffGlow-Setup.exe`) в SignPath. Workflow
ждёт до 60 минут.

## Проверка подписи

```powershell
Get-AuthenticodeSignature .\TariffGlow.exe
Get-AuthenticodeSignature .\TariffGlow-Setup-1.0.0.exe
```

Ожидается `Status = Valid` и подписант `SIGNPATH FOUNDATION`. Автообновление
TariffGlow проверяет SHA-256 из `latest.json` и Authenticode-подпись именно
этого сертификата перед применением обновления.
