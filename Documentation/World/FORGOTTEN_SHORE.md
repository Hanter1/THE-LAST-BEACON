# Forgotten Shore blockout

Greybox of the first shore. It is not a final art scene. `Assets/Scenes/Prototype_Arena.unity` is unchanged and is still the only scene in Build Settings. Pressing Play there still builds the flat arena.

The blockout scene is `Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity`.

ProBuilder is not in this project. The landform, tower, rocks, ruins, and bonfire are procedural meshes saved under `Assets/_Project/Art/ForgottenShore`. They are not rebuilt at play.

## Layout

Metres, Y up. The walkable surface is one heightfield, `Environment/MainCliff/CliffSurface`, with a `MeshCollider`.

| Place | X, Z | Height |
| --- | --- | --- |
| Starting plateau | 0, -1 | 22 |
| Bonfire | 3.2, 4.2 | 22 |
| Path, upper bend | 7, 14 | 17.5 |
| Path, switchback | 3, 22 | 13 |
| Path, lower bend | 20, 34 | 5 |
| Combat floor | 30, 22 | 3.2 |
| Enemy spawn | 29, 26 | 3.2 |
| Lighthouse base | 3, 58 | terrain height there |

The plateau is flat for about 13 m east-west and 15 m north-south, so the third-person camera has ground behind the spawn. The path is a 5.6 m corridor (2.8 m either side of the centre line) that drops from 22 m to 3.2 m. Segment slopes stay under about 30 degrees, inside the CharacterController limit of 45. The combat floor is a flat disc about 16 m across with no rocks on it.

The outer rim is a lip, not a ramp that the controller can stand on. West of x = -16.75, east of x = 47, south of z = -16.5, and north of z = 68.5 the heightfield drops below the play space and those triangles are omitted, so the body walks off into open air. `Environment/Sea` is a visual plane at y = -1.4 with no collider. There is no invisible wall on the lip.

`CoastalPath/PathRibbon` is a darker strip 4 cm above the heightfield. It has no collider. The feet walk the cliff mesh.

## Hierarchy

```
ForgottenShore
  Environment
    MainCliff / CliffSurface
    SecondaryCliffs          spires and outcrops
    Lighthouse               shaft, gallery, windows, lantern
    LighthouseBase / Plinth
    CoastalPath / PathRibbon
    StonePlatforms           three slabs, 0.22 m tall
    Ruins                    three wall blocks
    Sea
  Gameplay
    PlayerSpawn
    EnemySpawn
    CombatArena / ArenaRing  visual only
    Bonfire
      StoneRing, Log_A, Log_B, Flame, Light, InteractionPoint
    FallZone                 trigger under the island, top at y = 1
  Lighting
    DirectionalLight
    EnvironmentLighting
    Fog
  Camera / Main Camera
  GameSystems
    GameBootstrap
    BlockoutPlaySpace
```

## How play starts

`GameBootstrap` is the same component as the arena. `PlayableWorldBuilder` looks for one `BlockoutPlaySpace`. When it finds one, it does not create the 30 m floor or the four arena blocks. It places the existing player and enemy on the spawns, aims the orbit camera at the lantern with a pitch of -8 degrees, and bakes a NavMesh on the children of `Environment`.

Objects with `ShoreObstacle` (lighthouse, spires, outcrops, ruins) are carved as Not Walkable. The bonfire sits under `Gameplay`, so its ring is a physics obstacle and is not carved into the NavMesh.

When the scene has no `BlockoutPlaySpace`, the builder is the arena path: floor at the origin, enemy 4.5 m forward, camera yaw 0. Play Mode tests construct a bare `GameBootstrap` and still take that path.

`PlayableWorld`, the player, the enemy, the Cinemachine camera, and `VitalsCanvas` are created at play and parented under `GameSystems`. They are not in the scene file. Leaving Play Mode does not write them back.

`InteractionPoint` stands 2.35 m south of the ring, facing the fire, so a respawn is not inside the stones. `BonfireMarker` only names that checkpoint. `BonfireInteraction`, added at play, reads distance and the E key. Within 2.6 m the separate prompt says `E  Rest`. E calls `BonfireRest`. The player stays at the fire: health and stamina fill, the swing and the lock clear, and this bonfire becomes the checkpoint. The flame light brightens for a moment and the prompt says `Rested`. Pressing E again does the same thing. Nothing is written to disk.

The same rest restores every enemy on the `EncounterRoster`. `GameComposer` creates that roster. `PlayableWorldBuilder` registers the shore enemy through `EnemyEncounterLink` and binds the roster on the player. The bonfire component does not reference `TestEnemy`. For each present member the brain returns to Idle, `RestoreVitals` fills health and stamina and clears the swing, stun, and attack cooldown, and the agent warps to `EnemySpawn` with the yaw it had at the start. A missing or destroyed enemy is skipped. One rest resets each id once. The next rest does it again. After that the enemy can detect and attack as it did on the first tick of the level.

## Fall

`FallZone` is a trigger box on layer Ignore Raycast, parented under `Gameplay`. Its top is y = 1, below the combat floor (3.2) and below the path, and its bottom is y = -200 so a fast fall cannot pass through a shallow slab. A `CharacterController` does not send trigger messages, so `FallZone` tests the feet in `LateUpdate`.

