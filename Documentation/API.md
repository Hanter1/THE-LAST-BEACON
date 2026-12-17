# API

Rules that do not need Unity live in `TheLastBeacon.Domain`. Presentation measures the scene and plays audio. Stamina is only `Stamina`.

## Lock-on

`ILockableTarget` is the port a body implements.

| Member | Meaning |
| --- | --- |
| `TargetId` | Combat id. The player is 1 and the test enemy is 2 |
| `IsAlive` | False after that actor's health reaches zero |
| `Position` | `WorldPoint` used for distance and the camera aim |

`LockableCombatant` is the enemy implementation. `TargetLockOnController.Register` keeps the list. It does not search the scene.

`LockOnTuning.CreateDefault` is 12 m maximum, 0.75 m minimum, 70 degree field of view, and switch sensitivity 6.

`LockOnCandidate` is one measured target: id, alive, visible, distance, signed angle in degrees. Negative is left of the view forward.

`LockOnSelector.Evaluate` returns the id to keep, or 0 when the lock is clear.

| Argument | Effect |
| --- | --- |
| `currentId` | The id from the previous frame. 0 means none |
| `acquire` | Pick the nearest living, visible candidate inside the distance band and half the field of view |
| `manualRelease` | Clear even when the current target is still valid |
| `switchDirection` | -1 left, 1 right, 0 stay. The neighbour is the smallest angle step on that side among targets that can be held |

A current target is dropped when it is missing, dead, not visible, or outside the distance band. Holding a target does not require it to stay inside the acquire cone.

`TargetLockOnController.Tick(bool togglePressed, float lookX)` builds the candidates with a ray that ignores the player layer and trigger colliders, then calls the selector. Middle mouse toggles. A look magnitude at or above the sensitivity cycles, with 0.28 s between cycles. `Focus` is the current target's `WorldPoint`.

`ThirdPersonCameraRig.BlendToward` moves the existing pivot. Free look remains `ApplyLook`. Rates are `LockMaxYawDegreesPerSecond` (140) and `LockMaxPitchDegreesPerSecond` (70).

## Combat state

`CombatActor` still advances Startup, Active, and Recovery inside `Tick`. `CombatStanceView.Read` maps that clock:

| Stance | When |
| --- | --- |
| Dead | Health is empty |
| Stunned | `IsStunned` |
| Dodging | Kind is dodge and the phase is not idle |
| Blocking | Kind is block and the phase is not idle |
| LightAttack | Kind is light and the phase is not idle |
| HeavyAttack | Kind is heavy and the phase is not idle |
| Idle | Otherwise |

A lost health point that is not blocked and not fatal calls `Interrupt` and sets `StunRemaining` from `CombatTuning.StunDuration`. The default player value is 0.35 s. Enemy combat tuning leaves it at 0 and uses `EnemyBrain` stun instead. While stunned, `Tick` does not start another action. Block chip does not stun. Dodge invulnerability ignores the hit, so it does not stun.

`ReceivedHitCount` and `LastDamage` change on every `ReceiveHit`, including ignored hits. Feedback uses them.

## Attack window

`CanConnectHits` is true only on a tick that includes a light or heavy active phase. `TryMarkTarget` records one target id per such window and rejects the attacker's own id.

`AttackWindow` is the clip gate:

| Call | Result |
| --- | --- |
| `TryOpen(swingId)` | Opens that id once. A second call, including after `Close` or `Cancel`, returns false |
| `Close(swingId)` | Closes it when that id is the open one |
| `Cancel` | Closes whatever is open. That id stays consumed |
| `CancelIfNot(swingId)` | Closes the window when it belongs to a different swing |
| `UseAnimatorEvents` | Makes `MeleeHitQuery` require `IsOpenFor` the actor's `SwingId` in addition to `CanConnectHits` |

`AttackWindowRelay.OnAttackWindowOpened` and `OnAttackWindowClosed` are the animation event names. The relay ignores an open that arrives while `CanConnectHits` is false. `OnDisable` cancels the window.

`CombatAnimationDriver.Present` writes animator parameters when a controller is assigned. With no animator it only cancels a stale window. Parameters: `Speed`, `IsGrounded`, `IsBlocking`, `IsDodging`, `IsLockedOn`, `AttackType` (0, 1 light, 2 heavy), `HitReaction`, `IsDead`.

## Dodge

`DodgeDirectionReader.Read(moveX, moveY)` returns Forward, Backward, Left, or Right. The dead zone is 0.2. The larger axis wins. A quiet stick is Forward.

`DodgeTravel.YawDegrees(referenceYaw, direction)` adds 0, 180, -90, or 90 degrees. `DodgeTravel.Toward` is the flat yaw from the body to a `WorldPoint`. Locked dodges use that yaw as the reference. Free dodges use the camera yaw. `ThirdPersonPlayer` latches the result for the dodge.

Cost is 20 stamina, startup 0.06 s, active i-frames 0.25 s, recovery 0.20 s, travel 3.2 m. Those numbers stay on `CombatTuning` and `CombatMotionSettings`.

## Enemy

`EnemyMode` adds Telegraph and Patrol.

| Mode | Behaviour |
| --- | --- |
| Idle | Wait until the target is inside 8 m |
| Chase | Close until 1.25 m |
| Telegraph | Hold `TelegraphDuration` (0.30 s). No hit window |
| Attack | Press light under 1.05 m, otherwise heavy, once |
| Recovery | Wait until the actor is idle and another swing is affordable |
| Stunned | `StunDuration` 0.55 s after a non-fatal hit, then chase or patrol |
| Dead | Stay down |
| Patrol | `WantsReturn` walks to the spawn. `AtAnchor` returns to Idle |

