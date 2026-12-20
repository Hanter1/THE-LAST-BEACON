# THE LAST BEACON

**One last light on a coast swallowed by storms.**

You are a lone scout on Forgotten Shore. Leave the firelight behind, follow the lanterns down the cliffs, and face the Fallen Guard with a sword and what little stamina you can spare. If you make it past him, climb to the old tower and rekindle the beacon.

[![The beacon sends its first beam through the storm over Forgotten Shore](Documentation/World/Shots/Showcase/beacon.jpg)](Documentation/World/Shots/Showcase/beacon.jpg)

**A playable dark fantasy action RPG slice · Unity 6.3 LTS · In development**

[Play in Unity](#play-in-unity) · [Screenshots](#screenshots) · [Русская версия](README_RU.md)

## The Forgotten Shore

- **Read the blade.** Watch the guard draw back, then choose a quick cut, a heavy strike, a block, or a shoulder roll. Warm impact sparks, a cold fan on a block, and a low wake on a close evade each have a distinct silhouette.
- **Follow the light through the storm.** Lanterns mark a winding trail down to the cliffs. Rain darkens the stone, gusts bend the grass, and incoming waves break into spray along the shore.
- **Rest, recover, and return.** Bonfires refill your reserves and set your checkpoint. Defeat the Fallen Guard to unlock the lighthouse. Inside, find the lantern oil and open the fuel valve to light the coast.

## Screenshots

Captured in Unity from the project. The arena image comes from a staged Play Mode check.

| The descent in a downpour | The Fallen Guard |
| --- | --- |
| ![The scout follows a lantern-marked trail in heavy rain](Documentation/World/Shots/Showcase/descent.jpg) | ![The Fallen Guard winds up a strike near the eastern cliffs](Documentation/World/Shots/Showcase/guard.jpg) |

| Spray along the cliff | The old lighthouse door |
| --- | --- |
| ![Waves and sea mist build up against the cliffs](Documentation/World/Shots/Showcase/surf.jpg) | ![Weathered boards and masonry at the lighthouse entrance](Documentation/World/Shots/Showcase/door.jpg) |

## Play in Unity

1. Clone the repository and open it with **Unity 6000.3.30f1** through Unity Hub.
2. Wait for assets and packages to import.
3. Open [ForgottenShore_Blockout.unity](Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity) and press **Play**.
4. Start a new game or continue from the title screen.

The coast is available through the editor. The build list currently targets `Prototype_Arena`, and this repository has no downloadable game build.

| Action | Keyboard and mouse |
| --- | --- |
| Move / look | WASD / Mouse |
| Sprint / jump | Shift / Space |
| Light / heavy attack | Left / right mouse button |
| Dodge / block | Alt / Q |
| Toggle lock-on | Middle mouse button |
| Interact / heal / pause | E / R / Esc |

## Behind the game

Built in C# with Unity 6.3 LTS, URP, the Input System, and AI Navigation. `Domain` and `Application` contain engine-free combat and gameplay rules. The Unity presentation handles characters, the camera, weather, audio, visuals, and UI. The project includes Edit Mode and Play Mode tests.

[Architecture](Documentation/ARCHITECTURE.md) · [Development notes](Documentation/DEVELOPMENT.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

Original code and documentation are [MIT licensed](LICENSE). Imported art and audio retain their [respective licenses](THIRD_PARTY_NOTICES.md). THE LAST BEACON is an independent game in development.
