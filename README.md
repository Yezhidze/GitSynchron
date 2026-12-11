# GitSynchron

[![CI](https://github.com/Yezhidze/GitSynchron/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/Yezhidze/GitSynchron/actions/workflows/ci.yml)
[![Документация](https://img.shields.io/badge/docs-GitHub%20Pages-blue)](https://yezhidze.github.io/GitSynchron/)
[![Архитектура в Holst](https://img.shields.io/badge/architecture-Holst-orange)](https://app.holst.so/invite/0da17131-dcb8-41ec-a6e4-bef19f6e7975)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

**GitSynchron** — кроссплатформенное десктопное приложение для **массового удаления репозиториев GitHub**. Это его главная цель: войти по токену, увидеть все свои репозитории, отметить ненужные и удалить их за один проход, не открывая страницу каждого репозитория вручную.

> ⚠️ **Удаление репозитория на GitHub необратимо.** Восстановить его после удаления нельзя (в обычных случаях). Перед запуском проверяйте список выбранных репозиториев и по возможности сначала пробуйте приложение на тестовом аккаунте.

## ✨ Что умеет приложение

| Возможность | Как это работает |
|---|---|
| 🔑 Вход по токену | Персональный токен GitHub вводится в окне входа. По умолчанию он хранится только в памяти, пока программа открыта. Одновременно работает **один аккаунт**: чтобы сменить аккаунт, нажмите «Выйти» и войдите с другим токеном. |
| 💾 Сохранённые аккаунты | По желанию (флажок **«Запомнить токен»**) токен сохраняется в защищённом хранилище паролей системы, а логин, замаскированный токен и срок действия появляются в выпадающем списке на экране входа: `Yezhidze · ghp_…a1b2 · до 31.12.2026`. Подробнее — в разделе [Сохранённые аккаунты](#-сохранённые-аккаунты). |
| 📋 Список репозиториев | Все репозитории: личные, приватные и репозитории организаций. Цветные значки «Приватный», «Форк», «Архив». |
| 🔎 Поиск и фильтры | Поиск по названию и описанию, фильтры «Только форки» и «Только приватные» (работают вместе с поиском). Выбор галочками, «Выбрать все». Скрытые поиском репозитории теряют галочку, чтобы нельзя было удалить то, чего не видно. |
| ✅ Подтверждение | Окно перед удалением: список выбранных репозиториев, предупреждение про форки и обязательная галочка «я понимаю». |
| 🗑️ Массовое удаление | Удаление по одному с индикатором прогресса и кнопкой **«Остановить»**. |
| 📴 Отложенное удаление | Если во время удаления пропал интернет, приложение не считает это ошибкой репозиториев, а предлагает **«Отложить»** или **«Отменить»**. При «Отложить» оставшиеся репозитории ждут в очереди, приложение само проверяет подключение (раз в 10 секунд, есть кнопка «Повторить сейчас») и продолжает удаление, когда интернет вернётся. Очередь хранится только в памяти: если закрыть программу, она пропадёт. |
| 📄 Итоговый отчёт | Сколько репозиториев удалено, какие завершились ошибкой и какие пропущены. Его можно сохранить в текстовый файл кнопкой **«Сохранить отчёт»**. |
| 🗄️ Журнал операций | Локальный журнал в SQLite: вход, загрузка списка и каждый репозиторий операции удаления — удалён, ошибка (с текстом) или пропущен (с причиной). Все записи одного запуска удаления связаны общим идентификатором операции (`OperationId`). |
| 📊 Окно «Журнал» | Кнопка на экране списка. Записи от новых к старым, фильтры по датам, результату (успех / ошибка / пропущен) и поиск по аккаунту, репозиторию и тексту ошибки. **«Экспорт в CSV»** сохраняет только записи, которые сейчас видны в таблице. |

## 🛠️ Технологии

| Технология | Для чего |
|---|---|
| **C# / .NET 10** | Язык и платформа |
| **Avalonia UI** | Кроссплатформенный интерфейс (Windows, Linux, macOS) |
| **MVVM** (CommunityToolkit.Mvvm) | Разделение экрана и логики |
| **GitHub REST API** | Проверка токена, список и удаление репозиториев |
| **SQLite + Dapper** | Локальный журнал операций |
| **System.Text.Json** | Файл сохранённых аккаунтов `accounts.json` |
| **Хранилища паролей ОС** | Windows Credential Manager (P/Invoke `advapi32`), macOS Keychain (`security`), Linux libsecret (`secret-tool`) |
| **xUnit** | Автоматические тесты |
| **CPM** (Central Package Management) | Все версии пакетов в `Directory.Packages.props` |
| **DocFX** | Документация и справочник API |
| **GitHub Actions** | Сборка, тесты, сборки под три ОС и публикация документации |

## 🏗️ Архитектура

```mermaid
flowchart LR
    App["GitSynchron.App<br/>Avalonia, MVVM, экраны"] --> Core["GitSynchron.Core<br/>модели, IGitHubService, GitHubService,<br/>JournalService, SavedAccount, ITokenStore"]
    App --> Infra["GitSynchron.Infrastructure<br/>SQLite + Dapper, журнал, CSV,<br/>accounts.json, хранилища токенов"]
    Infra --> Core
    Core -->|HttpClient| GH["GitHub REST API"]
    Infra --> DB[("gitsynchron.db<br/>таблица Log")]
    Infra --> Json[("accounts.json<br/>метаданные аккаунтов")]
    Infra --> Vault[["Хранилище паролей ОС<br/>Credential Manager / Keychain / libsecret"]]
    Tests["GitSynchron.Tests<br/>xUnit"] -.-> App
```

| Проект | Что в нём |
|---|---|
| `GitSynchron.Core` | Модели (в том числе `SavedAccount`, `TokenMask`, `TokenType`), интерфейсы `IGitHubService`, `ILogRepository`, `ISavedAccountsRepository`, `ITokenStore`, сервисы `GitHubService`, `GitHubTokenHeaders`, `JournalService`, ошибки. Не знает об интерфейсе, базе данных и файлах. |
| `GitSynchron.Infrastructure` | Журнал: создание базы, `LogRepository`, экспорт CSV. Сохранённые аккаунты: `JsonSavedAccountsRepository` и хранилища токенов для Windows, macOS и Linux (`TokenStoreFactory`). |
| `GitSynchron.App` | Окна Avalonia и view-модели экранов, DI. Экраны показываются внутри главного окна: `ViewLocator` подбирает представление по имени view-модели. |
| `GitSynchron.Tests` | Тесты xUnit с поддельными объектами вместо сети и окон. |

База журнала создаётся при запуске в папке данных пользователя (`%LocalAppData%\GitSynchron\gitsynchron.db`). Если база осталась от старой версии без столбца `OperationId`, столбец добавляется автоматически.

CSV-файл журнала сохраняется в кодировке UTF-8 с BOM, а в качестве разделителя используется `;`: так Excel с русскими региональными настройками открывает русский текст без «кракозябр» и сразу раскладывает данные по столбцам.

Подробнее — в статье [Архитектура](docs/articles/architecture.md). Схемы архитектуры и пользовательского сценария на доске: **[Архитектура проекта в Holst](https://app.holst.so/invite/0da17131-dcb8-41ec-a6e4-bef19f6e7975)** (только просмотр).

## 💾 Сохранённые аккаунты

Функция включается только по желанию пользователя. Без флажка «Запомнить токен» программа работает как раньше: токен живёт только в памяти.

- **Где токен.** Сам токен хранится **только в защищённом хранилище паролей системы**: на Windows в Диспетчере учётных данных (запись `GitSynchron:логин`), на macOS в связке ключей (сервис `GitSynchron`), на Linux в libsecret через `secret-tool` (атрибуты `service=GitSynchron`, `account=логин`). Если на системе такого хранилища нет (например, на Linux не установлена программа `secret-tool` из пакета `libsecret-tools`), флажок «Запомнить токен» не показывается.
- **Где список аккаунтов.** В файле `accounts.json`: на Windows `%APPDATA%\GitSynchron\accounts.json`, на Linux и macOS `~/.config/GitSynchron/accounts.json`. В нём **нет токена**, только логин, адрес аватара, вид токена (`Classic` / `FineGrained`), последние 4 символа, срок действия, права (`X-OAuth-Scopes`) и время последнего входа.
- **Срок действия.** GitHub сообщает срок в заголовке `github-authentication-token-expiration`. Если до окончания осталось 7 дней или меньше или срок уже прошёл, на экране входа появляется предупреждение.
- **Если токен перестал работать.** Когда GitHub отвечает 401 на сохранённый токен, аккаунт сам удаляется из списка и из хранилища, а программа об этом сообщает.

**Как удалить сохранённый токен:**

1. В программе: выберите аккаунт в списке и нажмите **«Удалить из списка»**. Удалятся и запись в `accounts.json`, и токен из хранилища системы.
2. Вручную, если программа недоступна:
   - Windows: «Панель управления → Диспетчер учётных данных → Учётные данные Windows» → запись `GitSynchron:логин` → «Удалить»;
   - macOS: `security delete-generic-password -s GitSynchron -a логин`;
   - Linux: `secret-tool clear service GitSynchron account логин`;
   - затем удалите файл `accounts.json` (или запись из него).

Сам токен на GitHub при этом не отзывается. Чтобы он перестал действовать совсем, удалите его на GitHub: Settings → Developer settings → Personal access tokens.

## 🚀 Сборка, запуск и тесты

**Предварительные требования:** [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0) и Git.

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

## 🧪 Тесты

Тесты написаны на xUnit и лежат в `tests/GitSynchron.Tests`. Сеть и GitHub в тестах не используются:
вместо них подставляются поддельные объекты из папки `Fakes` (`FakeHttpHandler`, `FakeGitHubService`,
`FakeLogRepository`, `FakeFileDialogService`, `FakeTokenStore`, `FakeSavedAccountsRepository`, `FakeCommandRunner`, `FakeTimeProvider`),
а журнал проверяется на настоящей SQLite в оперативной памяти. Настоящее хранилище паролей системы в CI не используется:
единственный тест с настоящим Диспетчером учётных данных выполняется только на Windows и не в CI.

| Папка / класс | Тестов | Что проверяет |
|---|---|---|
| `Services/GitHubServiceTests` | 19 | Адреса и заголовки запросов, постраничная загрузка, ошибки 401/403/404/429/5xx, нет сети, тайм-аут, отмена, срок и права токена из заголовков ответа |
| `ViewModels/LoginViewModelTests` | 4 | Кнопка «Войти», успешный и неудачный вход, запись входа в журнал |
| `ViewModels/LoginViewModelSavedAccountsTests` | 16 | Выпадающий список, подстановка токена, «Запомнить токен», «Удалить из списка», удаление после 401, предупреждение о сроке, работа без хранилищ |
| `Accounts/TokenMaskTests` | 9 | Вид токена по префиксу, последние 4 символа, короткий и пустой токен |
| `Accounts/SavedAccountTests` | 6 | Текст для списка, создание записи после входа, в JSON нет токена |
| `Accounts/SavedAccountExpiryTests` | 5 | Предупреждения «скоро истечёт» и «истёк» |
| `Accounts/GitHubTokenHeadersTests` | 10 | Разбор заголовков срока действия и прав токена |
| `Accounts/JsonSavedAccountsRepositoryTests` | 10 | Файл `accounts.json` во временной папке: чтение и запись, замена по логину без учёта регистра, удаление, испорченный файл, параллельная запись |
| `Accounts/TokenStoreTests` | 13 | Выбор хранилища под систему, «не поддерживается», команды `security` и `secret-tool` (токен через stdin), настоящий Credential Manager только на Windows |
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
| **Всего** | **174** | |

## 📚 Документация (DocFX)

Опубликованная документация: https://yezhidze.github.io/GitSynchron/ (обновляется после слияния в `main`).

| Статья | О чём |
|---|---|
| [Начало работы](docs/articles/getting-started.md) | Клонирование, сборка, запуск, настройка токена |
| [Архитектура](docs/articles/architecture.md) | Проекты, зависимости, поток данных |
| [Сохранённые аккаунты](docs/articles/saved-accounts.md) | `accounts.json`, хранилища паролей Windows/macOS/Linux, экран входа, удаление токена |
| [GitHub API и интерфейс](docs/articles/github-and-ui.md) | `GitHubService`, ошибки, экраны, удаление и пропажа интернета, связь с журналом |
| [База данных и журнал](docs/articles/journal.md) | Где лежит база, таблица `Log`, миграция, `OperationId`, CSV, окно журнала |
| [CI/CD](docs/articles/ci-cd.md) | Задачи GitHub Actions, self-contained сборки, публикация на GitHub Pages |
| [Git flow](docs/articles/git-flow.md) | Ветки и работа через Pull Request |

```bash
dotnet tool restore
dotnet tool run docfx docs/docfx.json --serve
# открыть http://localhost:8080
```

Сайт строится в `docs/_site`, справочник API — из XML-комментариев к коду. Публикация на GitHub Pages происходит по push в `main`.

## 👥 Над проектом работали

| Участник | Зона ответственности |
|---|---|
| Разработчик 1 — Yezhidze | Интерфейс (Avalonia, MVVM) и работа с GitHub API: вход, список репозиториев, поиск и выбор, подтверждение, удаление с прогрессом |
| Разработчик 2 — Agira | База данных и журнал: SQLite + Dapper, журнал операций, отчёты, экспорт в CSV |

## 📁 Структура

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
│   └── articles/ (architecture, ci-cd, getting-started, git-flow, github-and-ui, journal, saved-accounts)
├── src/
│   ├── GitSynchron.Core/            # Модели, IGitHubService, GitHubService, JournalService, ошибки; SavedAccount, ITokenStore
│   ├── GitSynchron.Infrastructure/  # Журнал: SQLite + Dapper, экспорт CSV; accounts.json и хранилища токенов
│   └── GitSynchron.App/             # Avalonia UI, view-модели экранов, DI
└── tests/
    └── GitSynchron.Tests/           # xUnit: Fakes, Services, ViewModels, Journal, Accounts
```

## 📄 Лицензия

Пока не определена (MIT по умолчанию).
