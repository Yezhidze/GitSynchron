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
│   ├── GitSynchron.Infrastructure/  # Журнал: SQLite + Dapper, экспорт CSV; accounts.json и хранилища токенов
│   └── GitSynchron.App/             # Avalonia UI + MVVM + DI
├── tests/
│   └── GitSynchron.Tests/           # xUnit-тесты: Services, ViewModels, Journal, Accounts, Fakes
└── docs/                            # DocFX документация
```

## Навигация

- [Начало работы](articles/getting-started.md)
- [Архитектура](articles/architecture.md)
- [GitHub API и интерфейс](articles/github-and-ui.md)
- [База данных и журнал](articles/journal.md)
- [Сохранённые аккаунты](articles/saved-accounts.md)
- [CI/CD](articles/ci-cd.md)
- [Git flow](articles/git-flow.md)
- [Архитектура проекта в Holst](https://app.holst.so/invite/0da17131-dcb8-41ec-a6e4-bef19f6e7975) — схемы архитектуры и пользовательского сценария (только просмотр)