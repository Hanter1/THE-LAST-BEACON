# Decisions

## D1. Manual composition, no container

The game is wired in `GameComposer`. Callers depend on `IDomainEventBus`, `IState`, and `IPlayerInput`. The concrete `DomainEventBus`, `StateMachine`, and `PlayerInputAdapter` are constructed in `Compose`. The two `CombatActor` instances, the `EnemyBrain`, and the motion settings are constructed in `BuildPlayable`.

A service locator or a DI package would add a second way to obtain dependencies. A static singleton would hide the same lookup. Both are rejected. `GameBootstrap` holds the session it created and does not register itself anywhere.

## D2. Domain and Application do not reference Unity

`TheLastBeacon.Domain` and `TheLastBeacon.Application` set `noEngineReferences`. Time crosses the boundary as a `float` from `GameBootstrap`. That keeps the rules compilable without the Editor, which is how they were checked in this iteration.

Infrastructure and Presentation are the only assemblies allowed to reference `UnityEngine` and Unity packages.

## D3. Assemblies are not auto-referenced

`autoReferenced` is false. Assembly-CSharp cannot see these types by accident. Tests and later assemblies must declare the reference they need. Presentation references Infrastructure so `GameComposer` can construct `PlayerInputAdapter`. It references `Unity.Cinemachine` for the third-person camera, `Unity.AI.Navigation` for the runtime NavMesh and the test enemy, and `UnityEngine.UI` for the health and stamina readout. Infrastructure references `Unity.InputSystem` for the adapter only and does not reference Cinemachine, navigation, or uGUI.

## D4. Event bus and state machine before gameplay

The composition root has to construct something real. The session still holds a state machine and a domain event bus. Enemy modes are `IState` objects on a second machine owned by `EnemyBrain`, because that machine has to tick with a distance and the session tick has none. States record the next mode. The brain calls `ChangeState` after `Tick`, since the machine rejects a change during `Tick`. `CombatActor` keeps its own phases for the same reason. The bus is synchronous and main-thread only. Subscriptions match the exact event type. Damage does not go through the bus yet.

## D5. Block namespaces

Types use block namespaces rather than file-scoped namespaces. Unity 6000.3.30f1 fixed a serialization bug with file-scoped namespaces (`UUM-142256`). Block namespaces stay readable and do not depend on that fix.

## D6. Unity 6.3 LTS and the package set

The Editor target is `6000.3.30f1`, the 6.3 LTS patch current as of 3 December 2026.

Versions marked released for Editor 6000.3 on Unity's package list: Input System 1.20.2, Cinemachine 3.1.8, AI Navigation 2.0.17. URP 17.3.0 is the core render-pipeline package for the 6000.3 line. uGUI 2.0.0, Test Framework 1.6.0, Rider 3.1.0, and Visual Studio Editor 2.0.29 are the versions a project opened on 6000.3.28 already resolved. No paid assets.

`activeInputHandler` is 1 so the old input manager is off before any gameplay code is written.

## D7. URP assets were seeded, then adjusted

