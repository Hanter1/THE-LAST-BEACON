# Development

## Editor

Open this folder in Unity `6000.3.30f1` (changeset `2fdaaa454674`). `ProjectSettings/ProjectVersion.txt` records that version. The Editor was not installed in the environment that created the project, so the first open on a machine is also the first package resolve.

Text serialization and visible meta files are on. Enter Play Mode does not disable domain reload or scene reload. The root namespace for generated projects is `TheLastBeacon`. Color space is Linear. The standalone player runs in the background. Resolution defaults to 1920x1080. Bundle version is `0.1.0`. The application id is `com.Hanter1.TheLastBeacon`.

## Packages

`Packages/manifest.json` requests these official packages:

| Package | Version | Role |
| --- | --- | --- |
| `com.unity.render-pipelines.universal` | 17.3.0 | URP for the 6000.3 line |
| `com.unity.inputsystem` | 1.20.2 | Released for 6000.3. Active input handler |
| `com.unity.cinemachine` | 3.1.8 | Released for 6000.3. Third-person camera |
| `com.unity.ai.navigation` | 2.0.17 | Released for 6000.3. Runtime NavMesh for the test enemy |
| `com.unity.modules.ai` | 1.0.0 | Built-in AI module. `NavMeshAgent` |
| `com.unity.ugui` | 2.0.0 | Health and stamina readout |
| `com.unity.test-framework` | 1.6.0 | Edit Mode and Play Mode tests, later |
| `com.unity.ide.rider` | 3.1.0 | IDE support, from a project opened on 6000.3.28 |
| `com.unity.ide.visualstudio` | 2.0.29 | IDE support, from a project opened on 6000.3.28 |

Built-in `com.unity.modules.*` entries match a project opened on 6000.3.28. There is no `packages-lock.json` yet. The Editor writes it on the first resolve. Do not hand-edit that file.

`ProjectSettings/ProjectSettings.asset` sets `activeInputHandler` to `1` (Input System Package only). `UnityEngine.Input` will throw. Gameplay input goes through the Input System package.

## Rendering

The pipeline asset is `Assets/Settings/URP/UniversalRenderPipelineAsset.asset`. Graphics and the single `PC` quality level both point at it. Global settings are `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`.

The desktop defaults set on the pipeline asset are HDR on, 4x MSAA, main light shadows at 2048, two cascades, 40 m shadow distance, soft shadows, and per-pixel additional lights. The YAML was seeded from a project saved by 6000.3.28 and then edited, because this environment has no Editor to create the assets. The first open on 6000.3.30f1 may migrate those assets. Confirm the Game view is not pink and that the pipeline inspector still shows the values above.

`EditorBuildSettings` enables only `Assets/Scenes/Prototype_Arena.unity`. Pressing Play from the build list still builds the flat arena. The shore blockout is `Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity`. Open that scene directly. It is not in the build list.

## Where code goes

| You are adding | Put it in |
| --- | --- |
| A rule with no engine types | `Domain` |
| A use case or a port (interface) | `Application` |
| A Unity, Input System, or navigation implementation of a port | `Infrastructure` |
| A `MonoBehaviour`, camera, or UI view | `Presentation` |
| Wiring of a concrete type | `GameComposer` only |

`TheLastBeacon.Presentation` references `TheLastBeacon.Infrastructure`, `Unity.Cinemachine`, `Unity.AI.Navigation`, and `UnityEngine.UI`. `TheLastBeacon.Infrastructure` references `Unity.InputSystem` and does not reference Cinemachine, navigation, or uGUI.

Player bindings are `Assets/TheLastBeacon/Infrastructure/Input/Resources/PlayerInputActions.inputactions`. The file has to stay in a folder named `Resources` and keep the name `PlayerInputActions`, because the adapter loads it with `Resources.Load`. Do not generate a C# wrapper for the asset. Gameplay reads `GameSession.PlayerInput`.

Do not add a service locator, a static mutable game instance, or a `DontDestroyOnLoad` singleton. Do not reference `UnityEngine` from Domain or Application.

## Playing

