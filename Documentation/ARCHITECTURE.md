# Architecture

THE LAST BEACON is a third-person 3D Souls-like. This document describes the layering, the player, combat, one test enemy, the arena built at play, and the test assemblies. The saved scene is `Assets/Scenes/Prototype_Arena.unity`: one `GameBootstrap` and no other objects.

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

`GameComposer.Compose` builds one `DomainEventBus`, one `StateMachine`, and one `PlayerInputAdapter`, then returns a `GameSession`. The session exposes the bus as `IDomainEventBus` and the device as `IPlayerInput`. `GameComposer.BuildPlayable` creates the player `CombatActor` (id 1), the enemy `CombatActor` (id 2), the `EnemyBrain`, one `RespawnSite`, one `EncounterRoster`, and the motion settings. It is the only caller of `PlayableWorldBuilder`, which attaches those objects and creates the body, the orbit pivot, the Cinemachine camera, the floor, the wall, the runtime NavMesh, and the enemy. Nothing else constructs `PlayerInputAdapter`, a `CombatActor`, an `EnemyBrain`, or an `EncounterRoster`.

`GameBootstrap` is a scene `MonoBehaviour` with execution order `-1000`. `Awake` calls `Compose`, then `BuildPlayable`. `Update` passes `Time.deltaTime` into `GameSession.Tick`. The body moves in its own `Update`. `OnDestroy` destroys the created objects and disposes the session. The session is not a singleton and is not registered in a service locator. Later behaviours get it from a serialized reference to this component. Do not look it up globally.

`PlayableWorldStartup` runs after the scene loads. If a `GameBootstrap` is already there, it does nothing. If it is not, it creates one. `Prototype_Arena` already has one, so opening that scene does not add a second.

## State machine

`StateMachine` holds one `IState`. It starts empty. `ChangeState` exits the current state, swaps, then enters the next. Passing null clears the current state. The same instance is not re-entered. `Enter`, `Exit`, and `Tick` must not call `ChangeState` on that machine; doing so throws. `Tick` rejects a negative delta and does nothing when there is no state.

`EnemyBrain` owns a `StateMachine` whose states are Idle, Chase, Attack, Recovery, Stunned, and Dead. A state records the mode it wants. The brain calls `ChangeState` after `Tick`, because the machine rejects a change during `Tick`. The session machine is still empty: it has no perception to tick. Combat timing stays on `CombatActor` for the same reason. Animation and other Unity reactions stay in Presentation.

## Events

`IDomainEvent` is a marker in Domain. `DomainEventBus` is a synchronous, single-threaded bus in Application. `Publish<TEvent>` invokes handlers subscribed to that exact `TEvent`, snapshotted at the start of the call. It does not walk base types. A handler that throws stops the remaining handlers. Subscribe and unsubscribe during publish do not change the current invocation list.

Gameplay code publishes and subscribes through `GameSession.Events`. It does not construct a bus of its own.

## Player input

`IPlayerInput` is the port. `InputVector2` carries Move and Look so Application does not mention `UnityEngine.Vector2`.

`PlayerInputActions.inputactions` is the only binding list. It sits in a `Resources` folder so `GameComposer` can construct the adapter before a scene exists to assign the asset. The adapter instantiates a private copy, enables the `Player` map, and polls it. Jump, LightAttack, HeavyAttack, Dodge, LockOn, and Interact are the frame the button goes down. LockOn is the middle mouse button. Interact is E. Sprint and Block stay true while the key is held. Move is the raw WASD composite. Look is the mouse delta in pixels for this frame.

## Lock-on

`ILockableTarget` exposes an id, alive, and a `WorldPoint`. `LockableCombatant` implements it for the test enemy. `TargetLockOnController` turns those into `LockOnCandidate` values (distance, signed angle, visibility) and calls `LockOnSelector`. Default tuning is maximum 12 m, minimum 0.75 m, field of view 70 degrees, switch sensitivity 6 pixels. The selector returns an id or zero. The camera and the dodge planner read that result. They are not inside the selector.

## Third-person body

`PlayerMotor` in Application turns Move into a camera-relative velocity. It normalizes diagonals, sprints, jumps, applies gravity, and steps the body yaw toward the move direction. It still does not read combat buttons. `ThirdPersonPlayer` reads Move, Look, Jump, Sprint, and, through `CombatIntentReader`, LightAttack, HeavyAttack, Dodge, and Block. While a combat action is running, Move, Jump, and Sprint are passed in as idle. A dodge active window replaces the horizontal velocity.

