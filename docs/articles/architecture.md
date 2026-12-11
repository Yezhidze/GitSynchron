# Архитектура

GitSynchron построен по принципу чистой архитектуры с явным разделением слоёв.
Ниже описаны проекты решения и их ответственность.

## Проекты

### GitSynchron.Core

Доменный слой, не зависящий от инфраструктуры и UI.

- **Abstractions/** — интерфейсы сервисов и репозиториев
  (`IGitHubService`, `ILogRepository`, `Accounts/ISavedAccountsRepository`, `Accounts/ITokenStore`).
- **Models/** — доменные модели (`Repo`, `GitHubUser`), `Models/Journal`:
  запись журнала `LogEntry` с перечислениями `LogAction` и `LogResult`, итог операции `OperationSummary`,
  и `Models/Accounts`: сохранённый аккаунт `SavedAccount`, маска токена `TokenMask`, вид токена `TokenType`.
- **Services/** — `GitHubService` (запросы к GitHub REST API), `GitHubTokenHeaders` (срок и права токена
  из заголовков ответа), `GitHubErrorTranslator` (понятные сообщения об ошибках) и `JournalService` (запись событий в журнал).
- **Exceptions/** — типизированные исключения домена (`GitHubApiException`,
  `GitSynchronException`).

### GitSynchron.Infrastructure

Реализация инфраструктурных интересов: персистентность.

- **Persistence/** — `LogDatabase` (путь к базе в папке данных пользователя и
  создание таблицы `Log` при первом запуске), `LogRepository` (запись, чтение и
  экспорт журнала в CSV через Dapper) и `CsvWriter` (разделитель `;`, экранирование значений).
- **Accounts/** — `JsonSavedAccountsRepository`: список сохранённых аккаунтов в `accounts.json`
  (только метаданные, без токенов), атомарная запись и `SemaphoreSlim`.
- **Secrets/** — хранилища токенов: `WindowsCredentialTokenStore` (Credential Manager через P/Invoke),
  `MacKeychainTokenStore` (`security`), `LinuxSecretToolTokenStore` (`secret-tool`), `UnsupportedTokenStore`,
  фабрика `TokenStoreFactory` и запуск внешних программ `ICommandRunner` / `CommandRunner`.
- **ServiceCollectionExtensions** — метод `AddGitSynchronInfrastructure()`
  регистрирует журнал, сохранённые аккаунты и хранилище токенов в DI и сразу создаёт базу, если её нет.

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

1. `LoginViewModel` загружает сохранённые аккаунты (`ISavedAccountsRepository`); при выборе аккаунта токен
   подставляется из `ITokenStore`. Токен проверяется через `IGitHubService.GetCurrentUserAsync`; при флажке
   «Запомнить токен» токен уходит в хранилище системы, а метаданные — в `accounts.json`.
2. `ReposViewModel` загружает все репозитории (`GetRepositoriesAsync`,
   постранично по 100), фильтрует и отмечает их.
3. `ConfirmViewModel` показывает предупреждение, `DeleteViewModel` удаляет
   репозитории по одному (`DeleteRepositoryAsync`) и собирает отчёт.
4. Каждое действие записывается в журнал через `JournalService` → `ILogRepository`
   (реализация `LogRepository` в Infrastructure, локальная база SQLite). Все репозитории одного запуска
   удаления получают общий `OperationId`.
5. `JournalViewModel` показывает журнал с фильтрами и выгружает показанные записи в CSV.

Подробнее: [GitHub API и интерфейс](github-and-ui.md), [База данных и журнал](journal.md),
[Сохранённые аккаунты](saved-accounts.md).

Схемы архитектуры и пользовательского сценария: [Архитектура проекта в Holst](https://app.holst.so/invite/0da17131-dcb8-41ec-a6e4-bef19f6e7975) (только просмотр).

## Внешние системы

| Система | Кто работает | Для чего |
|---|---|---|
| GitHub REST API | `GitHubService` (Core) | Проверка токена, список и удаление репозиториев |
| `gitsynchron.db` (SQLite) | `LogRepository` (Infrastructure) | Журнал операций |
| `accounts.json` | `JsonSavedAccountsRepository` (Infrastructure) | Метаданные сохранённых аккаунтов, без токенов |
| Хранилище паролей ОС | `ITokenStore` (Infrastructure) | Сами токены: Credential Manager, Keychain, libsecret |

## Зависимости

```
App → Core
App → Infrastructure
Infrastructure → Core
Tests → Core, Infrastructure, App
```

Core не зависит от Infrastructure и UI, что упрощает тестирование и замену
внешних сервисов.