Press Play in any open scene. If that scene has no `GameBootstrap`, one is created and it builds the arena: a 30 m floor, four Not Walkable blocks (`CameraObstacle`, `ArenaPillar`, `ArenaCrate`, `ArenaBarrier`), a runtime NavMesh, the player, the enemy, the camera, a directional light, and a top-left health and stamina readout. The cursor locks. WASD moves relative to the camera, Shift sprints, Space jumps, and the mouse orbits. The middle mouse button locks the nearest visible enemy inside the lock cone, and pressing it again clears the lock. While locked, the camera turns toward that enemy no faster than the rig's lock rates, WASD is relative to the enemy, and a large horizontal mouse move switches to the next enemy on that side. Left mouse is a light attack, right mouse is a heavy attack, Alt dodges in the stick direction (forward when the stick is idle), and Q blocks while it is held. A hit that is not blocked stuns the player for 0.35 s. The enemy starts 4.5 m ahead, chases, holds a telegraph, then uses a light swing up close or a heavy swing farther out. It does not swing again until recovery and the attack cooldown finish. Hitting it turns it yellow while it is stunned, and grey when it dies. Losing the player sends it back to its spawn. The readout follows the player `CombatActor`. Running past 10 m drops the chase. `CameraObstacle` sits behind the spawn point so the camera starts pulled in by collision.

There is nothing to assign in the Inspector. The runtime builder sets the CharacterController, the follow target, the obstacle filter, the sensitivities, both combat actors, the enemy brain, the agent, the hurtboxes, the lock-on controller, and the vitals images and labels.

## Animation clips

The CC0 Quaternius mannequins and the non-root-motion libraries are in `Assets/TheLastBeacon/Art/Quaternius`. `API.md` lists which takes are connected. Block start, block end, the three non-forward dodges, and stunned have no clip. The sword is a placeholder cube.

Open the project in Unity `6000.3.30f1` and let the FBX files import. `CharacterAnimationBuilder` imports the rig as Generic and writes `BeaconPlayerAnimator.controller` and `BeaconEnemyAnimator.controller` into the same Resources folder. If those assets are missing after import, use **The Last Beacon > Build Character Animators**. On each FBX, the Rig tab should say Generic. Press Play after the import finishes. Until the controllers exist, the mannequin is shown in its bind pose and hits still use the combat phase, because `UseAnimatorEvents` runs only when a controller is assigned.

To replace the model, put another Generic FBX with the same bone names in a `Resources` folder and change `ModelResource` on `AnimationConfiguration`. The player and enemy scripts do not name a mesh. A new clip fills an empty slot by setting the clip name and length on that configuration and rebuilding the controllers. Clip events, if you add them by hand, call `OnAttackWindowOpened` and `OnAttackWindowClosed` on `AnimationEventReceiver`. The attack state already calls those methods, and a second open for the same swing is ignored.

## Saving Prototype_Arena

`Assets/Scenes/Prototype_Arena.unity` is that scene, and `ProjectSettings/EditorBuildSettings.asset` lists it enabled. It holds one object, `GameBootstrap`, with the `GameBootstrap` component and no fields. This environment has no Editor, so the YAML was written to match the steps below and has not been opened here. The first open on 6000.3.30f1 should show that one object. If the inspector does not, re-save from these steps. Unity may reserialize the file on that open. Do not paste the Play Mode hierarchy into the scene. The NavMesh built by `BuildNavMesh`, and the materials and the font sprite created in code, are gone when you leave Play Mode. The scene file stores the bootstrap. Pressing Play builds the rest and assigns every reference.

1. In the Project window, create `Assets/Scenes` if that folder is missing.
2. File > New Scene, and choose Empty. If the only choice is Basic (or the new scene already contains Main Camera and Directional Light), delete those two objects. The builder creates a camera and a light when the scene has none, and it reuses one if you leave it. Do not leave two cameras.
3. GameObject > Create Empty. Name it `GameBootstrap`.
4. With that object selected, Add Component, search `GameBootstrap`, and choose `GameBootstrap` (`TheLastBeacon.Presentation.Composition`).
5. The Inspector for `GameBootstrap` has no fields. Leave it empty. Do not add a second `GameBootstrap`. `PlayableWorldStartup` does nothing when one is already in the scene, and creates one when the scene has none.
6. File > Save As. Save the scene as `Assets/Scenes/Prototype_Arena.unity`.
7. File > Build Settings. Click Add Open Scenes. `Assets/Scenes/Prototype_Arena.unity` should be listed under Scenes In Build and its checkbox should be on. Close Build Settings. Unity writes that list to `ProjectSettings/EditorBuildSettings.asset`.
8. Press Play. The hierarchy gains `PlayableWorld` (floor, `RuntimeNavMesh`, the four blocks, Player, TestEnemy, ThirdPersonCamera) and `VitalsCanvas`. The top-left labels read Health and Stamina from the player.

