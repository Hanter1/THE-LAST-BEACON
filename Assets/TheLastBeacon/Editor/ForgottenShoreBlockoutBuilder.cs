using System.IO;
using TheLastBeacon.Presentation.Composition;
using TheLastBeacon.Presentation.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Writes the Forgotten Shore gameplay geometry. Materials, the sky, and dressing
    /// rocks are applied afterwards by <see cref="ForgottenShoreArtPass"/>, so a full
    /// rebuild does not leave the flat greybox colours in place.
    /// Prototype_Arena is not opened and is not overwritten.
    /// </summary>
    public static class ForgottenShoreBlockoutBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity";
        const string MeshFolder = "Assets/_Project/Art/ForgottenShore/Meshes";
        const string MaterialFolder = "Assets/_Project/Art/ForgottenShore/Materials";

        [MenuItem("The Last Beacon/Build Forgotten Shore Blockout")]
        public static void Build()
        {
            Scene active = EditorSceneManager.GetActiveScene();
            if (active.isDirty)
            {
                throw new System.InvalidOperationException(
                    "The open scene has unsaved changes (" + active.path + "). Save it before building Forgotten Shore.");
            }

            EnsureFolder("Assets/_Project");
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder("Assets/_Project/Scenes/Levels");
            EnsureFolder("Assets/_Project/Art");
            EnsureFolder("Assets/_Project/Art/ForgottenShore");
            if (AssetDatabase.IsValidFolder(MeshFolder))
            {
                AssetDatabase.DeleteAsset(MeshFolder);
            }

            if (AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.DeleteAsset(MaterialFolder);
            }

            EnsureFolder(MeshFolder);
            EnsureFolder(MaterialFolder);

            Material cliff = SaveMaterial("Cliff", new Color(0.38f, 0.40f, 0.43f), 0.08f, Color.black);
            Material path = SaveMaterial("Path", new Color(0.32f, 0.33f, 0.35f), 0.05f, Color.black);
            Material rock = SaveMaterial("Rock", new Color(0.30f, 0.31f, 0.33f), 0.06f, Color.black);
            Material tower = SaveMaterial("Tower", new Color(0.46f, 0.47f, 0.49f), 0.14f, Color.black);
            Material window = SaveMaterial("Window", new Color(0.05f, 0.06f, 0.07f), 0.4f, Color.black);
            Material lantern = SaveMaterial("Lantern", new Color(0.95f, 0.78f, 0.45f), 0.5f, new Color(1.4f, 0.85f, 0.35f));
            Material wood = SaveMaterial("Wood", new Color(0.28f, 0.20f, 0.13f), 0.12f, Color.black);
            Material flame = SaveMaterial("Flame", new Color(0.85f, 0.35f, 0.08f), 0.4f, new Color(1.6f, 0.45f, 0.08f));
            Material sea = SaveMaterial("Sea", new Color(0.16f, 0.20f, 0.24f), 0.35f, Color.black);
            Material ruin = SaveMaterial("Ruin", new Color(0.34f, 0.33f, 0.31f), 0.07f, Color.black);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var shore = new GameObject("ForgottenShore");
            Transform environment = CreateChild(shore.transform, "Environment");
            Transform gameplay = CreateChild(shore.transform, "Gameplay");
            Transform lighting = CreateChild(shore.transform, "Lighting");
            Transform cameraRoot = CreateChild(shore.transform, "Camera");
            Transform systems = CreateChild(shore.transform, "GameSystems");

            Transform mainCliff = CreateChild(environment, "MainCliff");
            Transform secondary = CreateChild(environment, "SecondaryCliffs");
            Transform lighthouse = CreateChild(environment, "Lighthouse");
            Transform lighthouseBase = CreateChild(environment, "LighthouseBase");
            Transform coastalPath = CreateChild(environment, "CoastalPath");
            Transform platforms = CreateChild(environment, "StonePlatforms");
            Transform ruins = CreateChild(environment, "Ruins");

            PlaceMesh(
                mainCliff,
                "CliffSurface",
                ForgottenShoreMeshes.Heightfield("CliffSurface"),
                cliff,
                Vector3.zero,
                Quaternion.identity,
                true,
                false);
            PlaceMesh(
                environment,
                "Sea",
                ForgottenShoreMeshes.Quad("Sea", 90f, 90f, -1.4f),
                sea,
                new Vector3(14f, 0f, 27f),
                Quaternion.identity,
                false,
                false);
            PlaceMesh(
                coastalPath,
                "PathRibbon",
                ForgottenShoreMeshes.PathRibbon("PathRibbon", 1.55f, 0.04f),
                path,
                Vector3.zero,
                Quaternion.identity,
                false,
                false);

            BuildLighthouse(lighthouse, lighthouseBase, tower, window, lantern);
            BuildRocks(secondary, platforms, rock);
            BuildRuins(ruins, ruin);
            Transform bonfire = BuildBonfire(gameplay, rock, wood, flame);
            Transform playerSpawn = CreateSpawn(gameplay, "PlayerSpawn", ForgottenShoreLayout.PlayerFlat, 0.05f);
            Transform enemySpawn = CreateSpawn(gameplay, "EnemySpawn", ForgottenShoreLayout.EnemyFlat, 0.15f);
            Transform combat = CreateChild(gameplay, "CombatArena");
            combat.position = ForgottenShoreLayout.Surface(30f, 22f, 0.02f);
            PlaceMesh(
                combat,
                "ArenaRing",
                ForgottenShoreMeshes.Cylinder("ArenaRing", 12f, 12f, 0.04f, 24),
                path,
                Vector3.zero,
                Quaternion.identity,
                false,
                false);

            Transform lanternAnchor = lighthouse.Find("Lantern");
            Vector3 lookPoint = lanternAnchor != null
                ? lanternAnchor.position
                : lighthouse.position + (Vector3.up * 30f);
            Vector3 lookFlat = lookPoint - playerSpawn.position;
            lookFlat.y = 0f;
            if (lookFlat.sqrMagnitude > 0.01f)
            {
                playerSpawn.rotation = Quaternion.LookRotation(lookFlat, Vector3.up);
            }

            CreateLights(lighting, lanternAnchor);
            Transform fog = CreateChild(lighting, "Fog");
            ShoreAtmosphere atmosphere = fog.gameObject.AddComponent<ShoreAtmosphere>();
            CreateCamera(cameraRoot, playerSpawn, lookPoint);
            atmosphere.Apply();

            systems.gameObject.AddComponent<GameBootstrap>();
            var space = systems.gameObject.AddComponent<BlockoutPlaySpace>();
            // 15 looks down onto both fighters. -8 looked up into the bowl wall.
            space.Bind(playerSpawn, enemySpawn, lanternAnchor, environment.gameObject, 15f);
            CreateFallZone(gameplay, playerSpawn);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            ForgottenShoreArtPass.Apply();
            Debug.Log("Saved " + ScenePath + " with cliff height " + ForgottenShoreLayout.Height(0f, -1f).ToString("0.0") + " at the player.");
        }

        static void BuildLighthouse(Transform lighthouse, Transform lighthouseBase, Material tower, Material window, Material lanternMaterial)
        {
            Vector3 basePoint = ForgottenShoreLayout.Surface(
                ForgottenShoreLayout.LighthouseFlat.x,
                ForgottenShoreLayout.LighthouseFlat.z,
                0f);
            lighthouseBase.position = basePoint;
            lighthouse.position = basePoint;
            PlaceMesh(
                lighthouseBase,
                "Plinth",
                ForgottenShoreMeshes.Cylinder("Plinth", 5.4f, 4.6f, 1.8f, 12),
                tower,
                Vector3.zero,
                Quaternion.identity,
                true,
                true);
            PlaceMesh(
                lighthouse,
                "Shaft",
                ForgottenShoreMeshes.Cylinder("Shaft", 3.3f, 2.35f, 28f, 12),
                tower,
                new Vector3(0f, 1.6f, 0f),
                Quaternion.identity,
                true,
                true);
            PlaceMesh(
                lighthouse,
                "Gallery",
                ForgottenShoreMeshes.Cylinder("Gallery", 3.5f, 3.5f, 0.45f, 12),
                tower,
                new Vector3(0f, 29.2f, 0f),
                Quaternion.identity,
                true,
                true);
            var lantern = new GameObject("Lantern");
            lantern.transform.SetParent(lighthouse, false);
            lantern.transform.localPosition = new Vector3(0f, 30.2f, 0f);
            PlaceMesh(
                lantern.transform,
                "Cage",
                ForgottenShoreMeshes.Cylinder("Cage", 1.35f, 1.35f, 3.2f, 8),
                window,
                Vector3.zero,
                Quaternion.identity,
                false,
                false);
            PlaceMesh(
                lantern.transform,
                "Beacon",
                ForgottenShoreMeshes.Cylinder("Beacon", 0.7f, 0.7f, 2.2f, 8),
                lanternMaterial,
                new Vector3(0f, 0.4f, 0f),
                Quaternion.identity,
                false,
                false);
            PlaceMesh(
                lantern.transform,
                "Roof",
                ForgottenShoreMeshes.Cylinder("Roof", 1.7f, 0.08f, 1.5f, 8),
                tower,
                new Vector3(0f, 3.2f, 0f),
                Quaternion.identity,
                false,
                false);
            for (int tier = 0; tier < 3; tier++)
            {
                float height = 6f + (tier * 7.5f);
                for (int side = 0; side < 4; side++)
                {
                    float angle = side * 90f;
                    Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                    float shaftT = Mathf.Clamp01((height - 1.6f) / 28f);
                    float radius = Mathf.Lerp(3.3f, 2.35f, shaftT);
                    Vector3 outward = rotation * Vector3.forward * radius;
                    PlaceMesh(
                        lighthouse,
                        "Window_" + tier + "_" + side,
                        ForgottenShoreMeshes.Box("Window", new Vector3(0.7f, 1.5f, 0.18f)),
                        window,
                        new Vector3(outward.x, height, outward.z),
                        rotation,
                        false,
                        false);
                }
            }
        }

        static void BuildRocks(Transform secondary, Transform platforms, Material rock)
        {
            Vector3[] spires =
            {
                new Vector3(-20f, 8f),
                new Vector3(-18f, 30f),
                new Vector3(48f, 16f),
                new Vector3(-22f, -4f)
            };
            float[] radii = { 5.5f, 4.2f, 6.5f, 3.8f };
            for (int i = 0; i < spires.Length; i++)
            {
                Vector3 point = ForgottenShoreLayout.Surface(spires[i].x, spires[i].y, -0.4f);
                PlaceMesh(
                    secondary,
                    "Spire_" + i,
                    ForgottenShoreMeshes.Rock("Spire_" + i, radii[i], 11 + (i * 3)),
                    rock,
                    point,
                    Quaternion.Euler(0f, 20f * i, 0f),
                    true,
                    true);
            }

            Vector3[] stones =
            {
                new Vector3(-9f, 14f),
                new Vector3(11f, 12f),
                new Vector3(14f, 20f),
                new Vector3(-4f, 28f),
                new Vector3(15.56f, 37.25f),
                new Vector3(24f, 40f),
                new Vector3(42.73f, 34.73f)
            };
            for (int i = 0; i < stones.Length; i++)
            {
                if (ForgottenShoreLayout.DistanceToPath(stones[i].x, stones[i].y, out _) < 4.4f)
                {
                    continue;
                }

                float combatX = stones[i].x - ForgottenShoreLayout.CombatCenter.x;
                float combatZ = stones[i].y - ForgottenShoreLayout.CombatCenter.z;
                float combatDistance = Mathf.Sqrt((combatX * combatX) + (combatZ * combatZ));
                if (combatDistance < 16f)
                {
                    continue;
                }

                Vector3 point = ForgottenShoreLayout.Surface(stones[i].x, stones[i].y, 0f);
                PlaceMesh(
                    secondary,
                    "Outcrop_" + i,
                    ForgottenShoreMeshes.Rock("Outcrop_" + i, 1.1f + ((i % 3) * 0.35f), 3 + i),
                    rock,
                    point,
                    Quaternion.Euler(0f, 35f * i, 0f),
                    true,
                    true);
            }

            Vector3[] slabs =
            {
                new Vector3(6.5f, 16f),
                new Vector3(-4.5f, 20f),
                new Vector3(16.5f, 32f)
            };
            for (int i = 0; i < slabs.Length; i++)
            {
                if (ForgottenShoreLayout.DistanceToPath(slabs[i].x, slabs[i].y, out _) < 4f)
                {
                    continue;
                }

                Vector3 point = ForgottenShoreLayout.Surface(slabs[i].x, slabs[i].y, 0.02f);
                PlaceMesh(
                    platforms,
                    "Slab_" + i,
                    ForgottenShoreMeshes.Box("Slab_" + i, new Vector3(3.1f, 0.22f, 2.1f)),
                    rock,
                    point,
                    Quaternion.Euler(0f, 18f + (i * 24f), 0f),
                    true,
                    false);
            }
        }

        static void BuildRuins(Transform ruins, Material ruin)
        {
            // West of the bonfire, inside the flat top. The old spot sat on the
            // plateau lip, so the walls hung over the drop.
            const float x = -5.2f;
            const float z = 3.2f;
            PlaceMesh(ruins, "Wall_A", ForgottenShoreMeshes.Box("Wall_A", new Vector3(3.4f, 1.8f, 0.45f)), ruin, ForgottenShoreLayout.Surface(x, z, 0f), Quaternion.Euler(0f, 18f, 0f), true, true);
            PlaceMesh(ruins, "Wall_B", ForgottenShoreMeshes.Box("Wall_B", new Vector3(2.2f, 1.1f, 0.4f)), ruin, ForgottenShoreLayout.Surface(x + 2.4f, z + 1.6f, 0f), Quaternion.Euler(0f, 70f, 0f), true, true);
            PlaceMesh(ruins, "Wall_C", ForgottenShoreMeshes.Box("Wall_C", new Vector3(1.4f, 0.7f, 0.5f)), ruin, ForgottenShoreLayout.Surface(x - 1.6f, z + 1.8f, 0f), Quaternion.Euler(0f, -20f, 0f), true, true);
        }

        static Transform BuildBonfire(Transform gameplay, Material stone, Material wood, Material flame)
        {
            Transform bonfire = CreateChild(gameplay, "Bonfire");
            bonfire.position = ForgottenShoreLayout.Surface(
                ForgottenShoreLayout.BonfireFlat.x,
                ForgottenShoreLayout.BonfireFlat.z,
                0f);
            PlaceMesh(bonfire, "StoneRing", ForgottenShoreMeshes.Cylinder("StoneRing", 1.15f, 1.25f, 0.35f, 10), stone, Vector3.zero, Quaternion.identity, true, false);
            PlaceMesh(bonfire, "Log_A", ForgottenShoreMeshes.Cylinder("Log_A", 0.12f, 0.12f, 1.5f, 6), wood, new Vector3(0f, 0.35f, 0f), Quaternion.Euler(0f, 20f, 80f), true, false);
            PlaceMesh(bonfire, "Log_B", ForgottenShoreMeshes.Cylinder("Log_B", 0.1f, 0.1f, 1.3f, 6), wood, new Vector3(0f, 0.48f, 0f), Quaternion.Euler(0f, 110f, 78f), true, false);
            PlaceMesh(bonfire, "Flame", ForgottenShoreMeshes.Cylinder("Flame", 0.28f, 0.02f, 0.9f, 6), flame, new Vector3(0f, 0.55f, 0f), Quaternion.identity, false, false);
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(bonfire, false);
            lightObject.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.22f);
            light.intensity = 2.4f;
            light.range = 7f;
            light.shadows = LightShadows.None;
            Transform interaction = CreateChild(bonfire, "InteractionPoint");
            interaction.localPosition = new Vector3(0f, 0.05f, 2.35f);
            interaction.localRotation = Quaternion.Euler(0f, 180f, 0f);
            interaction.gameObject.AddComponent<BonfireMarker>();
            return bonfire;
        }

        static void CreateLights(Transform lighting, Transform lantern)
        {
            var sunObject = new GameObject("DirectionalLight");
            sunObject.transform.SetParent(lighting, false);
            sunObject.transform.rotation = Quaternion.Euler(42f, 148f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.76f, 0.83f, 0.92f);
            sun.intensity = 0.95f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;

            var fillObject = new GameObject("EnvironmentLighting");
            fillObject.transform.SetParent(lighting, false);
            fillObject.transform.rotation = Quaternion.Euler(18f, -40f, 0f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.52f, 0.60f, 0.72f);
            fill.intensity = 0.18f;
            fill.shadows = LightShadows.None;

            if (lantern != null)
            {
                var beacon = new GameObject("LanternLight");
                beacon.transform.SetParent(lantern, false);
                beacon.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                Light beaconLight = beacon.AddComponent<Light>();
                beaconLight.type = LightType.Point;
                beaconLight.color = new Color(1f, 0.82f, 0.5f);
                beaconLight.intensity = 5.5f;
                beaconLight.range = 16f;
                beaconLight.shadows = LightShadows.None;
            }
        }

        static void CreateCamera(Transform cameraRoot, Transform playerSpawn, Vector3 lookPoint)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(cameraRoot, false);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 280f;
            camera.fieldOfView = 60f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            cameraObject.AddComponent<AudioListener>();
            Vector3 eye = playerSpawn.position + (Vector3.up * 1.55f) - (playerSpawn.forward * 4.2f);
            cameraObject.transform.position = eye;
            cameraObject.transform.rotation = Quaternion.LookRotation(lookPoint - eye, Vector3.up);
        }

        /// <summary>
        /// Opens the combat bowl in the baked cliff mesh. Vertices outside the bowl stay put,
        /// so the descent, the plateau, and the east spire keep the heights already in the asset.
        /// </summary>
        public static void OpenCombatBowl()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new System.InvalidOperationException("Open ForgottenShore_Blockout before opening the combat bowl.");
            }

            if (EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Open the combat bowl in edit mode.");
            }

            const string cliffPath = "Assets/_Project/Art/ForgottenShore/Meshes/CliffSurface.asset";
            Mesh cliff = AssetDatabase.LoadAssetAtPath<Mesh>(cliffPath);
            if (cliff == null)
            {
                throw new System.InvalidOperationException("Cliff surface mesh is missing.");
            }

            Vector3[] vertices = cliff.vertices;
            int moved = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                float weight = ForgottenShoreLayout.CombatBowlWeight(vertices[i].x, vertices[i].z);
                if (weight < 0.02f)
                {
                    continue;
                }

                float y = ForgottenShoreLayout.Height(vertices[i].x, vertices[i].z);
                if (Mathf.Abs(y - vertices[i].y) < 0.02f)
                {
                    continue;
                }

                vertices[i].y = y;
                moved++;
            }

            cliff.vertices = vertices;
            cliff.RecalculateNormals();
            cliff.RecalculateBounds();
            EditorUtility.SetDirty(cliff);

            const string ringPath = "Assets/_Project/Art/ForgottenShore/Meshes/ArenaRing.asset";
            Mesh ring = AssetDatabase.LoadAssetAtPath<Mesh>(ringPath);
            if (ring == null)
            {
                throw new System.InvalidOperationException("Arena ring mesh is missing.");
            }

            Mesh ringSource = ForgottenShoreMeshes.Cylinder("ArenaRing", 12f, 12f, 0.04f, 24);
            ring.Clear();
            ring.vertices = ringSource.vertices;
            ring.uv = ringSource.uv;
            ring.triangles = ringSource.triangles;
            ring.RecalculateNormals();
            ring.RecalculateBounds();
            EditorUtility.SetDirty(ring);
            Object.DestroyImmediate(ringSource);

            GameObject cliffObject = GameObject.Find("CliffSurface");
            if (cliffObject == null)
            {
                throw new System.InvalidOperationException("CliffSurface is not in the open scene.");
            }

            MeshCollider collider = cliffObject.GetComponent<MeshCollider>();
            if (collider == null)
            {
                throw new System.InvalidOperationException("CliffSurface has no mesh collider.");
            }

            collider.sharedMesh = null;
            collider.sharedMesh = cliff;

            SeatRock("Outcrop_4", PushOffTheFloor(new Vector3(18f, 0f, 28f)));
            SeatRock("Outcrop_6", PushOffTheFloor(new Vector3(38f, 0f, 30f)));
            SeatOnBowl("Outcrop_2");
            SeatOnBowl("Outcrop_5");
            SeatOnBowl("Slab_0");
            SeatOnBowl("Slab_1");
            SeatOnBowl("Slab_2");
            SeatOnBowl("Slab_East");

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Opened the combat bowl. Cliff vertices moved: " + moved + ".");
        }

        /// <summary>
        /// Raises the east skirt up to the spire belly and keeps the arena lip at the bowl floor.
        /// Vertices outside that patch are left as baked. Running it twice does not add geometry.
        /// </summary>
        public static void SeatEasternPlinth()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new System.InvalidOperationException("Open ForgottenShore_Blockout before seating the east plinth.");
            }

            if (EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Seat the east plinth in edit mode.");
            }

            const string cliffPath = "Assets/_Project/Art/ForgottenShore/Meshes/CliffSurface.asset";
            Mesh cliff = AssetDatabase.LoadAssetAtPath<Mesh>(cliffPath);
            if (cliff == null)
            {
                throw new System.InvalidOperationException("Cliff surface mesh is missing.");
            }

            Vector3[] vertices = cliff.vertices;
            int moved = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                float y = ForgottenShoreLayout.SeatEasternPlinth(vertices[i].x, vertices[i].z, vertices[i].y);
                if (Mathf.Abs(y - vertices[i].y) < 0.02f)
                {
                    continue;
                }

                vertices[i].y = y;
                moved++;
            }

            cliff.vertices = vertices;
            cliff.RecalculateNormals();
            cliff.RecalculateBounds();
            EditorUtility.SetDirty(cliff);

            GameObject cliffObject = GameObject.Find("CliffSurface");
            if (cliffObject == null)
            {
                throw new System.InvalidOperationException("CliffSurface is not in the open scene.");
            }

            MeshCollider collider = cliffObject.GetComponent<MeshCollider>();
            if (collider == null)
            {
                throw new System.InvalidOperationException("CliffSurface has no mesh collider.");
            }

            collider.sharedMesh = null;
            collider.sharedMesh = cliff;
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Seated the east plinth. Cliff vertices moved: " + moved + ".");
        }

        /// <summary>
        /// Rewrites the plateau exit so the path grade is walkable. Vertices whose height
        /// does not change, including the combat bowl and the eastern plinth, stay put.
        /// </summary>
        public static void EasePlateauApproach()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new System.InvalidOperationException("Open ForgottenShore_Blockout before easing the plateau approach.");
            }

            if (EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Ease the plateau approach in edit mode.");
            }

            int cliffMoved = ReseatHeights(MeshFolder + "/CliffSurface.asset", 0f, true);
            int ribbonMoved = ReseatHeights(MeshFolder + "/PathRibbon.asset", 0.045f, false);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Eased the plateau approach. Cliff vertices: " + cliffMoved + ", path vertices: " + ribbonMoved + ".");
        }

        /// <summary>
        /// Lays the gravel strip on the ground, moves the ruin walls off the plateau lip,
        /// and seats the lighthouse windows on the shaft. The combat bowl is not rebuilt.
        /// </summary>
        public static void TidyBlockoutDressing()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new System.InvalidOperationException("Open ForgottenShore_Blockout before tidying the blockout.");
            }

            if (EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Tidy the blockout in edit mode.");
            }

            ReplaceMesh(MeshFolder + "/PathRibbon.asset", ForgottenShoreMeshes.PathRibbon("PathRibbon", 1.7f, 0.03f));
            SeatRuinWalls();
            SeatLighthouseWindows();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Tidied the shore blockout.");
        }

        /// <summary>
        /// Cuts a level tread into the cliff along the path and lays the gravel on that tread.
        /// Vertices in the combat bowl are left alone.
        /// </summary>
        public static void LayPathCorridor()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                throw new System.InvalidOperationException("Open ForgottenShore_Blockout before laying the path.");
            }

            if (EditorApplication.isPlaying)
            {
                throw new System.InvalidOperationException("Lay the path in edit mode.");
            }

            const string cliffPath = MeshFolder + "/CliffSurface.asset";
            Mesh cliff = AssetDatabase.LoadAssetAtPath<Mesh>(cliffPath);
            if (cliff == null)
            {
                throw new System.InvalidOperationException("Cliff surface mesh is missing.");
            }

            Vector3[] vertices = cliff.vertices;
            int moved = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                float distance = ForgottenShoreLayout.DistanceToPath(vertices[i].x, vertices[i].z, out _);
                if (distance > 5.8f || ForgottenShoreLayout.CombatBowlWeight(vertices[i].x, vertices[i].z) > 0.12f)
                {
                    continue;
                }

                float y = ForgottenShoreLayout.Height(vertices[i].x, vertices[i].z);
                if (Mathf.Abs(y - vertices[i].y) < 0.02f)
                {
                    continue;
                }

                vertices[i].y = y;
                moved++;
            }

            cliff.vertices = vertices;
            cliff.RecalculateNormals();
            cliff.RecalculateBounds();
            EditorUtility.SetDirty(cliff);

            GameObject cliffObject = GameObject.Find("CliffSurface");
            if (cliffObject == null)
            {
                throw new System.InvalidOperationException("CliffSurface is not in the open scene.");
            }

            MeshCollider collider = cliffObject.GetComponent<MeshCollider>();
            if (collider == null)
            {
                throw new System.InvalidOperationException("CliffSurface has no mesh collider.");
            }

            collider.sharedMesh = null;
            collider.sharedMesh = cliff;
            ReplaceMesh(MeshFolder + "/PathRibbon.asset", ForgottenShoreMeshes.PathRibbon("PathRibbon", 1.55f, 0.04f));
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Laid the path corridor. Cliff vertices moved: " + moved + ".");
        }

        static void ReplaceMesh(string assetPath, Mesh source)
        {
            Mesh target = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (target == null)
            {
                throw new System.InvalidOperationException("Mesh is missing: " + assetPath);
            }

            target.Clear();
            target.vertices = source.vertices;
            target.uv = source.uv;
            target.triangles = source.triangles;
            target.RecalculateNormals();
            target.RecalculateBounds();
            EditorUtility.SetDirty(target);
            Object.DestroyImmediate(source);
        }

        static void SeatRuinWalls()
        {
            PlaceWall("Wall_A", -5.2f, 3.2f, 18f);
            PlaceWall("Wall_B", -2.8f, 4.8f, 70f);
            PlaceWall("Wall_C", -6.8f, 5.0f, -20f);
        }

        static void PlaceWall(string name, float x, float z, float yaw)
        {
            GameObject wall = GameObject.Find(name);
            if (wall == null)
            {
                throw new System.InvalidOperationException(name + " is missing from the shore scene.");
            }

            wall.transform.position = ForgottenShoreLayout.Surface(x, z, 0f);
            wall.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static void SeatLighthouseWindows()
        {
            GameObject lighthouse = GameObject.Find("Lighthouse");
            if (lighthouse == null)
            {
                throw new System.InvalidOperationException("Lighthouse is missing from the shore scene.");
            }

            int seated = 0;
            foreach (Transform child in lighthouse.transform)
            {
                if (!child.name.StartsWith("Window_"))
                {
                    continue;
                }

                Vector3 local = child.localPosition;
                Vector3 flat = new Vector3(local.x, 0f, local.z);
                if (flat.sqrMagnitude < 0.01f)
                {
                    continue;
                }

                float shaftT = Mathf.Clamp01((local.y - 1.6f) / 28f);
                float radius = Mathf.Lerp(3.3f, 2.35f, shaftT);
                flat = flat.normalized * radius;
                child.localPosition = new Vector3(flat.x, local.y, flat.z);
                seated++;
            }

            if (seated != 12)
            {
                throw new System.InvalidOperationException("Expected 12 lighthouse windows, found " + seated + ".");
            }
        }

        static int ReseatHeights(string assetPath, float lift, bool refreshCollider)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                throw new System.InvalidOperationException("Mesh is missing: " + assetPath);
            }

            Vector3[] vertices = mesh.vertices;
            int moved = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (ForgottenShoreLayout.CombatBowlWeight(vertices[i].x, vertices[i].z) > 0.02f)
                {
                    continue;
                }

                float y = ForgottenShoreLayout.Height(vertices[i].x, vertices[i].z) + lift;
                if (Mathf.Abs(y - vertices[i].y) < 0.02f)
                {
                    continue;
                }

                vertices[i].y = y;
                moved++;
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            if (!refreshCollider)
            {
                return moved;
            }

            GameObject cliffObject = GameObject.Find("CliffSurface");
            if (cliffObject == null)
            {
                throw new System.InvalidOperationException("CliffSurface is not in the open scene.");
            }

            MeshCollider collider = cliffObject.GetComponent<MeshCollider>();
            if (collider == null)
            {
                throw new System.InvalidOperationException("CliffSurface has no mesh collider.");
            }

            collider.sharedMesh = null;
            collider.sharedMesh = mesh;
            return moved;
        }

        static void SeatOnBowl(string name)
        {
            GameObject rock = GameObject.Find(name);
            if (rock == null)
            {
                return;
            }

            Vector3 position = rock.transform.position;
            if (ForgottenShoreLayout.CombatBowlWeight(position.x, position.z) < 0.05f)
            {
                return;
            }

            position.y = ForgottenShoreLayout.Height(position.x, position.z);
            rock.transform.position = position;
        }

        static void SeatRock(string name, Vector3 position)
        {
            GameObject rock = GameObject.Find(name);
            if (rock == null)
            {
                throw new System.InvalidOperationException(name + " is not in the open scene.");
            }

            rock.transform.position = position;
        }

        static Vector3 PushOffTheFloor(Vector3 current)
        {
            Vector3 center = ForgottenShoreLayout.CombatCenter;
            Vector3 away = new Vector3(current.x - center.x, 0f, current.z - center.z);
            if (away.sqrMagnitude < 0.01f)
            {
                away = Vector3.forward;
            }

            away.Normalize();
            for (int turn = 0; turn < 12; turn++)
            {
                int step = (turn + 1) / 2;
                float angle = step * 20f;
                if ((turn % 2) == 1)
                {
                    angle = -angle;
                }

                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * away;
                for (float radius = 17f; radius <= 21f; radius += 0.5f)
                {
                    float x = center.x + (direction.x * radius);
                    float z = center.z + (direction.z * radius);
                    if (x < -14f || x > 45f || z < -14f || z > 66f)
                    {
                        continue;
                    }

                    if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 4.8f)
                    {
                        continue;
                    }

                    if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.35f)
                    {
                        continue;
                    }

                    return new Vector3(x, ForgottenShoreLayout.Height(x, z), z);
                }
            }

            throw new System.InvalidOperationException("No clear seat for a rock pushed off the combat floor.");
        }

        public static void ReplaceCliffMesh()
        {
            const string assetPath = "Assets/_Project/Art/ForgottenShore/Meshes/CliffSurface.asset";
            Mesh source = ForgottenShoreMeshes.Heightfield("CliffSurface");
            Mesh target = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (target == null)
            {
                throw new System.InvalidOperationException("Cliff surface mesh is missing.");
            }

            target.Clear();
            target.vertices = source.vertices;
            target.uv = source.uv;
            target.triangles = source.triangles;
            target.RecalculateNormals();
            target.RecalculateBounds();
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssets();
            GameObject cliff = GameObject.Find("CliffSurface");
            if (cliff != null)
            {
                MeshCollider collider = cliff.GetComponent<MeshCollider>();
                if (collider != null)
                {
                    collider.sharedMesh = null;
                    collider.sharedMesh = target;
                }
            }

            Scene scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void EnsureFallZone()
        {
            if (GameObject.Find("FallZone") != null)
            {
                return;
            }

            GameObject gameplayObject = GameObject.Find("Gameplay");
            GameObject spawnObject = GameObject.Find("PlayerSpawn");
            if (gameplayObject == null || spawnObject == null)
            {
                throw new System.InvalidOperationException(
                    "Forgotten Shore is not open. Gameplay and PlayerSpawn are required.");
            }

            CreateFallZone(gameplayObject.transform, spawnObject.transform);
            Scene scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void CreateFallZone(Transform gameplay, Transform playerSpawn)
        {
            var zoneObject = new GameObject("FallZone");
            zoneObject.layer = 2;
            zoneObject.transform.SetParent(gameplay, false);
            zoneObject.transform.position = new Vector3(14f, -99.5f, 27f);
            BoxCollider box = zoneObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(360f, 201f, 360f);
            FallZone zone = zoneObject.AddComponent<FallZone>();
            zone.Bind(playerSpawn);
        }

        static Transform CreateSpawn(Transform parent, string name, Vector3 flat, float lift)
        {
            Transform spawn = CreateChild(parent, name);
            spawn.position = ForgottenShoreLayout.Surface(flat.x, flat.z, lift);
            return spawn;
        }

        static Transform CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        static void PlaceMesh(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Quaternion localRotation,
            bool collider,
            bool obstacle)
        {
            mesh.name = name;
            string assetPath = MeshFolder + "/" + name + ".asset";
            AssetDatabase.CreateAsset(mesh, assetPath);
            Mesh saved = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = saved;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            if (collider)
            {
                MeshCollider meshCollider = go.AddComponent<MeshCollider>();
                meshCollider.sharedMesh = saved;
                meshCollider.convex = false;
            }

            if (obstacle)
            {
                go.AddComponent<ShoreObstacle>();
            }
        }

        static Material SaveMaterial(string name, Color color, float smoothness, Color emission)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new System.InvalidOperationException("URP Lit shader was not found.");
            }

            var material = new Material(shader);
            material.name = name;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            if (emission.maxColorComponent > 0.01f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            string path = MaterialFolder + "/" + name + ".mat";
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path);
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
            {
                parent = parent.Replace('\\', '/');
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
