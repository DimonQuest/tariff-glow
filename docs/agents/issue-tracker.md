# Трекер задач: GitHub

Issues и спецификации для этого репозитория хранятся в GitHub Issues. Для всех операций используйте CLI `gh`.

## Соглашения

- **Создать issue**: `gh issue create --title "..." --body "..."`. Для многострочного тела используйте heredoc.
- **Прочитать issue**: `gh issue view <number> --json number,title,body,labels,comments`.
- **Список issue**: `gh issue list --state open --json number,title,body,labels,comments --jq '[.[] | {number, title, body, labels: [.labels[].name], comments: [.comments[].body]}]'` с подходящими фильтрами `--label` и `--state`.
- **Сделать issue подзадачей родительской**: `gh issue create --parent <parent> ...` или после создания `gh issue edit <parent> --add-sub-issue <child>` (`gh` 2.94+). Для старых версий `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<parent>/sub_issues -F sub_issue_id=<child-db-id>` (числовой database id, как в разделе **Blocking** ниже). Если подзадачи недоступны, добавьте `Part of #<parent>` в начало тела дочерней задачи.
- **Blocking**: нативные зависимости issue в GitHub — каноническое и видимое в интерфейсе представление. Добавить связь: `gh issue create --blocked-by <n>,<n> ...` или `gh issue edit <child> --add-blocked-by <blocker>` (`gh` 2.94+). Для старых версий `gh`: `gh api --method POST repos/<owner>/<repo>/issues/<child>/dependencies/blocked_by -F issue_id=<blocker-db-id>`, где `<blocker-db-id>` — числовой **database id** блокирующей задачи (`gh api repos/<owner>/<repo>/issues/<n> --jq .id`, а не `#number` и не `node_id`). Если зависимости недоступны, добавьте в начало тела дочерней задачи строку `Blocked by: #<n>, #<n>`. Задача разблокирована, когда все блокирующие её задачи закрыты.
- **Подсчёт открытых блокирующих задач**: `gh api repos/<owner>/<repo>/issues/<n> --jq .issue_dependencies_summary.blocked_by` (только открытые блокеры; 0 — можно начинать). `gh issue view <n> --json blockedBy` также показывает закрытые блокеры, поэтому отфильтруйте их: `--jq '[.blockedBy.nodes[] | select(.state == "OPEN")] | length'`.
- **Добавить комментарий к issue**: `gh issue comment <number> --body "..."`
- **Добавить / снять метки**: `gh issue edit <number> --add-label "..."` / `--remove-label "..."`
- **Закрыть**: опубликуйте объяснение через `gh issue comment <number> --body "..."`, затем выполните `gh issue close <number>`. Для уже закрытой задачи `gh issue close --comment` отбрасывает комментарий, но всё равно завершается с кодом 0.

Репозиторий определяется из `git remote -v`; `gh` делает это автоматически при запуске внутри клона.

Создавайте issue только в репозитории пользователя. Никогда не создавайте их в `mattpocock/skills` (репозиторий, откуда взяты эти навыки), если он не принадлежит пользователю. В форке `gh` может по умолчанию выбрать upstream-родителя, поэтому перед первым `gh issue create` в сессии проверьте цель командой `gh repo view --json nameWithOwner` и подтвердите её у пользователя, если это не его репозиторий.

## PR как поверхность для триажа

**PRs as a request surface: no.** _(Установите `yes`, если в этом репозитории внешние PR рассматриваются как запросы на функцию; `/triage` читает этот флаг.)_

Если установлено `yes`, PR проходят те же метки и состояния, что и issue, с использованием эквивалентных команд `gh pr`:

- **Прочитать PR**: `gh pr view <number>`, затем `gh pr view <number> --comments` (вне TTY `--comments` печатает только комментарии, без тела PR), а для diff — `gh pr diff <number>`.
- **Список внешних PR для триажа**: `gh api --paginate 'repos/{owner}/{repo}/pulls?state=open' --jq '.[] | select(.author_association | IN("OWNER","MEMBER","COLLABORATOR") | not) | {number, title, author: .user.login, author_association, labels: [.labels[].name]}'`.
- **Комментарий / метка / закрытие**: `gh pr comment`, `gh pr edit --add-label`/`--remove-label`, `gh pr close`.

В GitHub issue и PR используют общее пространство номеров, поэтому `#42` может быть и тем и другим: определите через `gh pr view 42`, а при необходимости — через `gh issue view 42`.

## Когда навык говорит «опубликовать в трекере задач»

Создайте GitHub issue.

## Когда навык говорит «получить нужный тикет»

Прочитайте его, как описано в разделе **Прочитать issue** выше.

## Операции wayfinding

Используются навыком `/wayfinder`. **Карта** — это одно issue с **дочерними** issue в качестве тикетов.

- **Карта**: одно issue с меткой `wayfinder:map`, содержащее Notes / Decisions-so-far / Fog. `gh issue create --label wayfinder:map`.
- **Дочерний тикет**: issue, связанное с картой как GitHub sub-issue (см. **Сделать issue подзадачей родительской**). Там, где sub-issues недоступны, добавьте ребёнка в список задач в теле карты и `Part of #<map>` в начало тела дочерней задачи. Метки: `wayfinder:<type>` (`research`/`prototype`/`grilling`/`task`). После взятия тикет назначается на исполняющего разработчика.
- **Blocking**: см. **Blocking** в разделе «Соглашения».
- **Frontier-запрос**: перечислите открытые sub-issues карты без назначенного исполнителя и без открытых блокеров, в порядке карты; побеждает первая. `gh api --paginate repos/{owner}/{repo}/issues/<map>/sub_issues --jq '.[] | select(.state == "open" and (.assignees | length) == 0 and .issue_dependencies_summary.blocked_by == 0) | "#\(.number) \(.title)"'`. Без sub-issues читайте детей из списка задач карты и исключайте тех, у кого есть исполнитель или открытая issue в строке `Blocked by`.
- **Взять**: `gh issue edit <n> --add-assignee @me`, первая запись в сессии.
- **Решить**: `gh issue comment <n> --body "<answer>"`, затем `gh issue close <n>`, затем добавьте ссылку на контекст (gist + ссылка) под заголовком `## Decisions so far` в карте.