Nothing created by this builder is a serialized reference you must drag. `ThirdPersonPlayer`, `TestEnemy`, `Hurtbox`, `MeleeHitQuery`, and `PlayerVitalsView` have no serialized fields. `Initialize` assigns them during the build. Adding one of those components by hand, without pressing Play, leaves it uninitialized and its `Update` throws. The scene that matches this project is the empty object from step 3.

Camera feel is `ThirdPersonCameraSettings` (0.12 yaw degrees per pixel, 0.10 pitch, pitch from -30 to 55, distance 4.2). Body speeds are `PlayerMotorTuning` (walk 4.5, sprint 7.5, jump 6.5, gravity -20). Combat numbers are `CombatTuning.CreateDefault`: light 0.12 / 0.18 / 0.28 s, 15 damage, 12 stamina; heavy 0.35 / 0.22 / 0.50 s, 35 damage, 28 stamina; dodge 0.06 / 0.25 / 0.20 s, 20 stamina, invulnerable during the 0.25 s active window, 3.2 m of travel; block 0.10 s startup then held, 0.22 s recovery, 3 chip damage, 8 stamina. Attack cooldown is 0.15 s after recovery. Hurt invulnerability is 0.40 s. Health and stamina are 100, and stamina returns at 25 per second after 0.70 s. The player melee sphere is radius 0.7, 1.15 in front of the body, at height 1.

The enemy is `CombatTuning.CreateEnemy` and `EnemyTuning.CreateDefault`: detect 8, lose 10, attack 1.25, stun 0.55, swing 0.40 / 0.22 / 0.48 s, 12 damage, 8 stamina, cooldown 0.35, hurt i-frames 0.35, health 50. Agent speed is 3.25 and stopping distance is 0.8. Its hit sphere is radius 0.65, 0.9 forward, at height 1.

## What was verified

Verified without the Unity Editor, which is still not installed. Packages are still not imported, and `packages-lock.json` does not exist.

- `Packages/manifest.json` and the six `.asmdef` files parse as JSON. Infrastructure references `Unity.InputSystem`. Presentation references Infrastructure. The Edit Mode assembly is Editor-only and references Domain. The Play Mode assembly references Domain, Presentation, and `Unity.InputSystem`. Both test assemblies set `overrideReferences` and `nunit.framework.dll`, with `defineConstraints` of `UNITY_INCLUDE_TESTS`, and `autoReferenced` false.
- Domain and Application set `noEngineReferences`, and their sources do not contain `UnityEngine`. `PlayerInputActions.inputactions` was checked as JSON: one `Player` map, the eight action names, the WASD composite on W A S D, mouse delta, Space, both Shift keys, left and right mouse, both Alt keys, and Q. Ids are unique.
- Domain and Application were compiled with the .NET SDK 8.0.428, C# 9, warnings as errors. Throwaway programs (not in this repo, not the Unity Test Framework) checked the combat rules from the previous phase and the enemy brain: detect, chase, attack, one mark per swing, a later swing hitting again, stun, death, lose range, recovery, and `Interrupt`. Both printed `domain and application checks passed`.
- Domain and Application sources do not contain `UnityEngine`. `GameComposer` is the only `new CombatActor` and the only `new EnemyBrain`. Presentation's assembly definition references `Unity.AI.Navigation`. `Packages/manifest.json` parses and lists `com.unity.ai.navigation` 2.0.17 and `com.unity.modules.ai`.
- `Packages/manifest.json` still lists `com.unity.ugui` 2.0.0. Presentation's assembly definition references `UnityEngine.UI`. `ArenaVitals` and `PlayerVitalsView` were not compiled. uGUI is not on this machine. The bars were not seen on a screen.
- `NavMeshSurface.BuildNavMesh`, `NavMeshAgent`, `PlayerInputAdapter`, `GameComposer`, `GameBootstrap`, `ThirdPersonPlayer`, `PlayableWorldBuilder`, `MeleeHitQuery`, and `TestEnemy` were not compiled. They reference `UnityEngine`, the Input System, Cinemachine, or AI Navigation, which are not on this machine. Nothing was played. The runtime bake was not executed, and no agent was seen chasing. The four blocks were not seen in a Game view.
- `Assets/Scenes/Prototype_Arena.unity` is one `GameBootstrap` and no camera, light, floor, player, or enemy. `ProjectSettings/EditorBuildSettings.asset` lists that scene enabled. The file has not been opened in the Editor on this machine.
- Edit Mode tests are in `Assets/TheLastBeacon/Tests/EditMode` (`TheLastBeacon.EditModeTests`, Editor platform only). They call `Health`, `Stamina`, `DamageCalculator`, and `CombatActor` from Domain. The sources do not mention `UnityEngine`. Play Mode tests are in `Assets/TheLastBeacon/Tests/PlayMode` (`TheLastBeacon.PlayModeTests`): holding W, a 12-damage hit that expects `EnemyMode.Stunned`, and a lethal hit that expects `EnemyMode.Dead`.
- The same Edit Mode methods were executed outside Unity. Domain was compiled to `TheLastBeacon.Domain.dll`. The test project `TheLastBeacon.EditModeTests` referenced that assembly and compiled `Assets/TheLastBeacon/Tests/EditMode/**/*.cs` (NUnit 3.14.0). Command:

