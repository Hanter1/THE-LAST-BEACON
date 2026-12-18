# Git-аудит до консолидации

Дата снимка: 2026-12-18. Remote: `https://github.com/Hanter1/THE-LAST-BEACON.git`.

Это снимок до слияния. Итог записан в `Documentation/Development/REPOSITORY_CLEANUP_REPORT.md`: `main` и `feature/fallen-guard` указывают на `4ec3bd5` и запушены без force. Параллельная ветка `cursor/land-prototype-0af7` не сливалась и не удалялась.

Ниже текст на момент остановки, до коммита `4ec3bd5`.

## Состояние на момент аудита

| | |
| --- | --- |
| Текущая ветка | `feature/fallen-guard` |
| HEAD | `65868221a77689fcdf3b857524177e3fa259f3f7` |
| Сообщение | Make the shore a surface you can walk and stand up on after death. |
| Автор HEAD | Dmitry Pirogov |
| Совпадает с remote | да, `origin/feature/fallen-guard` |
| Теги | нет |
| `origin/HEAD` | `origin/main` |

`git fetch origin` сдвинул только remote-tracking ссылку `origin/feature/forgotten-shore-environment`: `a109394` → `9310836`. Локальные ветки не переключались и не сливались.

## Ветки и их HEAD

Локально нет `main` и `develop`. Они есть только на origin.

| Ветка | HEAD | Уникальные коммиты относительно `feature/fallen-guard` |
| --- | --- | --- |
| `origin/main` | `ae0db5e` Initial commit | 0. Вся ветка уже предок живой линии |
| `origin/develop` | `2199a70` Add target lock-on, directional dodge, and enemy telegraph. | 0. Совпадает с `feature/combat-polish` |
| `origin/feature/combat-polish` | `2199a70` | 0 |
| `origin/feature/character-animation` | `0394502` Add Forgotten Shore with bonfire rest, fall respawn, and enemy reset. | 0 |
| `feature/forgotten-shore-environment` | `a109394` Give Forgotten Shore a cold sea, stone, and overcast grade. | 0. Локальная ветка отстаёт от origin |
| `origin/feature/forgotten-shore-environment` | `9310836` Merge pull request #2 from Hanter1/feature/player-character-visuals | 1 merge-коммит. Дерево файлов совпадает с уже входящим `c9f4d07`: `git diff c9f4d07 9310836` пустой |
| `origin/feature/player-character-visuals` | `c9f4d07` Play the ranger's existing clips in step with combat. | 0 |
| `origin/feature/ranger-sword` | `89a0e94` Give the ranger a dark arming sword instead of the practice cube. | 0. Предок `feature/fallen-guard` |
| `feature/fallen-guard` | `6586822` | живая линия. На 27 коммитов впереди `origin/main` |
| `origin/cursor/land-prototype-0af7` | `3eb16bb` Add Cursor rules for the project layering. | 2 коммита, не входящие в живую линию: `025d7bc`, `3eb16bb` |

Живая история от `ae0db5e`:

`ae0db5e` → `82a236d` (арена) → `2199a70` (develop / combat-polish) → анимация и берег → `a109394` → `c9f4d07` → `89a0e94` → `f342fb0` … → `6586822`.

`cursor/land-prototype-0af7` ответвляется от `ae0db5e` другим коммитом `025d7bc` и не влита. Это второй, более ранний импорт прототипа: те же слои Domain / Application / Infrastructure / Presentation, свои ProjectSettings и README. В живой линии тот же каркас уже заменён коммитом `82a236d` и всей последующей игрой. Прямое слияние ожидаемо даст конфликты почти по всему проекту. Единственный файл, которого нет в текущем дереве: `.cursor/rules/the-last-beacon.mdc`. В текущем дереве есть `.cursor/mcp.json`, которого на той ветке нет.

## Незакоммиченное дерево

Оно не входит ни в один коммит. Пока оно не сохранено отдельным коммитом, переключать ветку и сливать `main` нельзя: часть файлов будет конфликтовать со сменой ветки, часть можно потерять при неосторожном reset.

Изменённые файлы, которые относятся к берегу (маяк, горизонт, туман, Dark Rock на крутом скате, руины):

- `Assets/TheLastBeacon/Editor/ForgottenShoreArtPass.cs`
- `Assets/TheLastBeacon/Editor/ForgottenShoreMeshes.cs`
- `Assets/_Project/Art/Environment/ForgottenShore/Shaders/ShoreTriplanar.shader`
- материалы `CliffVisual`, `RockBoulderDry`, `RockBoulderCracked`, `DryRiverPebbles`, `PathPebbles`
- `Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity`

Новые файлы берега и библиотеки текстур: `CoastalScrub`, `DistantPeak`, `RuinedBlocks`, `BeaconMasonry`, `BeaconGlass`, `Wilds/`, `Assets/_Project/Art/Textures/`, сцена `TextureLibrary_Preview.unity`, документы `TASK_026` и `TASK_027`, игровые кадры `task027-game-*.png`.

Не связаны со сценой и раньше намеренно не коммитились:

- `Packages/manifest.json`, `Packages/packages-lock.json`
- `ProjectSettings/EditorBuildSettings.asset`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/URPProjectSettings.asset`
- `THE LAST BEACON.slnx`
- `ProjectSettings/Packages/`
- неиспользуемые меши `CliffRidge_*` и `*_Shell.asset` (сцена на них не ссылается)

## Что уже можно сказать про будущее объединение

В `main` войдёт вся живая линия, если после сохранения рабочего дерева сделать обычный merge `feature/fallen-guard` в `main`. Squash не нужен: истории связаны через `ae0db5e`. `develop` и остальные feature-ветки, кроме двух пунктов ниже, уже достижимы из `6586822`.

Не сливать без отдельного решения:

1. Рабочее дерево. Сначала отдельный коммит на `feature/fallen-guard`, без `git add .`, без Packages/ProjectSettings/slnx, если они по-прежнему случайная грязь редактора.
2. `cursor/land-prototype-0af7`. Параллельный прототип. Не merge «как есть».
3. Merge-коммит `9310836`. Нового содержимого нет. Его можно не переносить: оба родителя уже в живой линии.

Ветки не удалялись. Force push не выполнялся. `git reset --hard` и `git clean` не выполнялись.
