# Architecture

THE LAST BEACON is a third-person 3D Souls-like. This document describes the layering, the player, combat, one test enemy, the arena built at play, and the test assemblies. A saved scene file is not in the repository yet.

## Audit

The repository previously contained only `README.md`. There was no Unity project, no `Packages/manifest.json`, no URP settings, no scenes, and no scripts. Input System, Cinemachine, and AI Navigation were absent. This iteration adds the Unity 6.3 project shell, the URP configuration, and the code layers below. Nothing that already existed was deleted.

## Layers

```
Presentation  -->  Application  -->  Domain
     |
     +--------->  Infrastructure --> Application
                      |
                      +----------> Domain
```

| Assembly | References the engine | May reference | Responsibility |
| --- | --- | --- | --- |
| `TheLastBeacon.Domain` | No (`noEngineReferences`) | Nothing | Rules that do not depend on Unity: states, health, stamina, damage, combat timing, enemy modes |
| `TheLastBeacon.Application` | No (`noEngineReferences`) | Domain | Use cases and ports. The event bus, `PlayerMotor`, and `CombatIntentReader` live here |
| `TheLastBeacon.Infrastructure` | Yes | Domain, Application, `Unity.InputSystem` | Unity adapters. `PlayerInputAdapter` reads the input asset |
| `TheLastBeacon.Presentation` | Yes | Domain, Application, Infrastructure, `Unity.Cinemachine`, `Unity.AI.Navigation`, `UnityEngine.UI` | MonoBehaviours, the composition root, the third-person camera, the test enemy, and the vitals readout |
| `TheLastBeacon.EditModeTests` | Yes (test runner) | Domain, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` | Editor-only tests. Assertions call Domain and do not use `UnityEngine` |
| `TheLastBeacon.PlayModeTests` | Yes | Domain, Presentation, `Unity.InputSystem`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` | Play Mode tests for movement, enemy damage, and enemy death |

`autoReferenced` is false on every assembly. A script outside these folders cannot see them. A new assembly must name its references.

`Health.ApplyDamage`, `Stamina.TrySpend`, and `Stamina.Tick` stay internal. `InternalsVisibleTo` names `TheLastBeacon.EditModeTests` so those tests call the methods. Gameplay still removes health only through `DamageCalculator`.

Domain and Application must not mention `UnityEngine`, Unity mathematics, or package assemblies. Infrastructure and Presentation may.

## Composition root

`GameComposer.Compose` builds one `DomainEventBus`, one `StateMachine`, and one `PlayerInputAdapter`, then returns a `GameSession`. The session exposes the bus as `IDomainEventBus` and the device as `IPlayerInput`. `GameComposer.BuildPlayable` creates the player `CombatActor` (id 1), the enemy `CombatActor` (id 2), the `EnemyBrain`, and the motion settings. It is the only caller of `PlayableWorldBuilder`, which attaches those objects and creates the body, the orbit pivot, the Cinemachine camera, the floor, the wall, the runtime NavMesh, and the enemy. Nothing else constructs `PlayerInputAdapter`, a `CombatActor`, or an `EnemyBrain`.

`GameBootstrap` is a scene `MonoBehaviour` with execution order `-1000`. `Awake` calls `Compose`, then `BuildPlayable`. `Update` passes `Time.deltaTime` into `GameSession.Tick`. The body moves in its own `Update`. `OnDestroy` destroys the created objects and disposes the session. The session is not a singleton and is not registered in a service locator. Later behaviours get it from a serialized reference to this component. Do not look it up globally.

`PlayableWorldStartup` runs after the scene loads. If a `GameBootstrap` is already there, it does nothing. If it is not, it creates one. That is how play starts before an arena scene exists.

## State machine

`StateMachine` holds one `IState`. It starts empty. `ChangeState` exits the current state, swaps, then enters the next. Passing null clears the current state. The same instance is not re-entered. `Enter`, `Exit`, and `Tick` must not call `ChangeState` on that machine; doing so throws. `Tick` rejects a negative delta and does nothing when there is no state.

