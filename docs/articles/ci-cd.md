# CI/CD

Непрерывная интеграция и сборка выполняются в **GitHub Actions**. Весь процесс описан в одном файле —
`.github/workflows/ci.yml`.

## Когда запускается

| Событие | Что происходит |
|---|---|
| Pull Request в `develop` или `main` | Сборка, тесты, сборка программы под три ОС, сборка документации |
| Push в `develop` или в ветку `feature/...` | То же самое: ошибка видна сразу после push, ещё до открытия Pull Request |
| Push в `main` | То же самое плюс публикация документации на GitHub Pages |
| Кнопка **Run workflow** (вкладка Actions) | Ручной запуск для любой ветки (`workflow_dispatch`) |

## Задачи (jobs)

| Задача | Что делает |
|---|---|
| `build-test` | `dotnet restore`, `dotnet build -c Release`, `dotnet test` с отчётом в формате TRX и сбором покрытия. На странице запуска (Summary) появляется таблица: сколько тестов всего, сколько прошло и какие упали. Результаты и покрытие сохраняются артефактом `test-results`. |
| `publish` | Запускается после успешных тестов. `dotnet publish` для `win-x64`, `linux-x64`, `osx-x64` и `osx-arm64` (матрица). Каждая сборка сохраняется артефактом `GitSynchron-<платформа>`, его можно скачать со страницы запуска. |
| `docs` | Собирает сайт документации DocFX (статьи из `docs/articles` и справочник API из XML-комментариев) и упаковывает его для GitHub Pages. |
| `pages` | Только для push в `main`: публикует собранный сайт на GitHub Pages. |

## Почему сборка self-contained

Программа публикуется вместе со средой .NET (`--self-contained true`). Архив получается больше (около 100 МБ),
зато на компьютере, где программу запускают, не нужно устанавливать .NET 10: достаточно распаковать архив и
запустить `GitSynchron.App` (`GitSynchron.App.exe` на Windows). Все четыре платформы собираются на одной машине
с Linux: .NET умеет собирать программу под другую ОС.

## Права workflow

По умолчанию у токена workflow есть только право чтения (`contents: read`). Задаче `pages` отдельно выданы
`pages: write` и `id-token: write` — этого достаточно, чтобы опубликовать сайт через официальные действия
`actions/upload-pages-artifact` и `actions/deploy-pages`.

Раньше документация публиковалась действием `peaceiris/actions-gh-pages`, которое делает `git push` в ветку
`gh-pages`. У токена не было права записи, поэтому push в `main` заканчивался ошибкой 403. Новый способ не
пишет в репозиторий вообще.

## Настройка GitHub Pages (один раз)

**Settings → Pages → Build and deployment → Source: GitHub Actions.** После этого каждый push в `main`
обновляет сайт документации.

## Локальная проверка перед Pull Request

```bash
dotnet build GitSynchron.sln
dotnet test GitSynchron.sln
dotnet tool restore
dotnet tool run docfx docs/docfx.json
```
