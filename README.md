# THE LAST BEACON

**A dying world. A forgotten shore. One last beacon standing against the darkness.**

A dark-fantasy third-person action RPG, built in Unity 6. The combat is close, the checkpoint is a bonfire, and the first place you can walk is a cold coast with one lighthouse and one Fallen Guard.

This is an active prototype, not a finished commercial game.

![The ranger at the bonfire, with the lighthouse in the fog](Documentation/World/Shots/task027-game-after-plateau.png)

[![Unity](https://img.shields.io/badge/Unity-6000.3.30f1-111111?logo=unity)](ProjectSettings/ProjectVersion.txt)
[![C#](https://img.shields.io/badge/C%23-12-512BD4?logo=csharp)](Documentation/ARCHITECTURE.md)
[![URP](https://img.shields.io/badge/URP-17.3.0-4B8BBE)](Packages/manifest.json)
[![Status](https://img.shields.io/badge/status-in%20development-C9A227)](Documentation/DEVELOPMENT.md)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

Russian overview: [README_RU.md](README_RU.md)

## About the game

THE LAST BEACON is a Souls-like: a locked camera, stamina, a bonfire, and a fight you can lose. The reference is the genre — weight, distance, and a place that feels abandoned — not a copy of any existing game.

You play a ranger on Forgotten Shore. A path leaves a high plateau, drops to an open bowl, and ends at a single enemy. Rest at the bonfire. Die, and you come back to it. The lighthouse is the mark on the horizon.

The playable slice today is that shore and the combat loop on it. There is no quest log, no inventory, and no second region.

## Key features

### Implemented

- Third-person movement, sprint, and jump, driven by the Input System
- Light attack, heavy attack, dodge with invulnerability frames, and block
- Lock-on
- One enemy with chase, attack, and recovery
- Bonfire rest that refills health and stamina and restores the encounter
- Death, a return to the bonfire, and standing up after the death clip
- Forgotten Shore: a walkable descent, a combat bowl, ruins, and a lighthouse
- A layered C# architecture: Domain and Application do not reference the engine

### In development

- Shore materials and silhouette. The ground reads better than it did; the cliff is still one heightfield, and some dressing rocks are still simple meshes
- Combat edge cases that were not counted in the manual pass: exact damage numbers, lock-on under 0.75 m, early and late dodges
- The lighthouse and distant horizon are in the scene and still being judged by eye

### Planned

Only what the project documents already point at:

- More of the coast beyond the one guard
- Further environment art, using the CC0 library already in the repo, after a visual check
- More encounters. There is no second enemy type yet

## Screenshots

Game view, the in-game camera. Not the Unity Inspector and not the Scene view.

| Plateau and bonfire | Descent |
| --- | --- |
| ![Plateau](Documentation/World/Shots/task027-game-after-plateau.png) | ![Descent](Documentation/World/Shots/task027-game-after-descent.png) |

| Combat bowl and the Fallen Guard | Lighthouse |
| --- | --- |
| ![Arena](Documentation/World/Shots/task027-game-after-arena.png) | ![Lighthouse](Documentation/World/Shots/task027-game-after-lighthouse.png) |

## Technology

Checked against `Packages/manifest.json` and `ProjectSettings/ProjectVersion.txt`.

| Piece | Version | Role |
| --- | --- | --- |
| Unity | 6000.3.30f1 | Editor. 6.3 LTS line |
| C# | — | Game code |
| Universal Render Pipeline | 17.3.0 | Rendering |
| Input System | 1.20.2 | The only gameplay input path. The old `UnityEngine.Input` API is off |
| Cinemachine | 3.1.8 | Third-person follow camera |
| AI Navigation | 2.0.17 | NavMesh for the guard. The built-in AI module supplies `NavMeshAgent` |
| uGUI | 2.0.0 | Health and stamina |
| Test Framework | 1.6.0 | Edit Mode and Play Mode tests |
| Git | — | History on GitHub |

## Architecture

```text
Presentation  -->  Application  -->  Domain
     |
     +--------->  Infrastructure --> Application
```

| Assembly | Sees the engine | Job |
| --- | --- | --- |
| `TheLastBeacon.Domain` | No | Health, stamina, damage, combat timing, enemy modes |
| `TheLastBeacon.Application` | No | Motor, combat intents, the event bus, the session |
| `TheLastBeacon.Infrastructure` | Yes | Input System adapter |
| `TheLastBeacon.Presentation` | Yes | Player, camera, enemy body, UI, the one composition root |
| `TheLastBeacon.EditorTools` | Editor only | Shore blockout and art pass. Not in the player |

Rules that are actually enforced:

- Domain and Application do not reference `UnityEngine`
- One `GameComposer` builds the session. There is no service locator and no second source of truth for the same actor
- One `GameBootstrap` per playable scene. A second bootstrap duplicates combat ids
- `autoReferenced` is off. A new assembly must name what it is allowed to see
- Prefer composition. The enemy brain owns a state machine. It does not inherit a god class

The full map is [Documentation/ARCHITECTURE.md](Documentation/ARCHITECTURE.md). Decisions are in [Documentation/DECISIONS.md](Documentation/DECISIONS.md).

## Project structure

```text
Assets/TheLastBeacon/          Game code, tests, Quaternius art
Assets/_Project/               Shore scenes, environment art, texture library
Assets/Scenes/                 Prototype_Arena, the build-list scene
Assets/Settings/               URP assets
Documentation/                 Architecture, development, shore notes
Packages/                      Official Unity packages only
ProjectSettings/               Editor and player settings
```

Shore scenes and blockout live under `Assets/_Project` so the arena prototype stays where it was. Do not move imported assets to “tidy” a folder. Unity references are GUIDs in `.meta` files, and those files stay in Git.

## Getting started

1. Clone the repository.
2. Install Unity `6000.3.30f1` with the Windows build support you need.
3. Add the project folder in Unity Hub and open it. The first import resolves packages.
4. Wait until the Console is not compiling.
5. Open `Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity`.
6. Press Play.

That scene is the shore slice: spawn on the plateau, bonfire, descent, Fallen Guard. It is **not** in Build Settings. The only enabled build scene is `Assets/Scenes/Prototype_Arena.unity`, which builds a flat test arena at runtime. Opening the shore and pressing Play is the way to see the coast.

Controls: WASD move, mouse look, Shift sprint, Space jump, left mouse light attack, right mouse heavy attack, Alt dodge, Q block, middle mouse lock-on, E rest at the bonfire.

There is no downloadable player build in this repository.

## Development status

The combat loop on Forgotten Shore has been walked by a person: climb, rest, one guard, lock-on, light, heavy, block, dodge, death back at the bonfire, and the same guard restored after a rest. Exact damage numbers and a few lock-on edges were not separately counted. See [Documentation/World/TASK_024_Manual_Playtest.md](Documentation/World/TASK_024_Manual_Playtest.md).

Current work is the look of that shore, not a new ruleset. History of the passes: [CHANGELOG.md](CHANGELOG.md).

## Roadmap

### Completed

- Arena prototype, combat model, lock-on, dodge, block
- Character body, clips, and a sword
- Forgotten Shore blockout, bonfire, fall return, one Fallen Guard
- A walked combat slice on that shore

### In progress

- Shore readability: fog, rock materials, lighthouse, horizon
- Keeping the walk mesh and the colliders aligned with what you see

### Planned

- Another stretch of coast, only after this slice stays playable
- More than one enemy encounter
- A build-list entry for the shore, when the scene is meant to ship in a player build

## Contributing

Branch from `main`. Read [CONTRIBUTING.md](CONTRIBUTING.md) before a pull request. Do not commit `Library/`, `Temp/`, `UserSettings/`, or a generated `.slnx`.

## License

Original code and original documentation are under the [MIT License](LICENSE). Copyright 2026 Dmitry Pirogov.

Quaternius characters and Poly Haven textures are CC0 and are **not** MIT. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Disclaimer

THE LAST BEACON is an independent game in development. Names of other games describe a genre. They do not mean affiliation, endorsement, or a shared asset.