Light profile: 0.40 / 0.22 / 0.48 s, 12 damage, 8 stamina. Heavy profile: 0.55 / 0.28 / 0.62 s, 18 damage, 14 stamina. Cooldown 0.45 s. The brain reads `AttackStaminaCost` and `HeavyStaminaCost`, which `GameComposer` checks against those profiles.

## Stamina

`Stamina.TrySpend` spends the whole cost or nothing. Current never goes below zero. A successful spend sets the regen delay. `Tick` waits that delay, then adds `RegenPerSecond` and caps at `Maximum`.

Player defaults: maximum 100, regen 25 per second, delay 0.70 s. Light 12, heavy 28, dodge 20, block 8. The same `Stamina` instance on the actor is the only pool.

## Animation

`AnimationConfiguration.CreatePlayer` and `CreateEnemy` are the clip lists. A null clip name is an empty slot.

| Role | Player clip | Enemy clip | Length | Source |
| --- | --- | --- | --- | --- |
| Idle | Idle_Loop | Idle_Loop | 2.500 s, loop | UAL1 |
| Walk | Walk_Loop | Walk_Loop | 1.333 s, loop | UAL1 |
| Run | Sprint_Loop | Sprint_Loop | 0.667 s, loop | UAL1 |
| Jump | Jump_Start | none | 1.333 s | UAL1 |
| Fall | Jump_Loop | none | 2.500 s, loop | UAL1 |
| Landing | Jump_Land | none | 1.267 s | UAL1 |
| Light attack | Sword_Regular_A | Sword_Attack | 0.433 s / 1.533 s | UAL2 / UAL1 |
| Heavy attack | Sword_Attack | Sword_Regular_C | 1.533 s / 2.000 s | UAL1 / UAL2 |
| Block loop | Sword_Block | none | 1.233 s | UAL2 |
| Dodge forward | Roll | none | 1.467 s | UAL1 |
| Hit | Hit_Chest | Hit_Chest | 0.333 s | UAL1 |
| Death | Death01 | Death01 | 2.400 s | UAL1 |

Empty on both: Block Start, Block End, Dodge Backward, Dodge Left, Dodge Right, Stunned. Dodge Backward, Left, and Right are not copies of `Roll`. Every dodge direction still sets `DodgeDirection`, and the one connected state is `DodgeForward`.

Player speed thresholds are idle at or below 0.2, walk around 4.5, run around 7.5. Enemy thresholds are 0.2, 3.25, and 6.5, so a chase at 3.25 plays Walk. Run is in the blend tree above that.

`AttackTimingCheck.Compare` places the hit window at `Startup` and `Startup + Active` on the clip. For the player light clip those normalized times are 0.12/0.433 and 0.30/0.433. The heavy clip uses 0.35/1.533 and 0.57/1.533. Both windows fit. None of the connected clips has the same length as the full action. Combat timings were not changed to match the clips. The enemy light window ends at 0.62 s inside the 1.533 s clip. The enemy heavy window ends at 0.83 s inside the 2.000 s clip.

`AnimationStateBridge.Advance` is the only pose source. `PlayerAnimatorController.Apply` writes it. Parameters:

| Parameter | Type | Values |
| --- | --- | --- |
| Speed | float | Planar metres per second |
| VerticalSpeed | float | Metres per second, negative down |
| IsGrounded | bool | |
| IsBlocking | bool | |
| IsDodging | bool | |
| IsLockedOn | bool | |
| IsDead | bool | |
| IsStunned | bool | |
| AttackType | int | 0 none, 1 light, 2 heavy |
| DodgeDirection | int | 0 forward, 1 back, 2 left, 3 right |
| Locomotion | int | 0 idle, 1 walk, 2 run, 3 jump, 4 fall, 5 landing |
| BlockPhase | int | 0 none, 1 start, 2 loop, 3 end |
| HitReaction | trigger | A hit that lost health or was blocked |
| JustLanded | trigger | The frame the body becomes grounded |

Event flow: the attack state calls `AnimationEventReceiver.OnAttackWindowOpened`, then `OnAttackWindowClosed`, and `OnAttackInterrupted` on exit. A clip event can call the same three names. The receiver calls `AttackWindow` and does not change health. `UseAnimatorEvents` is set only after a controller resource loads. `WeaponGrip` ids on the player are `practice` and `practice-long`. `WeaponSocket.Equip` swaps them. The mesh is a cube.

## Feedback

`CombatFeedback` watches `ReceivedHitCount`. A real hit plays a 180 Hz tone, a small sphere, and a `TextMesh` number. A blocked hit plays 420 Hz and a blue flash. A dodge burst plays 140 Hz and a short ghost. The clips are generated with `AudioClip.Create`. There is no imported audio asset.

## What was run

`/tmp/dotnet/dotnet test /tmp/combat-polish-tests/CombatPolish.Tests.csproj --nologo --verbosity minimal`

That project compiles `TheLastBeacon.Domain` and the Edit Mode test sources with the .NET SDK and NUnit. It is not the Unity Test Runner.

Result: Passed 55, failed 0, skipped 0.

A Play session in the Unity 6.3 Editor watched the arena after `CharacterAnimationBuilder` wrote both animator controllers. The controllers are generated on that machine and are not committed. Both mannequins stood. The practice blade sat in the right hand. Light and heavy swings, a held block, a roll that returns to standing, a jump, and a fatal hit were watched. Middle mouse kept the camera on the enemy. The clips are Generic. A Humanoid retarget on this skeleton tore the mesh, so that path was not kept. The Unity Test Runner has not run the Edit Mode or Play Mode assemblies. `Assets/Scenes/Prototype_Arena.unity` is the empty `GameBootstrap` scene. This environment has not opened it.
