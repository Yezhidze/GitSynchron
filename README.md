# GitSynchron

**GitSynchron** — кроссплатформенное десктопное приложение для **массового удаления репозиториев GitHub**. Это его главная цель: войти по токену, увидеть все свои репозитории, отметить ненужные и удалить их за один проход, не открывая страницу каждого репозитория вручную.

> ⚠️ **Удаление репозитория на GitHub необратимо.** Восстановить его после удаления нельзя (в обычных случаях). Перед запуском проверяйте список выбранных репозиториев и по возможности сначала пробуйте приложение на тестовом аккаунте.

## Что умеет приложение

- Вход по персональному токену GitHub (токену нужна область доступа `delete_repo`, см. ниже).
- Показывает список ваших репозиториев: личных, приватных и репозиториев организаций.
- Поиск по названию и описанию, выбор галочками, «Выбрать все».
- Окно подтверждения перед удалением: список выбранных репозиториев и предупреждение.
- Удаление по одному с индикатором прогресса и кнопкой **«Остановить»**.
- Итоговый отчёт: сколько репозиториев удалено и какие операции завершились ошибкой.
- Локальный журнал операций в SQLite с экспортом в CSV.

## Технологии

- **C# / .NET 10**
- **Avalonia UI** — кроссплатформенный интерфейс (Windows, Linux, macOS)
- **MVVM** (CommunityToolkit.Mvvm)
- **GitHub REST API** — проверка токена, список и удаление репозиториев
- **SQLite + Dapper** — локальный журнал операций
- **xUnit** — автоматические тесты
- **CPM** (Central Package Management) — все версии пакетов в `Directory.Packages.props`
- **DocFX** — документация
- **GitHub Actions** — сборка, тесты и публикация документации (CI/CD)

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

## Документация (DocFX)

```bash
dotnet tool restore
dotnet tool run docfx docs/docfx.json --serve
# открыть http://localhost:8080
```

Сайт строится в `docs/_site`. Публикация на GitHub Pages происходит по push
в `main` (см. `.github/workflows/ci.yml`).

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
│   └── articles/ (architecture, ci-cd, getting-started, git-flow)
├── src/
│   ├── GitSynchron.Core/            # Abstractions, Exceptions, Models, Services
│   ├── GitSynchron.Infrastructure/  # Persistence (SQLite + Dapper)
│   └── GitSynchron.App/             # Avalonia UI + MVVM + DI
└── tests/
    └── GitSynchron.Tests/           # xUnit
```

Подробнее — в `docs/index.md`.

## Лицензия

Пока не определена (MIT по умолчанию).
