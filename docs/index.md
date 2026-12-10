# GitSynchron

GitSynchron — кроссплатформенное десктопное приложение на **C# / Avalonia UI** для
**массового удаления репозиториев GitHub** через **GitHub API**.

> Удаление репозитория на GitHub необратимо — проверяйте выбор перед запуском.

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
│   ├── GitSynchron.Infrastructure/  # Журнал: SQLite + Dapper, экспорт CSV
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