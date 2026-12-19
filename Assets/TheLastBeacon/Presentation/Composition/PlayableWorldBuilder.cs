using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Application.Movement;
using TheLastBeacon.Application.Sessions;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Domain.Animation;
using TheLastBeacon.Domain.World;
using TheLastBeacon.Presentation.Animation;
using TheLastBeacon.Presentation.Audio;
using TheLastBeacon.Presentation.Combat;
using TheLastBeacon.Presentation.Enemy;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.UI;
using TheLastBeacon.Presentation.World;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastBeacon.Presentation.Composition
{
    /// <summary>
    /// Builds the arena: floor, obstacles, runtime NavMesh, player, enemy, camera, light, and vitals UI.
    /// Called only from <see cref="GameComposer"/>. Every reference the camera,
    /// the combat volumes, the agent, and the vitals readout need is assigned here.
    /// </summary>
    public static class PlayableWorldBuilder
    {
        public const string PlayerLayerName = "Player";
        public const string PlayerTagName = "Player";
        const float MinionGuardClearance = 14f;
        const float MinionBonfireClearance = 10f;

        /// <summary>Just over the guard's head at full size; a lesser foe's bar scales with its height.</summary>
        const float BarHeight = 1.93f;
        const float BeaconDoorDistance = 6.4f;
        static readonly float[] MinionRouteMeters = { 20f, 35f, 37f };
        static readonly float[] MinionSideMeters = { 0f, -1.2f, 1.6f };

        /// <summary>How a lesser foe differs from the guard's body. Tempo slows the animator and the walk.</summary>
        sealed class FoeLook
        {
            public Vector3 Scale;
            public Color Shade;
            public float Tempo;
        }

        static readonly FoeLook MinionLook = new FoeLook
        {
            Scale = Vector3.one * 0.88f,
            Shade = new Color(0.55f, 0.55f, 0.6f, 1f),
            Tempo = 1f,
        };

        static readonly FoeLook BruteLook = new FoeLook
        {
            Scale = new Vector3(1.22f, 1.06f, 1.22f),
            Shade = new Color(0.62f, 0.44f, 0.38f, 1f),
            Tempo = CombatTuning.BruteTempo,
        };

        public static PlayableWorld Build(
            GameSession session,
            CombatActor playerCombat,
            CombatMotionSettings playerMotion,
            EnemyBrain enemyBrain,
            CombatActor enemyCombat,
            CombatMotionSettings enemyHits,
            EnemyMotionSettings enemyMotion,
            EnemyTuning enemyTuning,
            RespawnSite respawn,
            EncounterRoster encounters,
            CombatActor[] minionCombats = null,
            EnemyBrain[] minionBrains = null,
            bool showTitle = false)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            if (playerCombat == null)
            {
                throw new ArgumentNullException(nameof(playerCombat));
            }

            if (playerMotion == null)
            {
                throw new ArgumentNullException(nameof(playerMotion));
            }

            if (enemyBrain == null)
            {
                throw new ArgumentNullException(nameof(enemyBrain));
            }

            if (enemyCombat == null)
            {
                throw new ArgumentNullException(nameof(enemyCombat));
            }

            if (enemyHits == null)
            {
                throw new ArgumentNullException(nameof(enemyHits));
            }

            if (enemyMotion == null)
            {
                throw new ArgumentNullException(nameof(enemyMotion));
            }

            if (enemyTuning == null)
            {
                throw new ArgumentNullException(nameof(enemyTuning));
            }

            if (respawn == null)
            {
                throw new ArgumentNullException(nameof(respawn));
            }

            if (encounters == null)
            {
                throw new ArgumentNullException(nameof(encounters));
            }

            if (playerCombat.Id == enemyCombat.Id)
            {
                throw new ArgumentException("The player and the enemy need different combat ids.");
            }

            if (session.PlayerInput == null)
            {
                throw new InvalidOperationException("GameSession has no player input.");
            }

            int playerLayer = LayerMask.NameToLayer(PlayerLayerName);
            if (playerLayer < 0)
            {
                throw new InvalidOperationException(
                    "Layer '" + PlayerLayerName + "' is missing from TagManager.");
            }

            BlockoutPlaySpace blockout = BlockoutPlaySpace.FindActive();
            bool authoredLevel = blockout != null;
            if (authoredLevel)
            {
                blockout.Validate();
            }

            var root = new GameObject("PlayableWorld");
            if (authoredLevel)
            {
                root.transform.SetParent(blockout.transform, false);
            }

            var playerMaterial = CreateLitMaterial(new Color(0.45f, 0.32f, 0.18f));
            GameObject navRoot = null;
            if (!authoredLevel)
            {
                navRoot = new GameObject("RuntimeNavMesh");
                navRoot.transform.SetParent(root.transform, false);
                var groundMaterial = CreateLitMaterial(new Color(0.22f, 0.24f, 0.27f));
                var obstacleMaterial = CreateLitMaterial(new Color(0.35f, 0.38f, 0.42f));
                var pillarMaterial = CreateLitMaterial(new Color(0.30f, 0.32f, 0.34f));
                var crateMaterial = CreateLitMaterial(new Color(0.42f, 0.32f, 0.22f));

                CreateGround(navRoot.transform, groundMaterial);
                // Behind the spawn point, inside the default camera distance, so collision
                // pulls the camera forward on the first frame. Not Walkable, like the other blocks.
                CreateBlock(
                    navRoot.transform,
                    "CameraObstacle",
                    new Vector3(0f, 1.5f, -2.2f),
                    new Vector3(6f, 3f, 0.6f),
                    obstacleMaterial);
                CreateBlock(
                    navRoot.transform,
                    "ArenaPillar",
                    new Vector3(4.2f, 1.25f, 1.4f),
                    new Vector3(1.1f, 2.5f, 1.1f),
                    pillarMaterial);
                CreateBlock(
                    navRoot.transform,
                    "ArenaCrate",
                    new Vector3(-3.6f, 0.55f, 2.4f),
                    new Vector3(1.5f, 1.1f, 1.5f),
                    crateMaterial);
                CreateBlock(
                    navRoot.transform,
                    "ArenaBarrier",
                    new Vector3(5.2f, 0.7f, 6.4f),
                    new Vector3(2.4f, 1.4f, 0.8f),
                    obstacleMaterial);
            }

            float lookYaw = authoredLevel ? blockout.LookYawDegrees : 0f;
            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(root.transform, false);
            if (authoredLevel)
            {
                playerObject.transform.position = blockout.PlayerSpawn.position;
                playerObject.transform.rotation = Quaternion.Euler(0f, lookYaw, 0f);
            }
            else
            {
                playerObject.transform.position = new Vector3(0f, 0.05f, 0f);
            }
            playerObject.tag = PlayerTagName;
            var controller = playerObject.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(playerObject.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            var bodyCollider = body.GetComponent<Collider>();
            if (bodyCollider == null)
            {
                throw new InvalidOperationException("Player body capsule was created without a collider.");
            }

            UnityEngine.Object.DestroyImmediate(bodyCollider);
            var bodyRenderer = body.GetComponent<Renderer>();
            bodyRenderer.sharedMaterial = playerMaterial;

            var pivotObject = new GameObject("CameraPivot");
            pivotObject.transform.SetParent(playerObject.transform, false);
            pivotObject.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            SetLayerRecursively(playerObject, playerLayer);
            var rig = pivotObject.AddComponent<ThirdPersonCameraRig>();
            var cameraSettings = new ThirdPersonCameraSettings();
            if (authoredLevel)
            {
                cameraSettings.InitialPitchDegrees = blockout.CameraPitchDegrees;
            }

            rig.Initialize(cameraSettings, lookYaw);

            var virtualCameraObject = new GameObject("ThirdPersonCamera");
            virtualCameraObject.transform.SetParent(root.transform, false);
            var virtualCamera = virtualCameraObject.AddComponent<CinemachineCamera>();
            virtualCamera.Follow = pivotObject.transform;
            var follow = virtualCameraObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = cameraSettings.CameraDistance;
            follow.ShoulderOffset = cameraSettings.ShoulderOffset;
            follow.VerticalArmLength = cameraSettings.VerticalArmLength;
            follow.CameraSide = cameraSettings.CameraSide;
            follow.Damping = cameraSettings.FollowDamping;
            var obstacles = follow.AvoidObstacles;
            obstacles.Enabled = true;
            obstacles.CollisionFilter = 1 << LayerMask.NameToLayer("Default");
            obstacles.CameraRadius = cameraSettings.CollisionRadius;
            obstacles.DampingIntoCollision = cameraSettings.DampingIntoCollision;
            obstacles.DampingFromCollision = cameraSettings.DampingFromCollision;
            obstacles.IgnoreTag = PlayerTagName;
            follow.AvoidObstacles = obstacles;
            HitFeel.Listen(virtualCameraObject);
            if (virtualCamera.Follow != pivotObject.transform)
            {
                throw new InvalidOperationException("Cinemachine follow target was not assigned.");
            }

            if (!follow.AvoidObstacles.Enabled)
            {
                throw new InvalidOperationException("Cinemachine obstacle avoidance was not enabled.");
            }

            virtualCamera.ForceCameraPosition(
                pivotObject.transform.position - (pivotObject.transform.forward * cameraSettings.CameraDistance),
                pivotObject.transform.rotation);

            var playerHurtbox = playerObject.AddComponent<Hurtbox>();
            playerHurtbox.Initialize(playerCombat);
            var hits = playerObject.AddComponent<MeleeHitQuery>();
            hits.Initialize(playerCombat, playerMotion);
            var playerWindow = new AttackWindow();
            hits.SetGate(playerWindow);
            playerObject.AddComponent<AttackWindowRelay>().Initialize(playerWindow, playerCombat);
            var playerConfiguration = AnimationConfiguration.CreatePlayer();
            var playerAnimation = playerObject.AddComponent<CombatAnimationDriver>();
            playerAnimation.Initialize(playerCombat, playerWindow, playerConfiguration);
            var playerPresenter = playerObject.AddComponent<PlayerAnimatorController>();
            playerObject.AddComponent<CharacterVisualMount>().Mount(
                bodyRenderer,
                playerCombat,
                playerWindow,
                playerAnimation,
                playerPresenter,
                playerConfiguration);
            SetLayerRecursively(playerObject, playerLayer);
            var playerFeedback = playerObject.AddComponent<CombatFeedback>();
            playerFeedback.Initialize(playerCombat, false);
            playerObject.AddComponent<CharacterSounds>().Initialize(playerCombat, false, 0.8f, true);
            var lockOn = playerObject.AddComponent<TargetLockOnController>();
            lockOn.Initialize(LockOnTuning.CreateDefault(), pivotObject.transform, playerLayer);
            var player = playerObject.AddComponent<ThirdPersonPlayer>();
            player.Initialize(
                session.PlayerInput,
                rig,
                controller,
                new PlayerMotorTuning(),
                playerCombat,
                hits,
                playerMotion,
                bodyRenderer);
            player.BindLockOn(lockOn);
            player.BindAnimation(playerAnimation);
            player.BindFeedback(playerFeedback);
            player.BindRespawn(respawn);
            playerObject.AddComponent<FlaskPresence>().Initialize(player.Flask);
            playerObject.AddComponent<DrinkPose>().Initialize(player.Flask);
            Vector3 enemySpawn = new Vector3(0f, 0.2f, enemyMotion.SpawnForward);
            Quaternion enemyFacing = Quaternion.identity;
            if (authoredLevel)
            {
                CarveObstacles(blockout.WalkableRoot);
                BuildRuntimeNavMesh(
                    blockout.WalkableRoot,
                    blockout.PlayerSpawn.position + (Vector3.up * 0.2f),
                    "player spawn");
                enemySpawn = blockout.EnemySpawn.position;
                enemyFacing = blockout.EnemySpawn.rotation;
            }
            else
            {
                BuildRuntimeNavMesh(navRoot, new Vector3(0f, 0.2f, 0f), "player spawn");
            }

            TestEnemy enemy = CreateTestEnemy(
                root.transform,
                playerObject.transform,
                playerCombat,
                enemyBrain,
                enemyCombat,
                enemyHits,
                enemyMotion,
                enemyTuning,
                lockOn,
                enemySpawn,
                enemyFacing);
            encounters.Register(new EnemyEncounterLink(enemy, true));
            var minions = new List<CombatActor>();
            var minionBodies = new List<Transform>();
            if (authoredLevel && minionCombats != null && minionBrains != null)
            {
                List<Pose> spots = MinionSpots(
                    blockout.PlayerSpawn.position,
                    blockout.EnemySpawn.position,
                    BonfireMarker.Find(BonfireMarker.ShoreId));
                int count = Mathf.Min(spots.Count, Mathf.Min(minionCombats.Length, minionBrains.Length));
                for (int i = 0; i < count; i++)
                {
                    bool brute = i == GameComposer.BruteIndex;
                    TestEnemy minion = CreateTestEnemy(
                        root.transform,
                        playerObject.transform,
                        playerCombat,
                        minionBrains[i],
                        minionCombats[i],
                        enemyHits,
                        enemyMotion,
                        enemyTuning,
                        lockOn,
                        spots[i].position,
                        spots[i].rotation,
                        brute ? BruteLook : MinionLook);
                    minion.name = brute ? "ShoreBrute" : "ShoreWretch_" + (i + 1);
                    encounters.Register(new EnemyEncounterLink(minion));
                    minions.Add(minionCombats[i]);
                    minionBodies.Add(minion.transform);
                }
            }

            playerFeedback.BindOpponent(enemy.transform);
            player.BindEncounter(encounters);
            var music = root.AddComponent<MusicDirector>();
            music.Initialize(enemyBrain, playerCombat);
            for (int i = 0; i < minions.Count; i++)
            {
                music.AddLesser(minionBrains[i]);
            }
            var swayBodies = new List<Transform> { playerObject.transform, enemy.transform };
            swayBodies.AddRange(minionBodies);
            FoliageSway.Create(root.transform, swayBodies);
            ArenaVitals.Create(root.transform, playerCombat);
            FlaskCounter.Create(root.transform, player.Flask);
            SoulCounter.Create(root.transform, player.Souls);
            SoulHarvest harvest = SoulHarvest.Create(
                root.transform,
                player,
                session.PlayerInput,
                BonfirePromptView.Create(root.transform));
            harvest.AddBounty(enemyCombat, SoulHarvest.GuardReward);
            for (int i = 0; i < minions.Count; i++)
            {
                harvest.AddBounty(minions[i], i == GameComposer.BruteIndex ? SoulHarvest.BruteReward : SoulHarvest.MinionReward);
            }
            EncounterScreens screens = EncounterScreens.Create(root.transform, playerCombat, enemyCombat);
            DeathMood.Create(root.transform, playerCombat);
            VictoryMood.Create(root.transform, playerCombat, enemyCombat);
            HitFeel.Create(root.transform, playerCombat, enemyCombat);
            LowHealthMood.Create(root.transform, playerCombat);
            BossHealthBar.Create(root.transform, enemyCombat, enemyBrain, "Fallen Guard");
            LockOnMarker.Create(root.transform, lockOn);
            if (minions.Count > 0)
            {
                EnemyHealthBars bars = EnemyHealthBars.Create(root.transform, lockOn);
                for (int i = 0; i < minions.Count; i++)
                {
                    FoeLook look = i == GameComposer.BruteIndex ? BruteLook : MinionLook;
                    bars.Track(minions[i], minionBodies[i], BarHeight * look.Scale.y);
                }
            }

            GameMenus menus = GameMenus.Create(root.transform, session.PlayerInput, playerCombat, rig, showTitle);
            menus.BindHints(ControlHints.Create(root.transform, session.PlayerInput, enemyBrain, menus));
            BonfireInteraction interaction = null;
            BeaconKindling beacon = null;
            if (authoredLevel)
            {
                GameObject lighthouse = GameObject.Find("ForgottenShore/Environment/Lighthouse");
                if (lighthouse != null)
                {
                    GuardReadability.Attach(enemy);
                    beacon = CreateBeacon(root.transform, lighthouse.transform, blockout.EnemySpawn.position, player, session.PlayerInput, screens, enemy);
                    var atmosphere = lighthouse.transform.root.GetComponentInChildren<ShoreAtmosphere>();
                    if (atmosphere != null)
                    {
                        atmosphere.BindBeacon(beacon);
                    }
                    ShoreEnding.Create(root.transform, beacon, lighthouse.transform, session.PlayerInput, playerCombat, playerObject.transform);
                }

                FallZone zone = FallZone.FindActive();
                if (zone != null)
                {
                    zone.Watch(player, respawn, blockout.PlayerSpawn);
                }

                playerObject.AddComponent<PlayerDeathReturn>().Watch(player, respawn, blockout.PlayerSpawn);

                BonfireMarker marker = BonfireMarker.Find(BonfireMarker.ShoreId);
                if (marker != null)
                {
                    BonfirePromptView prompt = BonfirePromptView.Create(root.transform);
                    interaction = marker.gameObject.AddComponent<BonfireInteraction>();
                    interaction.Bind(player, session.PlayerInput, respawn, prompt);
                    interaction.BindTitles(screens);
                    BonfireMenu bonfireMenu = BonfireMenu.Create(
                        root.transform,
                        session.PlayerInput,
                        player.Souls,
                        player.Flask,
                        new FlaskStrengthening(player.Flask.MaxCharges),
                        player.Level,
                        playerCombat);
                    interaction.BindMenu(bonfireMenu);
                    menus.BindBonfire(bonfireMenu);
                }
            }

            if (showTitle)
            {
                menus.BindSave(ProgressKeeper.Create(
                    root.transform,
                    player,
                    respawn,
                    authoredLevel ? blockout.PlayerSpawn : null,
                    interaction,
                    harvest,
                    enemy,
                    beacon));
            }

            GameObject createdCamera = EnsureMainCamera();
            GameObject createdLight = EnsureDirectionalLight();
            return new PlayableWorld(root, player, createdCamera, createdLight);
        }

        /// <summary>The kindling spot stands at the foot of the lighthouse on the side facing the arena.</summary>
        static BeaconKindling CreateBeacon(
            Transform parent,
            Transform lighthouse,
            Vector3 arena,
            ThirdPersonPlayer player,
            IPlayerInput input,
            EncounterScreens titles,
            TestEnemy guard)
        {
            Vector3 foot = lighthouse.position;
            Vector3 toward = arena - foot;
            toward.y = 0f;
            Vector3 door = foot + (toward.normalized * BeaconDoorDistance);
            if (NavMesh.SamplePosition(door, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                door = hit.position;
            }

            return BeaconKindling.Create(
                parent,
                lighthouse,
                door,
                player,
                input,
                titles,
                () => guard.IsDefeated || !guard.gameObject.activeSelf);
        }

        static void CreateGround(Transform parent, Material material)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.SetParent(parent, false);
            ground.transform.localScale = new Vector3(30f, 1f, 30f);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.GetComponent<Renderer>().sharedMaterial = material;
        }

        static void CarveObstacles(GameObject walkableRoot)
        {
            int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkable < 0)
            {
                throw new InvalidOperationException("NavMesh area 'Not Walkable' is missing.");
            }

            ShoreObstacle[] obstacles = walkableRoot.GetComponentsInChildren<ShoreObstacle>(true);
            for (int i = 0; i < obstacles.Length; i++)
            {
                NavMeshModifier modifier = obstacles[i].GetComponent<NavMeshModifier>();
                if (modifier == null)
                {
                    modifier = obstacles[i].gameObject.AddComponent<NavMeshModifier>();
                }

                modifier.overrideArea = true;
                modifier.area = notWalkable;
            }
        }

        static void BuildRuntimeNavMesh(GameObject navRoot, Vector3 requiredSample, string label)
        {
            var surface = navRoot.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
            {
                throw new InvalidOperationException(
                    "Runtime NavMesh build produced no data. Import com.unity.ai.navigation and press Play again.");
            }

            RequireOnNavMesh(requiredSample, label);
        }

        static void RequireOnNavMesh(Vector3 position, string label)
        {
            NavMeshHit hit;
            if (!NavMesh.SamplePosition(position, out hit, 2f, NavMesh.AllAreas))
            {
                throw new InvalidOperationException(
                    "Runtime NavMesh does not cover the " + label + ".");
            }
        }

        static TestEnemy CreateTestEnemy(
            Transform parent,
            Transform player,
            CombatActor playerCombat,
            EnemyBrain brain,
            CombatActor combat,
            CombatMotionSettings hitsMotion,
            EnemyMotionSettings motion,
            EnemyTuning tuning,
            TargetLockOnController lockOn,
            Vector3 spawn,
            Quaternion homeRotation,
            FoeLook look = null)
        {
            NavMeshHit navHit;
            if (!NavMesh.SamplePosition(spawn, out navHit, 2f, NavMesh.AllAreas))
            {
                throw new InvalidOperationException(
                    "Runtime NavMesh does not cover the enemy spawn.");
            }

            var enemy = new GameObject("TestEnemy");
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = navHit.position;
            var agent = enemy.AddComponent<NavMeshAgent>();
            agent.speed = motion.Speed;
            agent.acceleration = motion.Acceleration;
            agent.angularSpeed = motion.AngularSpeed;
            agent.stoppingDistance = motion.StoppingDistance;
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.baseOffset = 0f;
            agent.autoBraking = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            if (!agent.Warp(navHit.position))
            {
                throw new InvalidOperationException(
                    "NavMeshAgent could not warp onto the runtime NavMesh.");
            }

            enemy.transform.rotation = homeRotation;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(enemy.transform, false);
            body.transform.localPosition = new Vector3(0f, 1.02f, 0f);
            body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            var bodyCollider = body.GetComponent<CapsuleCollider>();
            bodyCollider.isTrigger = true;
            var renderer = body.GetComponent<Renderer>();
            renderer.sharedMaterial = CreateLitMaterial(new Color(0.38f, 0.12f, 0.14f));
            var hurtbox = body.AddComponent<Hurtbox>();
            hurtbox.Initialize(combat);
            var hits = enemy.AddComponent<MeleeHitQuery>();
            hits.Initialize(combat, hitsMotion);
            hits.OnlyHit(playerCombat);
            var window = new AttackWindow();
            hits.SetGate(window);
            enemy.AddComponent<AttackWindowRelay>().Initialize(window, combat);
            var enemyConfiguration = AnimationConfiguration.CreateEnemy();
            var animation = enemy.AddComponent<CombatAnimationDriver>();
            animation.Initialize(combat, window, enemyConfiguration);
            var enemyPresenter = enemy.AddComponent<PlayerAnimatorController>();
            enemy.AddComponent<CharacterVisualMount>().Mount(
                renderer,
                combat,
                window,
                animation,
                enemyPresenter,
                enemyConfiguration);
            if (look != null)
            {
                MakeLesser(enemy.transform, body.transform, look);
                agent.speed *= look.Tempo;
            }

            var feedback = enemy.AddComponent<CombatFeedback>();
            feedback.Initialize(combat, true);
            feedback.BindOpponent(player);
            enemy.AddComponent<CharacterSounds>().Initialize(combat, true, 1f);
            var lockable = enemy.AddComponent<LockableCombatant>();
            lockable.Initialize(combat);
            if (lockOn != null)
            {
                lockOn.Register(lockable);
            }

            var view = enemy.AddComponent<TestEnemy>();
            view.Initialize(
                brain,
                combat,
                playerCombat,
                player,
                agent,
                hits,
                renderer,
                tuning.AnchorRadius);
            return view;
        }

        /// <summary>
        /// Spots for the lesser foes along the walked route from the entrance to the guard:
        /// one at the first switchback, a pair further down. A spot too close to the guard
        /// or the bonfire is skipped. Each faces back up the route.
        /// </summary>
        static List<Pose> MinionSpots(Vector3 entrance, Vector3 guard, BonfireMarker bonfire)
        {
            var spots = new List<Pose>();
            NavMeshHit from;
            NavMeshHit to;
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(entrance, out from, 2f, NavMesh.AllAreas)
                || !NavMesh.SamplePosition(guard, out to, 2f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
            {
                return spots;
            }

            for (int i = 0; i < MinionRouteMeters.Length; i++)
            {
                if (!AlongPath(path.corners, MinionRouteMeters[i], out Vector3 point, out Vector3 heading))
                {
                    continue;
                }

                Vector3 side = Vector3.Cross(Vector3.up, heading).normalized;
                point += side * MinionSideMeters[i];
                if (!NavMesh.SamplePosition(point, out NavMeshHit sampled, 2f, NavMesh.AllAreas))
                {
                    continue;
                }

                point = sampled.position;
                if (Vector3.Distance(point, to.position) < MinionGuardClearance
                    || (bonfire != null && Vector3.Distance(point, bonfire.transform.position) < MinionBonfireClearance))
                {
                    continue;
                }

                spots.Add(new Pose(point, Quaternion.LookRotation(-heading, Vector3.up)));
            }

            return spots;
        }

        static bool AlongPath(Vector3[] corners, float meters, out Vector3 point, out Vector3 heading)
        {
            float walked = 0f;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector3 segment = corners[i] - corners[i - 1];
                float length = segment.magnitude;
                Vector3 flat = new Vector3(segment.x, 0f, segment.z);
                if (walked + length >= meters && flat.sqrMagnitude > 0.0001f)
                {
                    point = corners[i - 1] + (segment * ((meters - walked) / length));
                    heading = flat.normalized;
                    return true;
                }

                walked += length;
            }

            point = Vector3.zero;
            heading = Vector3.forward;
            return false;
        }

        /// <summary>The guard's body, rescaled, shaded and retimed for a lesser foe.</summary>
        static void MakeLesser(Transform enemy, Transform body, FoeLook look)
        {
            body.localScale = Vector3.Scale(body.localScale, look.Scale);
            body.localPosition = Vector3.Scale(body.localPosition, look.Scale);
            Transform visual = enemy.Find("Visual");
            if (visual == null)
            {
                return;
            }

            visual.localScale = look.Scale;
            foreach (Animator animator in visual.GetComponentsInChildren<Animator>(true))
            {
                animator.speed = look.Tempo;
            }
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.GetComponentInParent<WeaponSocket>() != null)
                {
                    continue;
                }

                Material[] materials = renderer.materials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i].HasProperty("_BaseColor"))
                    {
                        materials[i].SetColor("_BaseColor", materials[i].GetColor("_BaseColor") * look.Shade);
                    }
                }

                renderer.materials = materials;
            }
        }

        static void CreateBlock(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            var renderer = block.GetComponent<Renderer>();
            if (renderer == null)
            {
                throw new InvalidOperationException(name + " was created without a renderer.");
            }

            renderer.sharedMaterial = material;
            int notWalkable = NavMesh.GetAreaFromName("Not Walkable");
            if (notWalkable < 0)
            {
                throw new InvalidOperationException("NavMesh area 'Not Walkable' is missing.");
            }

            var modifier = block.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = notWalkable;
        }

        static GameObject EnsureMainCamera()
        {
            var camera = Camera.main;
            GameObject created = null;
            if (camera == null)
            {
                created = new GameObject("Main Camera");
                created.tag = "MainCamera";
                camera = created.AddComponent<Camera>();
                created.AddComponent<AudioListener>();
            }

            camera.nearClipPlane = 0.05f;
            if (camera.GetComponent<CinemachineBrain>() == null)
            {
                camera.gameObject.AddComponent<CinemachineBrain>();
            }

            return created;
        }

        static GameObject EnsureDirectionalLight()
        {
            if (UnityEngine.Object.FindAnyObjectByType<Light>() != null)
            {
                return null;
            }

            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return lightObject;
        }

        static Material CreateLitMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "Shader 'Universal Render Pipeline/Lit' was not found. The URP package is not active.");
            }

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            else
            {
                material.color = color;
            }

            return material;
        }

        static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            gameObject.layer = layer;
            var transform = gameObject.transform;
            for (var i = 0; i < transform.childCount; i++)
            {
                SetLayerRecursively(transform.GetChild(i).gameObject, layer);
            }
        }
    }
}
