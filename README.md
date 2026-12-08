# GitSynchron

Десктопное приложение для синхронизации и удаления репозиториев через GitHub API.
Стек: **C# / .NET 10, Avalonia UI, MVVM (CommunityToolkit), SQLite + Dapper, xUnit**.
Документация — **DocFX**, CI/CD — **GitHub Actions**.

## Возможности

- Получение списка репозиториев пользователя/организации через GitHub API.
- Хранение истории синхронизации в локальной SQLite-базе (Dapper).
- Чистая MVVM-архитектура (Core / Infrastructure / App) с асинхронными командами.
- Централизованное управление версиями пакетов (CPM).

## Предварительные требования

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

## Сборка и запуск

```bash
dotnet restore GitSynchron.sln
dotnet build GitSynchron.sln -c Release
dotnet run --project src/GitSynchron.App
```

## Тесты

```bash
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