```
/tmp/dotnet/dotnet test /tmp/phase8-editmode-run/TheLastBeacon.EditModeTests.csproj --nologo --verbosity minimal
```

Output:

```
TheLastBeacon.Domain -> /tmp/phase8-editmode-run/bin/Debug/net8.0/TheLastBeacon.Domain.dll
TheLastBeacon.EditModeTests -> /tmp/phase8-editmode-run/bin/Debug/net8.0/TheLastBeacon.EditModeTests.dll
Test run for /tmp/phase8-editmode-run/bin/Debug/net8.0/TheLastBeacon.EditModeTests.dll (.NETCoreApp,Version=v8.0)
A total of 1 test files matched the specified pattern.

Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27, Duration: 25 ms - TheLastBeacon.EditModeTests.dll (net8.0)
```

The SDK also printed that `VSTEST_ARTIFACTS_DIRECTORY` was unset and it used a private temporary directory. That line is from the test host. It is not a failed test. This run is the .NET execution of the Edit Mode methods. It is not the Unity Test Runner.
- Unity Edit Mode was not run. `unity -batchmode -runTests -testPlatform editmode -projectPath /agent/repos/THE-LAST-BEACON` printed `unity: command not found` and exited 127. `command -v Unity`, `command -v unity-editor`, and `command -v UnityHub` each exited 1. Play Mode tests were not executed. Nothing in this phase claims they passed.
- Static check of the source, with no Editor and no Play Mode. The six assembly definitions form a one-way graph: Domain has no references; Application references Domain; Infrastructure references Domain and Application; Presentation references Domain, Application, and Infrastructure; Edit Mode references Domain; Play Mode references Domain and Presentation. Gameplay assemblies do not reference the test assemblies. Domain and Application sources contain no `UnityEngine`. `ThirdPersonPlayer.Update` passes `CombatIntentReader.Read` into `CombatActor.Tick`, so LightAttack, HeavyAttack, Dodge, and Block are read. `MeleeHitQuery.Resolve` calls `TryMarkTarget` before `ReceiveHit`. That method rejects the attacker's id and a duplicate id; `EnterActive` is the only place that clears the set, and it runs when a new damaging window opens. The check did not find a cycle, an unread combat action, a second mark of the same target in one swing, or a Domain reference to `UnityEngine`, so no gameplay code changed.
- What that static check could not do, and what a later Play session on Unity 6.3 did: the Editor compiled the game assemblies, imported the packages, built the NavMesh, and showed input, the camera, a physics swing, and the enemy chase. The .NET run of the Edit Mode methods is still not the Unity Test Runner. The Play Mode test assembly has not been executed. `Assets/Scenes/Prototype_Arena.unity` is the empty bootstrap scene; this environment has not opened it.

## Still needs Unity 6000.3.30f1

Open `Assets/Scenes/Prototype_Arena.unity` once and press Play, so the Editor confirms the bootstrap and reserializes the scene if the stamp differs. Run the Unity Test Runner for Edit Mode and Play Mode. Play Mode itself has been watched: both mannequins stand, the practice blade is in the right hand, and the swing, block, roll, jump, lock-on, and fatal hit were exercised. The clips stay Generic.
