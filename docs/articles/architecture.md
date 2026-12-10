# Архитектура

GitSynchron построен по принципу чистой архитектуры с явным разделением слоёв.
Ниже описаны проекты решения и их ответственность.

## Проекты

### GitSynchron.Core

Доменный слой, не зависящий от инфраструктуры и UI.

- **Abstractions/** — интерфейсы сервисов и репозиториев
  (`IGitHubService`, `ISyncItemRepository`).
- **Models/** — доменные модели (`Repo`, `GitHubUser`, `SyncItem`).
- **Services/** — `GitHubService` (запросы к GitHub REST API) и
  `GitHubErrorTranslator` (понятные сообщения об ошибках).
- **Exceptions/** — типизированные исключения домена (`GitHubApiException`,
  `GitSynchronException`).

### GitSynchron.Infrastructure

Реализация инфраструктурных интересов: персистентность.

- **Persistence/** — репозиторий `SyncItemRepository` на SQLite + Dapper,
  регистрация которых выполнена через dependency injection.

### GitSynchron.App

Тонкий слой представления (Avalonia UI).

- **ViewModels/** — view-модели экранов: `LoginViewModel`, `ReposViewModel`
  (+ `RepoItemViewModel`), `ConfirmViewModel`, `DeleteViewModel` и
  `MainViewModel`, который переключает экраны.
- **Models/** — `DeletionResult`, строка итогового отчёта об удалении.
- **Views/** — окна и элементы (`MainWindow`).
- **ViewLocator.cs** — сопоставляет view-модель с представлением по соглашению.

## Поток данных

1. `LoginViewModel` проверяет токен через `IGitHubService.GetCurrentUserAsync`.
2. `ReposViewModel` загружает все репозитории (`GetRepositoriesAsync`,
   постранично по 100), фильтрует и отмечает их.
3. `ConfirmViewModel` показывает предупреждение, `DeleteViewModel` удаляет
   репозитории по одному (`DeleteRepositoryAsync`) и собирает отчёт.
4. Репозиторий `ISyncItemRepository` (реализация в Infrastructure) сохраняет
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