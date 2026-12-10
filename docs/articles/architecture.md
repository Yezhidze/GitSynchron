# Архитектура

GitSynchron построен по принципу чистой архитектуры с явным разделением слоёв.
Ниже описаны проекты решения и их ответственность.

## Проекты

### GitSynchron.Core

Доменный слой, не зависящий от инфраструктуры и UI.

- **Abstractions/** — интерфейсы сервисов и репозиториев
  (`IGitHubService`, `ILogRepository`).
- **Models/** — доменные модели (`Repo`, `GitHubUser`) и `Models/Journal`:
  запись журнала `LogEntry` с перечислениями `LogAction` и `LogResult`.
- **Services/** — `GitHubService` (запросы к GitHub REST API) и
  `GitHubErrorTranslator` (понятные сообщения об ошибках).
- **Exceptions/** — типизированные исключения домена (`GitHubApiException`,
  `GitSynchronException`).

### GitSynchron.Infrastructure

Реализация инфраструктурных интересов: персистентность.

- **Persistence/** — `LogDatabase` (путь к базе в папке данных пользователя и
  создание таблицы `Log` при первом запуске), `LogRepository` (запись, чтение и
  экспорт журнала в CSV через Dapper) и `CsvWriter` (экранирование запятых и кавычек).
- **ServiceCollectionExtensions** — метод `AddGitSynchronInfrastructure()`
  регистрирует журнал в DI и сразу создаёт базу, если её нет.

### GitSynchron.App

Тонкий слой представления (Avalonia UI).

- **ViewModels/** — view-модели экранов: `LoginViewModel`, `ReposViewModel`
  (+ `RepoItemViewModel`), `ConfirmViewModel`, `DeleteViewModel` и
  `MainViewModel`, который переключает экраны.
- **Models/** — `DeletionResult`, строка итогового отчёта об удалении.
- **Views/** — главное окно (`MainWindow`) и экраны `LoginView`, `ReposView`, `ConfirmView`, `DeleteView`.
- **ViewLocator.cs** — сопоставляет view-модель с представлением по соглашению.

## Поток данных

1. `LoginViewModel` проверяет токен через `IGitHubService.GetCurrentUserAsync`.
2. `ReposViewModel` загружает все репозитории (`GetRepositoriesAsync`,
   постранично по 100), фильтрует и отмечает их.
3. `ConfirmViewModel` показывает предупреждение, `DeleteViewModel` удаляет
   репозитории по одному (`DeleteRepositoryAsync`) и собирает отчёт.
4. Журнал `ILogRepository` (реализация `LogRepository` в Infrastructure) хранит
   историю операций в локальной SQLite-базе и умеет выгружать её в CSV.
   Запись из экранов удаления будет подключена на следующем шаге.

## Зависимости

```
App → Core
App → Infrastructure
Infrastructure → Core
Tests → Core, Infrastructure
```

Core не зависит от Infrastructure и UI, что упрощает тестирование и замену
внешних сервисов.