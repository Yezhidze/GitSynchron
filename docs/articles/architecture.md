# Архитектура

GitSynchron построен по принципу чистой архитектуры с явным разделением слоёв.
Ниже описаны проекты решения и их ответственность.

## Проекты

### GitSynchron.Core

Доменный слой, не зависящий от инфраструктуры и UI.

- **Abstractions/** — интерфейсы сервисов и репозиториев
  (`IGitHubService`, `ILogRepository`).
- **Models/** — доменные модели (`Repo`, `GitHubUser`) и `Models/Journal`:
  запись журнала `LogEntry` с перечислениями `LogAction` и `LogResult`, итог операции `OperationSummary`.
- **Services/** — `GitHubService` (запросы к GitHub REST API),
  `GitHubErrorTranslator` (понятные сообщения об ошибках) и `JournalService` (запись событий в журнал).
- **Exceptions/** — типизированные исключения домена (`GitHubApiException`,
  `GitSynchronException`).

### GitSynchron.Infrastructure

Реализация инфраструктурных интересов: персистентность.

- **Persistence/** — `LogDatabase` (путь к базе в папке данных пользователя и
  создание таблицы `Log` при первом запуске), `LogRepository` (запись, чтение и
  экспорт журнала в CSV через Dapper) и `CsvWriter` (разделитель `;`, экранирование значений).
- **ServiceCollectionExtensions** — метод `AddGitSynchronInfrastructure()`
  регистрирует журнал в DI и сразу создаёт базу, если её нет.

### GitSynchron.App

Тонкий слой представления (Avalonia UI).

- **ViewModels/** — view-модели экранов: `LoginViewModel`, `ReposViewModel`
  (+ `RepoItemViewModel`), `ConfirmViewModel`, `DeleteViewModel`, `JournalViewModel` и
  `MainViewModel`, который переключает экраны.
- **Services/** — `IFileDialogService` и `FileDialogService`: окно «Сохранить как» через `StorageProvider`.
- **Models/** — `DeletionResult`, строка итогового отчёта об удалении.
- **Views/** — главное окно (`MainWindow`) и экраны `LoginView`, `ReposView`, `ConfirmView`, `DeleteView`, `JournalView`.
- **ViewLocator.cs** — сопоставляет view-модель с представлением по соглашению.

## Поток данных

1. `LoginViewModel` проверяет токен через `IGitHubService.GetCurrentUserAsync`.
2. `ReposViewModel` загружает все репозитории (`GetRepositoriesAsync`,
   постранично по 100), фильтрует и отмечает их.
3. `ConfirmViewModel` показывает предупреждение, `DeleteViewModel` удаляет
   репозитории по одному (`DeleteRepositoryAsync`) и собирает отчёт.
4. Каждое действие записывается в журнал через `JournalService` → `ILogRepository`
   (реализация `LogRepository` в Infrastructure, локальная база SQLite). Все репозитории одного запуска
   удаления получают общий `OperationId`.
5. `JournalViewModel` показывает журнал с фильтрами и выгружает показанные записи в CSV.

Подробнее: [GitHub API и интерфейс](github-and-ui.md), [База данных и журнал](journal.md).

## Зависимости

```
App → Core
App → Infrastructure
Infrastructure → Core
Tests → Core, Infrastructure, App
```

Core не зависит от Infrastructure и UI, что упрощает тестирование и замену
внешних сервисов.