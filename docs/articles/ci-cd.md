# CI/CD

Непрерывная интеграция и доставка реализованы через **GitHub Actions**.

## Workflow: `ci.yml`

Workflow запускается на push в ветки `main`/`develop` и на pull request.

Этапы:

1. **Setup .NET** — установка SDK 10.
2. **Restore** — восстановление пакетов.
3. **Build** — сборка в конфигурации `Release`.
4. **Test** — запуск xUnit-тестов со сбором покрытия (XPlat Code Coverage).
5. **Upload coverage** — публикация артефакта покрытия.

Дополнительная job `docs`:

- Восстанавливает DocFX-инструменты.
- Генерирует сайт документации из `docs/`.
- Публикует сайт на GitHub Pages при push в `main`.

## Секреты

Для работы с закрытыми репозиториями GitHub API в приложении используется
персональный токен. В CI его передают через секрет, например:

- `GH_TOKEN` — токен GitHub для авторизации API.

Секреты настраиваются в **Settings → Secrets and variables → Actions**.

## Локальный запуск

```bash
dotnet restore GitSynchron.sln
dotnet build GitSynchron.sln -c Release
dotnet test GitSynchron.sln
```