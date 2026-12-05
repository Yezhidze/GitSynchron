# GitSynchron

Десктопное приложение для синхронизации репозиториев через GitHub API.
Стек: **C# / .NET 10, Avalonia UI, MVVM (CommunityToolkit), SQLite + Dapper, xUnit**.
Документация — **DocFX**, CI/CD — **GitHub Actions**.

## Возможности

- Получение списка репозиториев пользователя/организации через GitHub API.
- Хранение истории синхронизации в локальной SQLite-базе (Dapper).
- Чистая MVVM-архитектура с асинхронными командами.
- Централизованное управление версиями пакетов (CPM).

## Предварительные требования

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)

## Сборка и запуск

```bash
dotnet restore
dotnet build GitSynchron.slnx
dotnet run --project src/GitSynchron.App
```

## Тесты

```bash
dotnet test GitSynchron.slnx
```

## Документация

```bash
dotnet tool restore
dotnet tool run docfx docfx.json --serve
# открыть http://localhost:8080
```

## Структура

Подробнее — в `docs/index.md`.

## Лицензия

Пока не определена (MIT по умолчанию).