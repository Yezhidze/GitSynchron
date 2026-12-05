# Основная документация GitSynchron

GitSynchron — десктопное приложение на C# / Avalonia UI для синхронизации
репозиториев через GitHub API.

## Стек

- **UI:** Avalonia UI + MVVM (CommunityToolkit.Mvvm)
- **Данные:** SQLite + Dapper
- **Тесты:** xUnit
- **Документация:** DocFX
- **CI/CD:** GitHub Actions

## Структура решения

```
GitSynchron.slnx
├─ Directory.Packages.props        # Централизованное управление версиями пакетов (CPM)
├─ src/
│  ├─ GitSynchron.Core/            # Домен, клиент GitHub API, DAL (SQLite + Dapper)
│  └─ GitSynchron.App/             # Avalonia UI + MVVM + DI
├─ tests/
│  └─ GitSynchron.Core.Tests/      # xUnit-тесты
└─ docs/                           # Конфигурация DocFX
```

## Git flow

Проект использует модель ветвлений (ветки):

- `main` — стабильная, релизная ветка;
- `develop` — интеграционная ветка разработки;
- `feature/*` — функциональные ветки от `develop`;
- `release/*` — подготовка релизов;
- `hotfix/*` — срочные исправления в `main`.

Соглашения о коммитах — [Conventional Commits](https://www.conventionalcommits.org/ru/v1.0.0/),
версионирование — [SemVer](https://semver.org/lang/ru/).

## Сборка и тесты

```bash
dotnet restore
dotnet build GitSynchron.slnx
dotnet test GitSynchron.slnx
```

## Документация (DocFX)

```bash
dotnet tool restore
dotnet tool run docfx docfx.json --serve
```

Сайт документации строится в `docs/_site`.

## Настройка доступа к GitHub API

При необходимости укажите персональный токен в конфигурации приложения в секции
`GitHub:Token` (например, `appsettings.json`). Без токена доступны только
публичные репозитории.

> Известная транзитивная зависимость `Tmds.DBus.Protocol 0.21.2` (используется
> Avalonia для Linux D-Bus) помечена в advisory; для Windows-клиента код ветки не
> выполняется и обновится вместе с версией Avalonia.