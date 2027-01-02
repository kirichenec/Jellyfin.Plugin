# Jellyfin.Plugin.UserStats

[English](README.md) | **Русский**

![AI Assistant: Gemini](https://img.shields.io/badge/AI_Assistant-Gemini-1a73e8?logo=googlegemini&logoColor=white)

> Создано при поддержке Gemini.

**User Stats** — серверный плагин для Jellyfin 12.x (`net10.0`, `targetAbi: 12.0.0.0`), который формирует годовую статистику просмотров по каждому пользователю напрямую из локальных данных сервера.

## Возможности

- Годовая сводка по пользователю: общее время просмотра, количество воспроизведений видео, активные дни, самая длинная серия дней подряд и доля вечерних просмотров (`18:00–00:00`).
- Топ-6 сериалов и топ-6 фильмов с сортировкой по времени просмотра или числу запусков.
- Сохранение выбранного режима сортировки в `localStorage` (`userStats.settings`).
- Кликабельные карточки, открывающие страницу элемента в новой вкладке.
- Встроенная локализация на английский (`en`, по умолчанию) и русский (`ru`) на основе встроенных JSON-словарей (`Web/translations/*.json`).
- Нативные компоненты интерфейса и переменные темы Jellyfin.

## Установка через репозиторий плагинов

1. В Jellyfin откройте **Dashboard → Plugins → Repositories**.
2. Нажмите **+**, чтобы добавить новый репозиторий:
   - **Repository Name:** `kirichenec`
   - **Repository URL:** `https://raw.githubusercontent.com/kirichenec/Jellyfin.Plugin/master/solutionItems/manifest.json`
3. Сохраните репозиторий и запустите запланированную задачу **Check for Plugin Updates** (или перезапустите Jellyfin).
4. Откройте **Dashboard → Plugins → Catalog**, установите **User Stats** и перезапустите Jellyfin.
5. Откройте страницу отчёта из меню навигации панели управления в разделе **User Stats**.

## Скрипты разработки и публикации

Вспомогательные скрипты релиза находятся в `solutionItems/` и требуют .NET 10 SDK, Git и авторизованный GitHub CLI (`gh auth login`) для публикации.

### 1. Повышение версии и чейнджлог (`solutionItems/bump.ps1`)

Обновляет `version` и `changelog` в `src/Jellyfin.Plugin.UserStats/meta.json` и `<Version>` в `src/Jellyfin.Plugin.UserStats/Jellyfin.Plugin.UserStats.csproj`. Версия должна соответствовать формату `Major.Minor.Build.Revision`.

Передача строк чейнджлога массивом:

```powershell
cd solutionItems
.\bump.ps1 -Version 1.0.1.0 -Changelog '- Added sort mode persistence', '- Fixed poster sizing'
```

Передача многострочного чейнджлога:

```powershell
cd solutionItems
.\bump.ps1 -Version 1.0.1.0 -Changelog @"
- Added sort mode persistence
- Fixed poster sizing
"@
```

Либо не указывайте `-Changelog`, чтобы ввести строки интерактивно (пустая строка завершает ввод):

```powershell
.\bump.ps1 -Version 1.0.1.0
```

Закоммитьте обновлённые `meta.json` и `.csproj` перед публикацией.

### 2. Упаковка и публикация релиза (`solutionItems/pack.ps1`)

Запускает `dotnet publish -c Release`, упаковывает `Jellyfin.Plugin.UserStats.dll` (и остальные необходимые библиотеки), `meta.json` и `thumb.png` в `Jellyfin.Plugin.UserStats_<version>.zip`, вычисляет MD5-чексумму в нижнем регистре, обновляет `solutionItems/manifest.json`, коммитит и пушит манифест (`chore: update manifest for v<version>`), создаёт или обновляет вложение релиза `v<version>` на GitHub через `gh` и удаляет временные `stage/` и `.zip` при завершении.

Предварительная проверка сборки, чексуммы и diff файла `manifest.json` без коммита, пуша и создания релиза на GitHub:

```powershell
cd solutionItems
.\pack.ps1 -DryRun
```

Публикация релиза:

```powershell
.\pack.ps1
```

Повторный запуск `.\pack.ps1` без повышения версии обновляет чексумму в манифесте и перезаписывает существующий архив релиза (`--clobber`).

### 3. Повышение версии, коммит и публикация одной командой (`solutionItems/bump_and_pack.ps1`)

Выполняет `bump.ps1`, коммитит `src/Jellyfin.Plugin.UserStats/meta.json` и `src/Jellyfin.Plugin.UserStats/Jellyfin.Plugin.UserStats.csproj` (`chore: bump version to <version>`), а затем запускает `pack.ps1`, чтобы обновить и закоммитить `solutionItems/manifest.json`, отправить оба коммита и опубликовать архив в GitHub Releases.

Передайте строки чейнджлога массивом (или опустите `-Changelog` для интерактивного ввода):

```powershell
cd solutionItems
.\bump_and_pack.ps1 -Version 1.0.1.0 -Changelog '- Added sort mode persistence', '- Fixed poster sizing'
```

Предварительная проверка повышения версии, сборки, чексуммы и diff файла `manifest.json` без коммита, пуша и создания релиза на GitHub:

```powershell
.\bump_and_pack.ps1 -Version 1.0.1.0 -Changelog '- Test run' -DryRun
```

Принимает те же необязательные параметры `-Owner` (по умолчанию `kirichenec`) и `-Repo` (по умолчанию `Jellyfin.Plugin`), что и `pack.ps1`.

### 4. Автоматический релиз через Pull Request (`.github/workflows/release.yml`)

Слияние pull request в ветку `master` запускает `.github/workflows/release.yml` на `windows-latest`:

- Если в описании PR нет активного маркера релиза вне HTML-комментариев (`<!-- ... -->`), workflow завершается без повышения версии и публикации.
- Чтобы запустить релиз при слиянии, добавьте один из тегов в описание PR (шаблон подставляется из `.github/pull_request_template.md`) и заполните хотя бы один пункт в секции `## Changelog`:
  - `[release:revision]` → `Major.Minor.Build.(Revision + 1)`
  - `[release:patch]` (или `[release]`) → `Major.Minor.(Build + 1).0`
  - `[release:minor]` → `Major.(Minor + 1).0.0`
  - `[release:major]` → `(Major + 1).0.0.0`

```markdown
[release:patch]

## Summary
- Adjust poster grid spacing

## Changelog
- Fixed poster scaling on narrow viewports
```

Workflow читает `src/Jellyfin.Plugin.UserStats/meta.json`, вычисляет следующую версию и запускает `solutionItems/bump_and_pack.ps1` со встроенным `GITHUB_TOKEN` (требуется **Read and write permissions** в разделе **Settings → Actions → General → Workflow permissions**).

## Добавление нового языка

Строки клиентского интерфейса и подписи серверного отчёта читаются из одних и тех же встроенных JSON-словарей в `src/Jellyfin.Plugin.UserStats/Web/translations/`.

1. Скопируйте `src/Jellyfin.Plugin.UserStats/Web/translations/en.json` в файл `<code>.json`, используя двухбуквенный код языка ISO 639-1 в нижнем регистре (например, `de.json` или `es.json`).
   - `.csproj` уже включает `Web\translations\*.json` как `EmbeddedResource`, поэтому новые файлы встраиваются при сборке автоматически, а `detectLang()` передаёт нормализованный код языка напрямую на сервер (с откатом на `en.json`, если подходящего словаря нет).
2. Переведите все строковые значения, сохранив плейсхолдеры `{0}`, `{1}`, ... и токены форматирования дат (`{0:d MMMM}`).
   - Отсутствующие ключи автоматически берутся из `en.json`.
3. Если в новом языке правила множественного числа отличаются от английских (`One` для `1`, иначе `Many`) или восточнославянских (`One` / `Few` / `Many`), скорректируйте `switch` для `suffix` в `src/Jellyfin.Plugin.UserStats/Constants/Localization.cs` (`Plural`).
4. Пересоберите и опубликуйте новую версию через `solutionItems/bump_and_pack.ps1` (или `solutionItems/pack.ps1`).