The Editor is not available here, so it could not create the pipeline, renderer, or global-settings assets. Those YAML files were copied from a public project saved by Unity 6000.3.28 ([UnityWebGL-LoadingTest](https://github.com/JohannesDeml/UnityWebGL-LoadingTest), branch `6000.3-urp`) and then changed for this game: product identity, linear color space, splash screen left on, and a desktop pipeline (HDR, 4x MSAA, soft shadows, two cascades, 40 m, per-pixel additional lights). Script references keep that project's stable URP GUIDs, including `PostProcessData` guid `41439944d30ece34e96484bdb6645b55`, which still matches `PostProcessData.asset.meta` on Unity's Graphics repository.

The first open on 6000.3.30f1 should be treated as a migration. Re-save if the inspector does not match `DEVELOPMENT.md`.

## D8. The arena scene stores only the bootstrap; tests are written and the Editor has not run them

`Assets/Scenes/Prototype_Arena.unity` is one empty `GameBootstrap` with no assigned fields, and Build Settings lists it enabled. The third-person body and the test enemy are still created at play time. This environment has no Editor, so the file has not been opened here. The first open on 6000.3.30f1 may reserialize it.

Edit Mode and Play Mode tests live in `Assets/TheLastBeacon/Tests`. Edit Mode is an Editor-only assembly and calls the Domain types. Play Mode is a separate assembly and drives the composed arena. `InternalsVisibleTo("TheLastBeacon.EditModeTests")` is the only extra visibility, so the health and stamina tests can call the internal pool methods. A .NET SDK run executed those Edit Mode methods against a separate Domain assembly. The Unity Test Runner has not run them, and the Play Mode tests have not been executed. `DEVELOPMENT.md` records the command and the output.

## D9. Player input is a polled port over one action asset

The action asset is the binding list: WASD, mouse delta, Space, left and right Shift, left mouse, right mouse, left and right Alt, and Q. Shift and Alt have no single control in the Input System, so both physical keys are bound.

`IPlayerInput` does not use Unity types. One-shot actions (jump, attacks, dodge) expose the press frame. Sprint and block expose the held state, which is what a souls-like does with those controls. The adapter polls `ReadValue`, `WasPressedThisFrame`, and `IsPressed` instead of subscribing, so there are no callbacks to leak. It instantiates the Resources asset so enabling actions does not modify the project asset. `GameSession.Dispose` disposes the adapter. There is no generated C# wrapper, because the port is the API the game depends on.

## D10. Movement math stays out of Unity, the camera does not

`PlayerMotor` normalizes diagonal Move and resolves it against the camera yaw with plain trigonometry. Sprint, jump, gravity, ground stick, and yaw smoothing are the same function. Presentation only applies the result to a `CharacterController`.

The camera pivot is not the body. Mouse Look yaws and pitches the pivot. The body turns toward the move direction on its own. `CinemachineThirdPersonFollow` tracks the pivot, so Look drives the orbit without a second input reader. Collision is that component's obstacle avoidance: Default layer only, ignore tag `Player`. The player object is on layer `Player` (TagManager user layer 6) and tag `Player`.

`ThirdPersonCameraSettings` holds yaw and pitch degrees per pixel, pitch limits, distance, shoulder offset, and collision radii. The builder constructs it. There is no settings asset to assign.

The saved scene is `Assets/Scenes/Prototype_Arena.unity`: one `GameBootstrap` and nothing else. `PlayableWorldStartup` creates `GameBootstrap` when the open scene has none, and the bootstrap builds a floor, a wall inside the default camera distance, the body, the camera, a runtime NavMesh, and the test enemy. A scene that already contains `GameBootstrap` is not given a second one. The cursor is locked while that bootstrap is alive.

## D11. Combat rules stay in Domain, volumes stay in Presentation

Health, stamina, the four action profiles, and `DamageCalculator` do not reference Unity. Light attack, heavy attack, dodge, and block each have startup, active duration, recovery, damage, and stamina cost. Block damage is the chip taken while the guard is active. Block uses `SustainWhileHeld` because the input is `BlockHeld`. Dodge invulnerability is the dodge active window. Lost health starts `HurtInvulnerability` (0.40 s). `AttackCooldown` (0.15 s) starts when attack recovery ends and refuses light and heavy only.

`CombatActor.ReceiveHit` is the only gameplay caller of `DamageCalculator`. A damaging active window records target ids. `TryMarkTarget` accepts an id once and rejects the attacker's own id. `MeleeHitQuery` calls `ReceiveHit` only after that mark. The query is a sphere of radius 0.7, placed 1.15 forward and 1 up. The overlap buffer holds 32 colliders.

One frame tries dodge, then light, then heavy, then block. If stamina cannot pay the full cost, that action is skipped and the next one is tried. Regeneration waits 0.70 s after a spend, then restores 25 per second. Movement input is dropped until the action returns to idle. Dodge travel is 3.2 m along the facing yaw, spread across the active duration.

`GameComposer` constructs the actors. The player id is 1 and the enemy id is 2. The player body has a hurtbox, and the enemy is the body the player can hit. The body tint is a presentation cue for startup, active, recovery, dodge, block, and hurt invulnerability, not a UI.

## D12. The test enemy bakes a NavMesh at play

A saved `NavMeshData` asset needs the Editor's Bake action, and this environment has no Editor. `PlayableWorldBuilder` puts a `NavMeshSurface` on an object whose children are the floor and the Not Walkable blocks, and calls `BuildNavMesh` before the agent exists. The player spawn and the enemy spawn must sample onto that mesh. The agent is warped there. The enemy's trigger capsule is not part of the bake.

`EnemyBrain` decides Idle, Chase, Telegraph, Attack, Recovery, Stunned, Dead, and Patrol without Unity types. Chase sets a destination on the player. Patrol sets a destination on the spawn point. A target inside attack range enters Telegraph for `TelegraphDuration` before the swing, so the active window cannot open during the tell. Distance at or past `HeavyCommitRange` selects the heavy profile; closer than that selects the light profile. `TryMarkTarget` still rejects a second hit from the same swing. `Interrupt` drops that swing when a non-fatal hit arrives. A fatal hit goes to Dead and does not pass through Stunned. Losing the target enters Patrol until `EnemySense.AtAnchor`, then Idle.

The Editor is still required to import `com.unity.ai.navigation` and `com.unity.modules.ai`, to draw the NavMesh gizmo, and to save a baked asset if a future scene should not build at play.

## D13. The arena is built at play, and the vitals UI is not a scene reference

`Assets/Scenes/Prototype_Arena.unity` is in the repository. It is the empty bootstrap, not a copy of the Play Mode hierarchy: that copy would drop the runtime NavMesh and the generated materials when play stops. The YAML was written without an Editor, so the first open on 6000.3.30f1 still has to prove it loads. `DEVELOPMENT.md` has the Inspector steps if that open does not show one `GameBootstrap` with no fields. Build Settings already lists the scene enabled.

`ArenaVitals` creates `VitalsCanvas` and `PlayerVitalsView`, then passes the player `CombatActor` and the four widgets into `Initialize`. The bars use a 1×1 white sprite and `Image.Type.Filled`. The labels use the built-in `LegacyRuntime.ttf`. There is no `EventSystem`: the readout is not clicked, and `StandaloneInputModule` targets the old input manager, which is off. The canvas is a child of the playable root, so destroying that root removes it.

## D15. Lock-on is a selector, a measurer, and the existing camera

`LockOnSelector` chooses an id from candidates. It does not raycast, rotate a transform, or start an attack. `TargetLockOnController` measures distance, signed angle, and a ray, then calls the selector. `ThirdPersonCameraRig.BlendToward` turns the same pivot the free look already uses, limited by degrees per second, so leaving lock-on does not snap. A second virtual camera was rejected.

Middle mouse acquires the nearest living, visible target inside the distance band and the field of view, and the next press clears it. A look magnitude at or above `SwitchSensitivity` cycles to the neighbour on that side. A dead target, a blocked ray, or a distance outside the band clears the lock. `ILockableTarget` is the presentation port. The enemy root implements it. New enemies register on the controller. There is no scene-wide search.

## D16. Combat pose is derived, and animation events are optional

`CombatActor` still owns Startup, Active, and Recovery. `CombatStanceView` maps that, plus stun and death, onto Idle, LightAttack, HeavyAttack, Blocking, Dodging, Stunned, and Dead. A second player state machine would have to stay in step with the phase clock, so it was not added.

A real hit that is not blocked sets `StunDuration` (0.35 s on the player) and interrupts the current action. Block chip does not. Dodge i-frames still ignore the hit. The enemy's own stun remains the brain timer.

`AttackWindow` records one open per swing id. `MeleeHitQuery` keeps using `CanConnectHits` until `UseAnimatorEvents()` is called. That is how the prototype still lands hits with no clips. `API.md` lists the animator parameters and the event names.

## D17. Dodge direction is data, then a yaw

`DodgeDirectionReader` maps the stick to forward, back, left, or right. An idle stick dodges forward, which is the previous facing-yaw dodge. `DodgeTravel` adds that offset to a reference yaw. The reference is the camera yaw when free, and the flat yaw toward the locked target when locked. The yaw is latched for the whole dodge. Stamina cost, cooldown, i-frames, and recovery stay on the dodge `ActionProfile` and `CombatActor`.

## D19. The animator plays a pose, it does not own combat

`AnimationStateBridge` reads `CombatActor` and a locomotion sample and returns an `AnimationPose`. `PlayerAnimatorController` writes that pose. `AnimationEventReceiver` only opens or closes `AttackWindow`. Neither type calls `ReceiveHit`.

The Quaternius packs are CC0. The non-root-motion Unity FBX files are in `Assets/TheLastBeacon/Art/Quaternius/Resources`. Root motion stays off in the import and on the Animator, because `CharacterController` and `NavMeshAgent` already move the bodies. The visual is a child named `Visual`. The controller, the hurt volume, and the agent stay on the root, so another rig with the same bone names can replace the FBX without a change to `ThirdPersonPlayer`.

Clips whose length does not match an action are still connected when the active window fits inside the clip. `AttackTimingCheck` records the difference. Slots with no suitable clip stay empty: block start, block end, dodge back, dodge left, dodge right, and stunned. The forward dodge uses `Roll` for every direction. There is no second clip pretending to be a side dodge. The state plays `Roll` to the end before it returns to locomotion. Leaving as soon as the dodge action ended froze the body on the ground, because the get-up is in the last part of that clip. The sword in the hand is a scaled cube named `PracticeBlade`, parented to `hand_r`. `WeaponGrip` can swap that placeholder. No authored sword mesh is in the repository.

`CharacterAnimationBuilder` imports the FBX files as Generic and creates the animator controllers when the Editor loads. A Humanoid muscle retarget on this skeleton tore the mesh apart, so the clips stay on the authored bones. The generated controllers are not committed. A Play session on Unity 6.3 watched both mannequins standing, with the practice blade in the right hand.

## D18. Stamina has one implementation

`Stamina.TrySpend` either takes the full cost or leaves the pool unchanged, so it cannot go negative. `Stamina.Tick` waits `StaminaRegenDelay` after a spend, then adds `StaminaRegenPerSecond` up to the maximum. Light, heavy, dodge, and block costs live only on their `ActionProfile`. The enemy brain reads those same costs before it requests a swing. No presenter keeps a second pool.

## D14. The static check did not change gameplay

A read of the assemblies and the combat path found no cycle, no unread LightAttack, HeavyAttack, Dodge, or Block on the player, no second `TryMarkTarget` success for the same id in one swing, and no `UnityEngine` reference in Domain or Application. Those paths stayed as they were. That read did not itself run the camera, device input, the NavMesh, or Play Mode. A later Play session on Unity 6.3 watched them. The Unity Test Runner is still open. `Prototype_Arena.unity` is in the tree as the empty bootstrap; this environment has not opened it.
