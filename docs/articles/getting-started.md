# Начало работы

В этом разделе описано, как получить, собрать и запустить GitSynchron.

## Предварительные требования

- [.NET SDK 10.0](https://dotnet.microsoft.com/download/dotnet/10.0)
- Git

## Клонирование

```bash
git clone <URL репозитория>
cd GitSynchron
```

После клонирования рекомендуется переключиться на ветку разработки:

```bash
git checkout develop
```

## Восстановление и сборка

```bash
dotnet restore GitSynchron.sln
dotnet build GitSynchron.sln -c Release
```

## Запуск приложения

```bash
dotnet run --project src/GitSynchron.App
```

## Запуск тестов

```bash
dotnet test GitSynchron.sln
```

## Настройка доступа к GitHub API

Персональный токен задаётся в конфигурации приложения (секция `GitHub:Token`).
Без токена доступны только публичные репозитории.

> Не коммитьте токены в репозиторий. Для CI используйте secrets (см. `articles/ci-cd.md`).