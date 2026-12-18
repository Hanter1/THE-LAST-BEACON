# Contributing

THE LAST BEACON is one Unity project with one composition root. Changes land on `main` through a pull request. Do not force-push `main`.

## Branches

- `main` is the line you clone and the line a pull request targets.
- `feature/<short-name>` for a slice of work.
- `fix/<short-name>` for a defect.

Keep a branch to one purpose. Do not mix a combat timing change with a shore mesh rebuild.

Old `feature/*` branches stay until someone confirms they are fully reachable from `main`. Do not delete them in passing.

## Commits

From this point, the subject uses a prefix:

- `feat:` a player-facing slice
- `fix:` a defect
- `refactor:` behavior unchanged
- `docs:` documentation only
- `test:` tests only
- `art:` meshes, materials, textures
- `chore:` tooling, ignore rules, packages

One sentence, the reason, not a file list. Older commits in the history do not use the prefix. Do not rewrite them.

## Pull requests

Use the pull request template. Say what a person can do in Play Mode that they could not do before, or what broke and how you checked it.

A combat, movement, camera, or navmesh change needs the numbers: what stayed the same. Do not retune light, heavy, dodge, block, or speeds inside an unrelated visual change.

## Tests

Edit Mode tests live in `Assets/TheLastBeacon/Tests/EditMode`. Play Mode tests live in `Assets/TheLastBeacon/Tests/PlayMode`. Run the tests that cover the code you touched. The filter does not accept `|`.

Do not run a second `GameBootstrap` in a test scene that already has one. Combat actor ids collide.

## Unity meta and scenes

- Commit `.meta` files next to new assets.
- Do not commit `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `Build/`, `Builds/`, or `*.slnx`.
- Do not move or rename an imported asset unless the change is the task. GUIDs in `.meta` files are the references.
- Do not save the open scene from Play Mode.
- `Assets/Scenes/Prototype_Arena.unity` stays the flat arena. Shore work stays on `Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity`.
- Do not add the shore to Build Settings unless the task says the player build should include it.

## Architecture

- `TheLastBeacon.Domain` and `TheLastBeacon.Application` must not reference `UnityEngine`.
- One `GameComposer` / `GameBootstrap` builds the session. No service locator. No second owner of the same character state.
- One Animator on the player. Root motion stays off.
- Do not add a second combat id source.

Shore editor tools belong in `TheLastBeacon.EditorTools`. They bake visuals. They do not own combat rules.

## Secrets

No tokens, passwords, or machine-local package caches. `ProjectSettings/Packages/` stays untracked.