`RespawnSite` starts on the level entrance. `FallRecovery` reads that site. Before a rest, a fall returns to `PlayerSpawn`. After `BonfireRest`, the same latch returns to `InteractionPoint`. `TryBegin` still ignores a second request until `Finish`. `ThirdPersonPlayer.RecoverFromFall` refills health and stamina, clears hurt, stun, attack cooldown, and the lock, zeroes vertical speed, then disables the controller, moves the body onto the current point, and aims the orbit yaw with it. The pitch is left as it was. A fall does not restore enemies. They keep their health, their place, and their current mode until the next rest. The arena scene has no `FallZone` and no bonfire, so a rest there is never offered.

## Camera and light

The saved `Main Camera` sits 4.2 m behind the spawn and looks at the lantern. At play, `CinemachineThirdPersonFollow` takes over from the same pivot the arena uses. Mouse orbit and lock-on blending are unchanged. Obstacle avoidance still uses the Default layer.

`ShoreAtmosphere` on `Fog` sets exponential fog, density 0.0075, colour about (0.56, 0.61, 0.66), and a cool trilight ambient. That is stored in this scene's RenderSettings. Opening `Prototype_Arena` loads that scene's own settings.

`DirectionalLight` is cool, intensity 0.95, soft shadows, strength 0.62. `EnvironmentLighting` is a dim fill with no shadows. The lantern and the bonfire are point lights, ranges 16 m and 7 m, no shadows. URP stays on the existing renderer. No extra renderer features were added.

## Collisions

The heightfield is the floor. The lighthouse plinth, shaft, and gallery, the spires, the outcrops, the ruin walls, the bonfire ring, and the three slabs have mesh colliders. Slabs are 0.22 m, under the controller step offset of 0.3 m. The ribbon, the sea, the flame, the windows, and the arena ring do not collide.

## What was checked in the Editor

Unity `6000.3.30f1` compiled the scripts. After fixing `AmbientMode` (`UnityEngine.Rendering`), the Console had no compile errors.

Play Mode was entered on this scene, not from Play Mode into a save.

- The player appeared at y = 22.05 and `CharacterController.isGrounded` was true. A later check at frame 85, after the extra slabs were saved, was the same, and `NavMesh.CalculatePath` to the enemy was `PathComplete`. The enemy agent reported `isOnNavMesh`.
- A later play session drove the shore with injected keyboard and mouse state (not a person at the keys). Sprint along the path reached all six route points from the plateau to the combat-floor rim. A jump on the way back rose about 1.04 m. Injected mouse delta changed the orbit yaw by about 154 degrees. Walking west off the new lip dropped the body to the fall volume (feet sampled near y = 1). Recovery ran twice: once from that lip, once from an open-air drop at x = -32 after 40 damage. Both times health and stamina came back to 100, the combat phase was Idle, the body was grounded on the plateau, and holding forward moved it again. The vitals canvas and the main camera were still present. The return climb reached the switchback near (3, 22) and then made no progress for 2.5 s against a ridge at about (4.5, 22.3). That last stretch was not finished in the same run.
- Raycasts from y = 60 at the plateau, the path bends, and the combat centre hit `CliffSurface` at the heights in the table.
- 140 `CharacterController.Move` steps of about 0.45 m followed the path onto the combat floor (y = 3.28), 4.3 m from the enemy. No step failed to find a collider within 6 m. The largest gap between the feet and the ray hit during those steps was about 1.7 m, on the downhill, so the body was not glued to the slope the whole way.
- `TargetLockOnController.Tick(true, 0)` at that distance set `IsLocked` with combat id 2. That was a script call, not the middle mouse button.
- With play left running, the enemy closed and the vitals readout reached Health 0/100. The body tint went red. Attack, dodge, and block were not pressed on the keyboard. Device input was not tested.
- The play camera's forward against the lantern was 0.999 from the overlook. The bonfire sat below the view centre (`InverseTransformPoint` y about -2.4).
- No missing script references were found on the transforms in that play session.
- The scene file does not contain `PlayableWorld` or `TestEnemy`. It was not saved from Play Mode.

## Limits

- The land, tower, ruins, and path use CC0 stone materials. Dressing boulders and the sea sit beside `Environment` and have no colliders. The lighthouse shape is still the greybox. Fog, the cold sun, and one global grade volume (`Lighting/Grade`) come from the same visual menu. Re-run `The Last Beacon/Build Forgotten Shore Visuals` to restore that look. Do not run `Build Forgotten Shore Blockout` just to refresh materials.
- The bonfire does not write a save. The checkpoint lasts for this play session.
- A corner on the path, near (4.5, 22), was about 46 degrees and stopped the controller. The height there is now averaged with its neighbours. The same corner reads about 37 degrees, and a later climb left that spot and gained height along the path. Beside the corridor the raw land is still steeper than 45 degrees. The motor limit was not changed.
- The NavMesh is baked at play from physics colliders. It is not an asset. The bonfire ring is not carved out of it.
- The path ribbon can read as a dark patch. It is not a hole.
- `ForgottenShore_Blockout` is not in Build Settings.
- A person did not walk the shore. Attack, dodge, block, and the lock-on button were not pressed.

## Next

1. A person at the keyboard: walk the return from the combat floor, orbit, lock-on, light, heavy, dodge, block.
2. Art still open: a scanned boulder and any collider swap. The material, sky, sea, and grade pass is `ENVIRONMENT_ART_PLAN.md`.
3. Carve the bonfire out of the NavMesh if the enemy must walk the plateau.
