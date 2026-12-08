# Архитектура

GitSynchron построен по принципу чистой архитектуры с явным разделением слоёв.
Ниже описаны проекты решения и их ответственность.

## Проекты

### GitSynchron.Core

Доменный слой, не зависящий от инфраструктуры и UI.

- **Abstractions/** — интерфейсы сервисов и репозиториев
  (`IGitHubApiClient`, `ISyncItemRepository`).
- **Models/** — доменные модели (`GitHubRepository`, `SyncItem`).
- **Services/** — реализации доменных сервисов (`GitHubApiClient`).
- **Exceptions/** — типизированные исключения домена (`GitHubApiException`,
  `GitSynchronException`).

### GitSynchron.Infrastructure

Реализация инфраструктурных интересов: персистентность.

- **Persistence/** — репозиторий `SyncItemRepository` на SQLite + Dapper,
  регистрация которых выполнена через dependency injection.

### GitSynchron.App

Тонкий слой представления (Avalonia UI).

- **ViewModels/** — view-модели (`MainViewModel`, `ViewModelBase`).
- **Views/** — окна и элементы (`MainWindow`).
- **ViewLocator.cs** — сопоставляет view-модель с представлением по соглашению.

## Поток данных

1. `MainViewModel` вызывает `IGitHubApiClient` для получения репозиториев.
2. `GitHubApiClient` выполняет HTTP-запрос к GitHub API и маппит ответ
   в модели `GitHubRepository`.
3. Репозиторий `ISyncItemRepository` (реализация в Infrastructure) сохраняет
   историю операций в локальную SQLite-базу (журнал удалений).

## Зависимости

```
App → Core
App → Infrastructure
Infrastructure → Core
Tests → Core, Infrastructure
```

Core не зависит от Infrastructure и UI, что упрощает тестирование и замену
внешних сервисов.