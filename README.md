# GitSynchron

[![CI](https://github.com/Yezhidze/GitSynchron/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/Yezhidze/GitSynchron/actions/workflows/ci.yml)
[![Документация](https://img.shields.io/badge/docs-GitHub%20Pages-blue)](https://yezhidze.github.io/GitSynchron/)

**GitSynchron** — кроссплатформенное десктопное приложение для **массового удаления репозиториев GitHub**. Это его главная цель: войти по токену, увидеть все свои репозитории, отметить ненужные и удалить их за один проход, не открывая страницу каждого репозитория вручную.

> ⚠️ **Удаление репозитория на GitHub необратимо.** Восстановить его после удаления нельзя (в обычных случаях). Перед запуском проверяйте список выбранных репозиториев и по возможности сначала пробуйте приложение на тестовом аккаунте.

## Что умеет приложение

- Вход по персональному токену GitHub (токену нужна область доступа `delete_repo`, см. ниже). Одновременно работает **один аккаунт**: чтобы сменить аккаунт, нажмите «Выйти» и войдите с другим токеном.
- Показывает список ваших репозиториев: личных, приватных и репозиториев организаций.
- Поиск по названию и описанию, фильтры «Только форки» и «Только приватные» (работают вместе с поиском), выбор галочками, «Выбрать все».
- Окно подтверждения перед удалением: список выбранных репозиториев и предупреждение.
- Удаление по одному с индикатором прогресса и кнопкой **«Остановить»**.
- Если во время удаления пропал интернет, приложение не считает это ошибкой репозиториев, а предлагает **«Отложить»** или **«Отменить»**. При «Отложить» оставшиеся репозитории ждут в очереди, приложение само проверяет подключение (раз в 10 секунд, есть кнопка «Повторить сейчас») и продолжает удаление, когда интернет вернётся. Очередь хранится только в памяти: если закрыть программу, она пропадёт.
- Итоговый отчёт: сколько репозиториев удалено, какие завершились ошибкой и какие пропущены. Его можно сохранить в текстовый файл кнопкой **«Сохранить отчёт»**.
- Локальный журнал операций в SQLite: вход, загрузка списка и каждый репозиторий операции удаления — удалён, ошибка (с текстом) или пропущен (с причиной). Все записи одного запуска удаления связаны общим идентификатором операции (`OperationId`).
- Окно **«Журнал»** (кнопка на экране списка): записи от новых к старым, фильтры по датам, результату (успех / ошибка / пропущен) и поиск по аккаунту, репозиторию и тексту ошибки, кнопка **«Экспорт в CSV»** (сохраняются только записи, которые сейчас видны в таблице).

## Состояние проекта

Курсовой проект, сдача — 12 декабря 2026 года.

| Блок | Что сделано | Статус |
|---|---|---|
| 0. Git flow и GitHub | Репозиторий, ветки `main`/`develop`, правило «в `develop` только через Pull Request» | ✅ |
| 1. CPM | Все версии пакетов в `Directory.Packages.props`, добавлен DataGrid, убраны лишние пакеты | ✅ |
| 2. Модели Core | `Repo`, `GitHubUser`, интерфейс `IGitHubService`, `GitHubApiException` | ✅ |
| 3. GitHub API | `GitHubService`: проверка токена, постраничная загрузка, удаление; русские сообщения об ошибках; регистрация в DI | ✅ |
| 4. MVVM | `LoginViewModel`, `ReposViewModel`, `ConfirmViewModel`, `DeleteViewModel`, `MainViewModel` | ✅ |
| 5. Окна Avalonia | Экраны входа, списка (DataGrid), подтверждения и удаления с итоговым отчётом; стиль опасной кнопки | ✅ |
| 6. Журнал | `ILogRepository`, `LogEntry`, таблица `Log` в SQLite (Dapper), `JournalService` (запись входа, загрузки списка и каждого удаления), `OperationId` и итог операции, экспорт в CSV, `JournalViewModel` и окно журнала | ✅ |
| 7. CI/CD | GitHub Actions: сборка и тесты на каждый Pull Request (с итогами тестов), сборка программы под Windows, Linux и macOS, публикация документации на GitHub Pages | ✅ |
| 8. DocFX и сдача | XML-комментарии, статьи в `docs/articles`, README; ручная проверка на тестовом аккаунте и слияние в `develop` | 🔶 идёт сдача |
| Тесты | 102 теста xUnit: GitHub API, view-модели, журнал, CSV, окно журнала | ✅ |

База журнала создаётся при запуске в папке данных пользователя (`%LocalAppData%\GitSynchron\gitsynchron.db`). Если база осталась от старой версии без столбца `OperationId`, столбец добавляется автоматически.

CSV-файл журнала сохраняется в кодировке UTF-8 с BOM, а в качестве разделителя используется `;`: так Excel с русскими региональными настройками открывает русский текст без «кракозябр» и сразу раскладывает данные по столбцам.
Приложение запускается и показывает экран входа; дальше пользователь проходит список, подтверждение и удаление. Экраны показываются внутри главного окна: `ViewLocator` подбирает представление по имени view-модели.

## Технологии

- **C# / .NET 10**
- **Avalonia UI** — кроссплатформенный интерфейс (Windows, Linux, macOS)
- **MVVM** (CommunityToolkit.Mvvm)
- **GitHub REST API** — проверка токена, список и удаление репозиториев
- **SQLite + Dapper** — локальный журнал операций
- **xUnit** — автоматические тесты
- **CPM** (Central Package Management) — все версии пакетов в `Directory.Packages.props`
- **DocFX** — документация
- **GitHub Actions** — сборка, тесты, сборка программы под три ОС и публикация документации (CI/CD)

## Какой токен нужен

Создайте personal access token в настройках GitHub (Settings → Developer settings → Personal access tokens) с областями доступа:

| Область | Зачем |
|---|---|
| `repo` | чтение списка, в том числе приватных репозиториев |
| `delete_repo` | удаление репозиториев |
| `read:org` | репозитории организаций (если нужны) |

Токен вводится в окне входа приложения и никуда, кроме GitHub, не отправляется. Не публикуйте токен в коде и в репозитории.

## Предварительные требования

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

## Сборка, запуск и тесты

```bash
dotnet restore GitSynchron.sln
dotnet build GitSynchron.sln -c Release
dotnet run --project src/GitSynchron.App
dotnet test GitSynchron.sln
```

Перед каждым Pull Request запускайте `dotnet build` и `dotnet test`: оба должны пройти без ошибок.

Готовые сборки под Windows, Linux и macOS можно скачать со страницы запуска CI
([Actions](https://github.com/Yezhidze/GitSynchron/actions/workflows/ci.yml) → нужный запуск → Artifacts):
`GitSynchron-win-x64`, `GitSynchron-linux-x64`, `GitSynchron-osx-x64`, `GitSynchron-osx-arm64`.
Сборки самодостаточные (self-contained), .NET устанавливать не нужно.

## Тесты

Тесты написаны на xUnit и лежат в `tests/GitSynchron.Tests`. Сеть и GitHub в тестах не используются:
вместо них подставляются поддельные объекты из папки `Fakes` (`FakeHttpHandler`, `FakeGitHubService`,
`FakeLogRepository`, `FakeFileDialogService`), а журнал проверяется на настоящей SQLite в оперативной памяти.

| Папка / класс | Тестов | Что проверяет |
|---|---|---|
| `Services/GitHubServiceTests` | 16 | Адреса и заголовки запросов, постраничная загрузка, ошибки 401/403/404/429/5xx, нет сети, тайм-аут, отмена |
| `ViewModels/LoginViewModelTests` | 4 | Кнопка «Войти», успешный и неудачный вход, запись входа в журнал |
| `ViewModels/ReposViewModelTests` | 11 | Загрузка, поиск, фильтры «Только форки» / «Только приватные», выбор, кнопка «Журнал» |
| `ViewModels/ConfirmViewModelTests` | 2 | Подсчёт форков, обязательная галочка подтверждения |
| `ViewModels/DeleteViewModelTests` | 9 | Удаление по одному, ошибки, «Остановить», запись каждого репозитория в журнал, «Сохранить отчёт» |
| `ViewModels/DeferredDeleteTests` | 8 | Пропажа интернета: «Отложить», «Повторить сейчас», «Отменить», остановка во время ожидания |
| `ViewModels/MainViewModelTests` | 2 | Переходы между экранами, открытие журнала и возврат к списку |
| `ViewModels/JournalViewModelTests` | 17 | Фильтры журнала по датам, результату и поиску, экспорт показанных записей, сообщения |
| `Journal/LogRepositoryTests` | 7 | Запись и чтение журнала на SQLite в памяти, порядок, номер операции, защита от SQL-инъекций |
| `Journal/LogDatabaseTests` | 5 | Путь к базе, создание файла и таблицы, миграция старой базы, регистрация в DI |
| `Journal/CsvExportTests` | 14 | Разделитель `;`, BOM, экранирование, заголовок, местное время, экспорт выбранных записей |
| `Journal/JournalServiceTests` | 3 | Записи входа, загрузки, удаления и пропуска; ошибки базы не ломают программу |
| `Journal/OperationSummaryTests` | 4 | Итог операции и текст отчёта |
| **Всего** | **102** | |

## Документация (DocFX)

Опубликованная документация: https://yezhidze.github.io/GitSynchron/ (обновляется после слияния в `main`).

```bash
dotnet tool restore
dotnet tool run docfx docs/docfx.json --serve
# открыть http://localhost:8080
```

Сайт строится в `docs/_site`, справочник API — из XML-комментариев к коду. Публикация на GitHub Pages происходит по push
в `main` (см. `.github/workflows/ci.yml` и [docs/articles/ci-cd.md](docs/articles/ci-cd.md)). Статьи о частях проекта:
[GitHub API и интерфейс](docs/articles/github-and-ui.md), [База данных и журнал](docs/articles/journal.md).

## Над проектом работают двое

| Участник | Зона ответственности |
|---|---|
| Разработчик 1 | Интерфейс (Avalonia, MVVM) и работа с GitHub API: вход, список репозиториев, поиск и выбор, подтверждение, удаление с прогрессом |
| Разработчик 2 | База данных и журнал: SQLite + Dapper, журнал операций, отчёты, экспорт в CSV |

Правила работы в Git — в [docs/articles/git-flow.md](docs/articles/git-flow.md): своя ветка `feature/...` из `develop`, слияние в `develop` только через Pull Request.

## Структура

```
GitSynchron/
├── GitSynchron.sln
├── global.json
├── dotnet-tools.json
├── Directory.Build.props
├── Directory.Packages.props
├── .editorconfig
├── .gitattributes
├── .gitignore
├── README.md
├── .github/workflows/ci.yml
├── docs/
│   ├── docfx.json
│   ├── index.md
│   ├── toc.yml
│   └── articles/ (architecture, ci-cd, getting-started, git-flow, github-and-ui, journal)
├── src/
│   ├── GitSynchron.Core/            # Модели, IGitHubService, GitHubService, JournalService, ошибки
│   ├── GitSynchron.Infrastructure/  # Журнал: SQLite + Dapper, экспорт CSV
│   └── GitSynchron.App/             # Avalonia UI, view-модели экранов, DI
└── tests/
    └── GitSynchron.Tests/           # xUnit: Fakes, Services, ViewModels, Journal
```

Подробнее — в `docs/index.md`.

## Лицензия

Пока не определена (MIT по умолчанию).