`EnemyBrain` owns a `StateMachine` whose states are Idle, Chase, Attack, Recovery, Stunned, and Dead. A state records the mode it wants. The brain calls `ChangeState` after `Tick`, because the machine rejects a change during `Tick`. The session machine is still empty: it has no perception to tick. Combat timing stays on `CombatActor` for the same reason. Animation and other Unity reactions stay in Presentation.

## Events

`IDomainEvent` is a marker in Domain. `DomainEventBus` is a synchronous, single-threaded bus in Application. `Publish<TEvent>` invokes handlers subscribed to that exact `TEvent`, snapshotted at the start of the call. It does not walk base types. A handler that throws stops the remaining handlers. Subscribe and unsubscribe during publish do not change the current invocation list.

Gameplay code publishes and subscribes through `GameSession.Events`. It does not construct a bus of its own.

## Player input

`IPlayerInput` is the port. `InputVector2` carries Move and Look so Application does not mention `UnityEngine.Vector2`.

`PlayerInputActions.inputactions` is the only binding list. It sits in a `Resources` folder so `GameComposer` can construct the adapter before a scene exists to assign the asset. The adapter instantiates a private copy, enables the `Player` map, and polls it. Jump, LightAttack, HeavyAttack, and Dodge are the frame the button goes down. Sprint and Block stay true while the key is held. Move is the raw WASD composite. Look is the mouse delta in pixels for this frame.

## Third-person body

`PlayerMotor` in Application turns Move into a camera-relative velocity. It normalizes diagonals, sprints, jumps, applies gravity, and steps the body yaw toward the move direction. It still does not read combat buttons. `ThirdPersonPlayer` reads Move, Look, Jump, Sprint, and, through `CombatIntentReader`, LightAttack, HeavyAttack, Dodge, and Block. While a combat action is running, Move, Jump, and Sprint are passed in as idle. A dodge active window replaces the horizontal velocity.

`ThirdPersonCameraRig` turns Look into yaw and pitch on a pivot at the player's head. The pivot's yaw is the movement reference. `CinemachineThirdPersonFollow` sits behind that pivot. Obstacle avoidance is on, filtered to the Default layer, and the Player tag is ignored so the body does not shove the camera. Sensitivities and distances live on `ThirdPersonCameraSettings`, created in `PlayableWorldBuilder`.

## Combat

`ActionProfile` stores startup, active duration, recovery, damage, and stamina cost for one action. `CombatTuning.CreateDefault` builds four of them:

| Action | Startup | Active | Recovery | Damage | Stamina |
| --- | --- | --- | --- | --- | --- |
| Light attack | 0.12 s | 0.18 s | 0.28 s | 15 | 12 |
| Heavy attack | 0.35 s | 0.22 s | 0.50 s | 35 | 28 |
| Dodge | 0.06 s | 0.25 s | 0.20 s | 0 | 20 |
| Block | 0.10 s | held | 0.22 s | 3 chip | 8 |

Attack cooldown is 0.15 s after an attack's recovery, and it blocks only light and heavy. Hurt invulnerability is 0.40 s after health is actually lost. Health and stamina both start at 100. Stamina regenerates at 25 per second after a 0.70 s delay. Dodge i-frames are the dodge active window. Block chip is the block profile's damage, and a block never deals more than the incoming hit.

`DamageCalculator.Resolve` is the only place a hit changes health. `CombatActor.ReceiveHit` is the gameplay entry. One damaging active window keeps a set of target ids. `TryMarkTarget` returns false for the attacker's own id and for an id already marked in that window. `MeleeHitQuery` overlaps a sphere (radius 0.7, 1.15 forward, height 1) and calls `ReceiveHit` only after a mark succeeds.

The same frame tries dodge, then light, then heavy, then block. A short stamina pool skips that action and tries the next. The cost is spent in full when the action starts, or not at all. Movement stays locked until the action is idle again. Dodge travel is 3.2 m over the active duration, along the facing yaw.

The player body has a `Hurtbox`. The test enemy is the body the player strikes. Its own `MeleeHitQuery` uses the same mark-once rule against the player.

## Test enemy