`ThirdPersonCameraRig` turns Look into yaw and pitch on a pivot at the player's head. The pivot's yaw is the movement reference when nothing is locked. `CinemachineThirdPersonFollow` sits behind that pivot. Obstacle avoidance is on, filtered to the Default layer, and the Player tag is ignored so the body does not shove the camera. Sensitivities and distances live on `ThirdPersonCameraSettings`, created in `PlayableWorldBuilder`.

While `TargetLockOnController` holds a target, the same rig calls `BlendToward` instead of `ApplyLook`. Yaw and pitch move toward the target at `LockMaxYawDegreesPerSecond` and `LockMaxPitchDegreesPerSecond`. Clearing the lock returns to mouse orbit from those angles.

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

The same frame tries dodge, then light, then heavy, then block. A short stamina pool skips that action and tries the next. The cost is spent in full when the action starts, or not at all. Movement stays locked until the action is idle again, and also while `IsStunned`. A damaging hit that is not blocked interrupts the player and stuns for `StunDuration` (0.35 s on the default tuning). Block chip does not.

Dodge travel is 3.2 m over the active duration. The direction comes from the stick: forward, back, left, or right, and forward when the stick is inside the dead zone. The reference yaw is the camera, or the yaw toward the locked target. That yaw is latched when the dodge starts.

`CombatStanceView` reads Idle, LightAttack, HeavyAttack, Blocking, Dodging, Stunned, or Dead from the actor. It does not advance time.

`AttackWindow` is the optional animator gate. One swing id opens once. `MeleeHitQuery` waits for that open only after `UseAnimatorEvents()`. With no animator, the active phase is still the hit window, and `TryMarkTarget` still rejects a second id. `CloseWhenSwingCannotConnect` closes a window whose swing id did not change, which is what an interrupt does. `CombatFeedback` plays a short generated tone, a small flash, and a floating number. A block uses a higher tone. A dodge leaves a brief ghost.

## Animation

`AnimationStateBridge` in Domain reads the actor and a speed sample and returns an `AnimationPose`. `CombatAnimationDriver` owns that bridge. `PlayerAnimatorController` writes the pose into the animator and skips parameters the controller does not have. The animator does not choose a phase and does not call `ReceiveHit`.

`CharacterVisualMount` instantiates a model from `Resources` as a child named `Visual`. The clips play on the original Generic skeleton. A Humanoid retarget tore the mesh apart. `RigUpright` turns that parent once only when the rig is lying down, then it disables itself. A standing import is left as it is. The editor reimports the FBX files as Generic with baked axis conversion. The `CharacterController` and the `NavMeshAgent` stay on the root. Colliders on the imported model are removed so the camera obstacle filter does not hit the mesh. The player visual is on the Player layer, which the camera already ignores. `applyRootMotion` is forced off. If the resource is missing, the capsule renderer stays. The existing body tint is applied to every renderer under the root, including the mannequin.

`AnimationConfiguration` names the clip for each slot. Empty slots are Block Start, Block End, Dodge Backward, Dodge Left, Dodge Right, and Stunned. `CharacterAnimationBuilder` imports the Quaternius files as Generic and builds `BeaconPlayerAnimator` and `BeaconEnemyAnimator` after the FBX files import. Attack states carry `AttackWindowStateBehaviour`, which calls `AnimationEventReceiver` at the normalized times from `AttackTimingCheck` and calls `OnAttackInterrupted` when the state exits. The same receiver methods are the animation-event names. A second open for one swing id does nothing.

`WeaponSocket` is its own object, parented to the skinned `hand_r` bone. It is not the animator. Parenting the model to the hand folded the skeleton. The blade is aimed along the body, slightly upward, so an idle hand does not lay it on the floor. Body tint skips that cube. `Equip` swaps `practice` and `practice-long`. There is no authored sword mesh. Attack states play the clip across the whole action, and the hit window is the active slice of that playback, so damage lands during the visible swing.

The player body has a `Hurtbox`. The test enemy is the body the player strikes. Its own `MeleeHitQuery` uses the same mark-once rule against the player.

## Test enemy

`EnemyBrain` reads a horizontal distance. Detect range is 8 m and lose range is 10 m, so a target inside 8 m is acquired and is dropped only after 10 m. Attack range is 1.25 m, inside the reach of the arm and the practice blade. Inside that range the brain enters Telegraph for 0.30 s and does not open a hit window. It then starts a light swing when the distance is under 1.05 m (startup 0.40 s, active 0.22 s, recovery 0.48 s, 12 damage, 8 stamina) or a heavy swing from 1.05 m to 1.25 m (startup 0.55 s, active 0.28 s, recovery 0.62 s, 18 damage, 14 stamina). Attack cooldown is 0.45 s. Hurt invulnerability is 0.35 s. Health is 50. After the swing, Recovery holds until the actor is idle and another swing is affordable. Losing the target enters Patrol, which walks back to the spawn and returns to Idle at the anchor.

