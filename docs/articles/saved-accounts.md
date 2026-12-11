# Сохранённые аккаунты

На экране входа можно не вводить токен каждый раз, а выбрать сохранённый аккаунт из выпадающего списка.
Функция включается только по желанию: без флажка «Запомнить токен» программа работает как раньше,
и токен живёт только в памяти.

## Главное правило: токен отдельно от списка

| Что | Где хранится | Почему |
|---|---|---|
| Логин, адрес аватара (сохраняется, но в списке пока не показывается), вид токена, последние 4 символа, срок, права, время входа | `accounts.json` (обычный файл) | Это не секрет, по этим данным токен не восстановить |
| Сам токен | Хранилище паролей системы | Система шифрует его ключом пользователя; в обычные файлы токен не попадает никогда |

Путь к `accounts.json` берётся из `Environment.SpecialFolder.ApplicationData`:

- Windows: `%APPDATA%\GitSynchron\accounts.json`;
- Linux и macOS: `~/.config/GitSynchron/accounts.json`.

Пример содержимого:

```json
[
  {
    "Login": "Yezhidze",
    "AvatarUrl": "https://avatars.githubusercontent.com/u/1",
    "TokenType": "Classic",
    "TokenTail": "a1b2",
    "ExpiresAt": "2026-12-31T00:00:00+00:00",
    "Scopes": [ "delete_repo", "repo" ],
    "LastLoginAt": "2026-12-11T20:00:00+00:00"
  }
]
```

## Классы

| Класс | Проект | Назначение |
|---|---|---|
| `SavedAccount` | Core | Запись списка (record). `DisplayText` — текст для списка: `Yezhidze · ghp_…a1b2 · до 31.12.2026` или `… · бессрочный`. `GetExpiryWarning` — предупреждение о сроке. `FromLogin` — запись по ответу GitHub, без самого токена |
| `TokenMask`, `TokenType` | Core | Вид токена по префиксу (`ghp_` — классический, `github_pat_` — fine-grained, другой префикс — `Unknown`) и последние 4 символа |
| `GitHubTokenHeaders` | Core | Разбор заголовков `github-authentication-token-expiration` (срок) и `X-OAuth-Scopes` (права) |
| `ISavedAccountsRepository` | Core | Интерфейс списка: `GetAllAsync`, `SaveAsync` (добавить или заменить по логину), `RemoveAsync` |
| `ITokenStore` | Core | Интерфейс хранилища токенов: `IsSupported`, `SaveTokenAsync`, `GetTokenAsync`, `DeleteTokenAsync` |
| `JsonSavedAccountsRepository` | Infrastructure | `accounts.json` через System.Text.Json: атомарная запись, `SemaphoreSlim`, испорченный файл — пустой список |
| `WindowsCredentialTokenStore` | Infrastructure | Диспетчер учётных данных Windows через P/Invoke (`CredWriteW`, `CredReadW`, `CredDeleteW`, `CredFree`), запись `GitSynchron:логин` |
| `MacKeychainTokenStore` | Infrastructure | Связка ключей macOS через программу `security` |
| `LinuxSecretToolTokenStore` | Infrastructure | libsecret через `secret-tool` (ставится пакетом `libsecret-tools`), токен передаётся через stdin |
| `UnsupportedTokenStore` | Infrastructure | Для систем без хранилища: `IsSupported = false`, ничего не сохраняет |
| `TokenStoreFactory` | Infrastructure | Выбирает хранилище через `OperatingSystem.IsWindows()` / `IsMacOS()` / `IsLinux()` |
| `LoginViewModel`, `LoginView` | App | Выпадающий список, «Запомнить токен», «Удалить из списка», предупреждение о сроке |

Регистрация в DI — в `AddGitSynchronInfrastructure()`: оба хранилища — singleton
(один объект на программу, значит, и один `SemaphoreSlim` на файл).

## Срок действия и права токена

`GitHubService.GetCurrentUserAsync` (запрос `GET /user`) читает заголовки ответа и кладёт их в `GitHubUser`:

- `github-authentication-token-expiration: 2026-12-31 00:00:00 UTC` → `TokenExpiresAt` (UTC). Заголовка нет — `null`, токен бессрочный;
- `X-OAuth-Scopes: repo, delete_repo` → `TokenScopes`. У fine-grained токенов заголовок пустой — список пуст.

Непонятное значение не ломает вход: срок просто считается неизвестным.

## Как работает экран входа

1. При открытии экрана `LoginViewModel` загружает список из `accounts.json`.
2. Выбор аккаунта: токен берётся из хранилища системы и подставляется в поле токена. Поле скрыто точками (`PasswordChar`), токен на экране не виден.
3. Если срок истёк или осталось 7 дней и меньше, показывается предупреждение.
4. «Войти»: при успехе и включённом флажке «Запомнить токен» токен сохраняется в хранилище, а запись (`SavedAccount.FromLogin`) — в `accounts.json`; время последнего входа обновляется.
5. Ошибка 401 на подставленном сохранённом токене: аккаунт удаляется из списка и хранилища, пользователь видит сообщение. Если пользователь вписал другой токен вручную, сохранённый аккаунт не трогается.
6. «Удалить из списка» удаляет и запись, и токен.

Одновременно по-прежнему работает один аккаунт. Флажок «Запомнить токен» виден, только если `ITokenStore.IsSupported`.
Ошибка хранилища при сохранении не мешает войти: сохранение — только удобство.

## Как удалить сохранённый токен вручную

- Windows: «Панель управления → Диспетчер учётных данных → Учётные данные Windows» → `GitSynchron:логин` → «Удалить»;
- macOS: `security delete-generic-password -s GitSynchron -a логин`;
- Linux: `secret-tool clear service GitSynchron account логин`;
- затем удалите `accounts.json` или запись из него.

Токен на самом GitHub при этом не отзывается: для этого удалите его в Settings → Developer settings → Personal access tokens.

## Безопасность: что важно знать

- `secret-tool` получает токен через **stdin**: аргументы командной строки видны другим процессам пользователя (`ps`, `/proc/<pid>/cmdline`), а stdin — нет.
- `security` на macOS принимает пароль только аргументом `-w`, поэтому на время записи (доли секунды) токен виден в списке процессов этого же пользователя. В журналы и на экран он не выводится.
- Внешние программы запускаются без командной оболочки (`ProcessStartInfo.ArgumentList`), поэтому символы в логине не могут превратиться в команду.

## Тесты

- `JsonSavedAccountsRepositoryTests` — настоящий файл во временной папке: запись и чтение, замена по логину без учёта регистра, удаление, испорченный файл, параллельная запись.
- `TokenStoreTests` — выбор хранилища, `UnsupportedTokenStore`, команды `security` и `secret-tool` через поддельный `FakeCommandRunner`. Настоящий Credential Manager проверяется одним тестом только на Windows и не в CI.
- `LoginViewModelSavedAccountsTests` — экран входа с `FakeTokenStore`, `FakeSavedAccountsRepository` и `FakeTimeProvider`.
- `TokenMaskTests`, `SavedAccountTests`, `SavedAccountExpiryTests`, `GitHubTokenHeadersTests` — модель и разбор заголовков.
