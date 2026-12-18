# Отчёт: что вошло в основную линию

Дата: 2026-12-18. Снимок до слияния: `Documentation/Development/GIT_AUDIT.md`.

## Что сделано

Незакоммиченный берег сохранён отдельным коммитом на `feature/fallen-guard`, затем эта ветка влита в `main` обычным слиянием от `ae0db5e`. Историю не переписывали. Squash не использовался. Force push не использовался. Старые ветки не удалялись.

В коммит берега и оформления вошло только то, чем сцена или документация пользуются:

- маяк, стекло, дальние гребни, кусты и сосны;
- туман 0.003, Dark Rock на крутом скате, стены `RuinedBlocks`;
- библиотека CC0-текстур и сцена сравнения `TextureLibrary_Preview`;
- отчёты TASK 026 и TASK 027 и их игровые кадры;
- README, README_RU, LICENSE (MIT на свой код), THIRD_PARTY_NOTICES, CONTRIBUTING, CHANGELOG, шаблоны GitHub;
- `.gitignore` дополнительно не берёт `*.slnx` и `ProjectSettings/Packages/`.

Не вошло, файлы на диске не удалялись:

- `Packages/manifest.json` и `packages-lock.json` с локальными пакетами AI;
- `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings.asset`, `URPProjectSettings.asset`;
- `THE LAST BEACON.slnx`;
- `ProjectSettings/Packages/`;
- неиспользуемые меши `CliffRidge_*` и `*_Shell.asset`.

## Ветки

`main` получает живую линию `feature/fallen-guard`, включая ranger-sword, визуал персонажа, берег и этот коммит. `develop` и остальные feature-ветки, кроме двух ниже, уже были предками этой линии.

Не сливались:

- параллельный ранний прототип. Конфликт с текущей игрой ожидаем, в `main` не вливался. Ветка позже снята с remote, имя в документах не хранится.
- merge-коммит `9310836` — новых файлов относительно уже входящего `c9f4d07` нет.

## Лицензия

Свой код и свои тексты — MIT, copyright 2026 Dmitry Pirogov. Quaternius и Poly Haven остаются CC0. Это записано в `THIRD_PARTY_NOTICES.md`.

## Проверка

- `git add` был по явным путям, не `git add .`
- сцена арены и Build Settings в коммит не входили
- боевые тайминги этим коммитом не менялись

## Push

Обычный push, без `--force`.

| Ветка | Было на origin | Стало |
| --- | --- | --- |
| `main` | `ae0db5e` | `4ec3bd5` |
| `feature/fallen-guard` | `6586822` | `4ec3bd5` |

`main` продвинулся fast-forward на 28 коммитов. Адрес: https://github.com/Hanter1/THE-LAST-BEACON