`EnemyBrain` reads a horizontal distance. Detect range is 8 m and lose range is 10 m, so a target inside 8 m is acquired and is dropped only after 10 m. Attack range is 1.65 m. Inside that range the brain starts the enemy's light swing: startup 0.40 s, active 0.22 s, recovery 0.48 s, 12 damage, 8 stamina. Attack cooldown is 0.35 s. Hurt invulnerability is 0.35 s. Health is 50.

A lost health point that is not fatal interrupts the swing and enters Stunned for 0.55 s. A fatal hit enters Dead. Recovery holds while the swing or the cooldown is still running, then returns to Chase, Attack, or Idle.

The enemy capsule starts 4.5 m in front of the player, which is inside the detect range and outside the attack range, so it chases on the first tick. `NavMeshAgent` speed is 3.25, stopping distance 1.25. The hit sphere is radius 0.65, 0.9 forward, at height 1. The collider is a trigger so the agent is the only thing that moves the body.

`PlayableWorldBuilder` adds a `NavMeshSurface` to the floor hierarchy and calls `BuildNavMesh` at play. The children of that object are the floor and the four Not Walkable blocks. No `NavMeshData` asset is saved. After the build, the player spawn and the enemy spawn must sample onto the mesh or play stops.

## Arena

Pressing Play builds the arena from `PlayableWorldBuilder`. The scene file is not required for that. `GameBootstrap` has no Inspector fields.

The walkable surface is the 30 m floor. `NavMeshSurface.BuildNavMesh` runs on that floor plus four Not Walkable blocks: `CameraObstacle` behind the spawn (also the camera collision wall), `ArenaPillar`, `ArenaCrate`, and `ArenaBarrier`. The player, the enemy, the orbit camera, and a directional light are created in the same build. If a Main Camera or a light is already in the scene, that one is reused and the missing one is created.

`VitalsCanvas` is a screen-space overlay parented to the playable root. `PlayerVitalsView` is initialized with the player `CombatActor` and the health and stamina images and labels. It reads `Health` and `Stamina` every frame. The bars are not buttons, so there is no `EventSystem`. A `StandaloneInputModule` would touch the old input manager, which this project has switched off.

## Layout

```
Assets/TheLastBeacon/Domain/Combat
Assets/TheLastBeacon/Domain/Enemy
Assets/TheLastBeacon/Application/Input
Assets/TheLastBeacon/Application/Movement
Assets/TheLastBeacon/Application/Combat
Assets/TheLastBeacon/Infrastructure/Input/Resources/PlayerInputActions.inputactions
Assets/TheLastBeacon/Presentation/Player
Assets/TheLastBeacon/Presentation/Combat
Assets/TheLastBeacon/Presentation/Enemy
Assets/TheLastBeacon/Presentation/UI
Assets/TheLastBeacon/Presentation/Composition
Assets/TheLastBeacon/Tests/EditMode
Assets/TheLastBeacon/Tests/PlayMode
Assets/Settings/URP
Assets/Settings/UniversalRenderPipelineGlobalSettings.asset
```

## Out of scope here

Edit Mode tests cover health, stamina, damage calculation, dodge state, and attack state. Play Mode tests cover player movement, enemy damage, and enemy death. The Unity Editor has not run either assembly. Saving `Assets/Scenes/Prototype_Arena.unity` is an Editor step in `DEVELOPMENT.md`. The repository does not contain that scene file.

A static read of the assemblies found no reference cycle. Domain references nothing. Application references Domain. Infrastructure references Domain and Application. Presentation references Domain, Application, and Infrastructure. Edit Mode references Domain. Play Mode references Domain and Presentation. Neither test assembly is referenced by gameplay code.

`ThirdPersonPlayer` reads LightAttack, HeavyAttack, Dodge, and Block through `CombatIntentReader`. `TryMarkTarget` records a target id once per damaging active window and rejects the attacker's own id. Domain and Application do not reference `UnityEngine`.

What still needs a machine with Unity `6000.3.30f1`: compiling Infrastructure, Presentation, and both test assemblies; Play Mode; device input; the camera; the runtime NavMesh; a physics swing; enemy detect, chase, and attack in play; and saving `Assets/Scenes/Prototype_Arena.unity`.
