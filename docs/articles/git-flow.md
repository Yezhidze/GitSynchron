# Git flow

Проект использует модель ветвлений **Git Flow**.

## Основные ветки

- `main` — стабильная. Содержит только публикуемые версии.
- `develop` — интеграционная ветка, из которой ведётся разработка.

## Вспомогательные ветки

- `feature/*` — новое функциональное развитие. Создаётся из `develop`,
  вливается обратно в `develop`.
- `release/*` — подготовка релиза. Создаётся из `develop`, после стабилизации
  вливается в `main` и `develop`.
- `hotfix/*` — срочные исправления. Создаётся из `main`, вливается в `main`
  и `develop`.

## Типовой цикл

```bash
# новая функция
git checkout develop
git checkout -b feature/my-feature
# ... работа ...
git commit -m "feat: describe change"
git checkout develop
git merge --no-ff feature/my-feature
git branch -d feature/my-feature
```

## Версионирование и коммиты

- Сообщения коммитов — [Conventional Commits](https://www.conventionalcommits.org/ru/v1.0.0/).
- Версии — [SemVer](https://semver.org/lang/ru/).
- Расчёт следующей версии выполняется по набору коммитов
  (см. навык `commit-conventions`).