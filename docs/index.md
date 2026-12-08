# GitSynchron

GitSynchron — десктопное приложение на **C# / Avalonia UI** для синхронизации
репозиториев через **GitHub API**.

## Кратко

- **Язык / стек:** C# (.NET 10), Avalonia UI, MVVM (CommunityToolkit.Mvvm)
- **Данные:** SQLite (Dapper)
- **Тесты:** xUnit
- **Документация:** DocFX
- **CI/CD:** GitHub Actions

## Структура решения

```
GitSynchron/
├── GitSynchron.sln
├── global.json
├── dotnet-tools.json
├── Directory.Build.props
├── Directory.Packages.props
├── ...
├── src/
│   ├── GitSynchron.Core/            # Домен: Abstractions, Exceptions, Models, Services
│   ├── GitSynchron.Infrastructure/  # Persistence (SQLite + Dapper)
│   └── GitSynchron.App/             # Avalonia UI + MVVM + DI
├── tests/
│   └── GitSynchron.Tests/           # xUnit-тесты
└── docs/                            # DocFX документация
```

## Навигация

- [Начало работы](articles/getting-started.md)
- [Архитектура](articles/architecture.md)
- [CI/CD](articles/ci-cd.md)
- [Git flow](articles/git-flow.md)