A lost health point that is not fatal interrupts the swing and enters Stunned for 0.55 s. A fatal hit enters Dead. Recovery holds while the swing or the cooldown is still running, then returns to Chase, Attack, or Idle.

The enemy capsule starts 4.5 m in front of the player, which is inside the detect range and outside the attack range, so it chases on the first tick. `NavMeshAgent` speed is 3.25, stopping distance 0.8, so the chase walks inside the attack range instead of stopping short of the blade. The hit sphere is radius 0.65, 0.9 forward, at height 1. The collider is a trigger so the agent is the only thing that moves the body.

## Encounter roster

`EncounterRoster` is the list of enemies a bonfire rest puts back. `IEncounterMember` is the domain port: a positive id, whether the body is still there, and `RestoreAfterRest`. `GameComposer` constructs one roster and `PlayableWorldBuilder` registers an `EnemyEncounterLink` around the test enemy, then `ThirdPersonPlayer.BindEncounter` keeps that same instance. `BonfireInteraction` never sees an enemy type. It calls `RestAtBonfire`, and `BonfireRest` activates the checkpoint, calls `CombatActor.RestoreVitals` on the player, then `EncounterRoster.RestoreAll`.

`RestoreAll` walks the list once. A member whose body is gone is skipped. A second `Register` of the same id is ignored, so one rest does not reset that enemy twice. A `RestoreAll` that starts while the list is already being walked returns at once. The next rest, after the first has finished, walks the list again.

`EnemyBrain.RestoreToStart` is what the link asks for. It uses the same `RestoreVitals` as a fall: the swing stops, stun and the attack cooldown clear, and health and stamina fill. The brain then returns to Idle with chase, return, and the telegraph cleared. The link warps the agent to the pose captured at spawn and plays an idle pose. A fall calls `RecoverFromFall` only. That refills the player and does not touch the roster, so enemies stay where the fight left them.

Another enemy type implements `IEncounterMember` and is registered on the same roster. It does not need a change to the bonfire or a service lookup.

`PlayableWorldBuilder` adds a `NavMeshSurface` to the floor hierarchy and calls `BuildNavMesh` at play. The children of that object are the floor and the four Not Walkable blocks. No `NavMeshData` asset is saved. After the build, the player spawn and the enemy spawn must sample onto the mesh or play stops.

## Arena

Pressing Play in `Prototype_Arena` builds the arena from `PlayableWorldBuilder`. The scene file only stores `GameBootstrap`. That component has no Inspector fields.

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
Assets/TheLastBeacon/Presentation/Animation
Assets/TheLastBeacon/Presentation/Enemy
Assets/TheLastBeacon/Art/Quaternius
Assets/TheLastBeacon/Editor
Assets/TheLastBeacon/Presentation/UI
Assets/TheLastBeacon/Presentation/Composition
Assets/TheLastBeacon/Tests/EditMode
Assets/TheLastBeacon/Tests/PlayMode
Assets/Settings/URP
Assets/Settings/UniversalRenderPipelineGlobalSettings.asset
```

## Out of scope here

Edit Mode tests cover health, stamina, damage calculation, dodge state, attack state, lock-on selection, attack windows, dodge direction, combat stance, and the enemy telegraph, recovery, and patrol. A .NET run of those methods is recorded in `API.md`. Play Mode tests cover player movement, enemy damage, and enemy death. The Unity Test Runner has not run either assembly. A Play session in the Editor did watch the lock-on camera, the swings, the block, the roll, the jump, and a fatal hit. `Assets/Scenes/Prototype_Arena.unity` is in the tree as the empty bootstrap, and `EditorBuildSettings` lists it enabled. This environment has not opened that file.

A static read of the assemblies found no reference cycle. Domain references nothing. Application references Domain. Infrastructure references Domain and Application. Presentation references Domain, Application, and Infrastructure. The Editor assembly references Domain and Presentation and is Editor-only. Edit Mode references Domain. Play Mode references Domain and Presentation. Neither test assembly is referenced by gameplay code. The animator controllers are created by that Editor assembly on import. They are generated in the Editor and are not committed.

`ThirdPersonPlayer` reads LightAttack, HeavyAttack, Dodge, and Block through `CombatIntentReader`. `TryMarkTarget` records a target id once per damaging active window and rejects the attacker's own id. Domain and Application do not reference `UnityEngine`.

What still needs Unity `6000.3.30f1` from here: open `Prototype_Arena` once, then the Unity Test Runner for the Edit Mode and Play Mode assemblies. A Play session on that Editor already compiled the game assemblies, built the animator controllers, and watched input, the camera, the runtime NavMesh, swings, and the enemy chase.
