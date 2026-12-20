using System;
using System.IO;
using TheLastBeacon.Presentation.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Re-runnable visual build for the shore. It assigns the CC0 materials,
    /// keeps the lighthouse readable through the fog, and replaces the dressing
    /// rocks. Gameplay colliders, spawns, and the heightfield vertices stay put.
    /// </summary>
    public static class ForgottenShoreArtPass
    {
        const string ScenePath = "Assets/_Project/Scenes/Levels/ForgottenShore_Blockout.unity";
        const string ArtRoot = "Assets/_Project/Art/Environment/ForgottenShore";
        const string LibraryRoot = "Assets/_Project/Art/Textures/Environment/OnlineLibrary";
        const string BoulderFolder = ArtRoot + "/Rocks";

        const float PathHalfWidth = 2.8f;
        const float PathGap = 0.55f;
        const float CombatRadius = 15.5f;
        const float PlinthRadius = 2.7f;

        readonly struct DressingRock
        {
            public DressingRock(string name, float x, float z, float radius, int seed, float yaw)
            {
                Name = name;
                X = x;
                Z = z;
                Radius = radius;
                Seed = seed;
                Yaw = yaw;
            }

            public string Name { get; }

            public float X { get; }

            public float Z { get; }

            public float Radius { get; }

            public int Seed { get; }

            public float Yaw { get; }
        }

        static readonly DressingRock[] Boulders =
        {
            new DressingRock("Boulder_CliffWest", -13.5f, 36f, 1.55f, 3, 18f),
            new DressingRock("Boulder_CliffWestLow", -14.2f, 18f, 1.15f, 5, 40f),
            new DressingRock("Boulder_ShoreSouth", -11f, -8f, 1.35f, 7, 12f),
            new DressingRock("Boulder_ShoreSouthEast", 8f, -10f, 1.05f, 9, 70f),
            new DressingRock("Boulder_ShoreEast", 43.5f, 10f, 1.7f, 11, 25f),
            new DressingRock("Boulder_TowerEast", 9.2f, 53.5f, 1.05f, 17, 30f),
            new DressingRock("Boulder_TowerWest", -3.4f, 54.5f, 0.9f, 19, 80f),
            new DressingRock("Boulder_RuinWest", -13.2f, 4.4f, 0.85f, 23, 15f),
            new DressingRock("Boulder_RuinNorth", -4.6f, 10.4f, 0.7f, 29, 48f),
            new DressingRock("Boulder_PathUpper", -2.4f, 16.8f, 0.65f, 31, 22f),
            new DressingRock("Boulder_PathMid", 11.6f, 21.4f, 0.75f, 37, 64f)
        };

        [MenuItem("The Last Beacon/Build Forgotten Shore Visuals")]
        [MenuItem("The Last Beacon/Apply Forgotten Shore Art")]
        public static void Apply()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                throw new InvalidOperationException(
                    "Open ForgottenShore_Blockout before applying shore art.");
            }

            PrepareTexture(ArtRoot + "/Textures/RockBoulderDry/rock_boulder_dry_diff_2k.jpg", false, true);
            PrepareTexture(ArtRoot + "/Textures/RockBoulderDry/rock_boulder_dry_nor_gl_2k.jpg", true, false);
            PrepareTexture(ArtRoot + "/Textures/RockBoulderDry/rock_boulder_dry_rough_2k.jpg", false, false);
            PrepareTexture(ArtRoot + "/Textures/RockBoulderCracked/rock_boulder_cracked_diff_2k.jpg", false, true);
            PrepareTexture(ArtRoot + "/Textures/RockBoulderCracked/rock_boulder_cracked_nor_gl_2k.jpg", true, false);
            PrepareTexture(ArtRoot + "/Textures/RockBoulderCracked/rock_boulder_cracked_rough_2k.jpg", false, false);
            PrepareTexture(ArtRoot + "/Textures/DryRiverPebbles/dry_river_pebbles_diff_2k.jpg", false, true);
            PrepareTexture(ArtRoot + "/Textures/DryRiverPebbles/dry_river_pebbles_nor_gl_2k.jpg", true, false);
            PrepareTexture(ArtRoot + "/Textures/DryRiverPebbles/dry_river_pebbles_rough_2k.jpg", false, false);
            PrepareTexture(ArtRoot + "/Textures/Sky/snow_field_puresky_2k.hdr", false, false);
            PrepareTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_diff_2k.jpg", false, true);
            PrepareTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_nor_gl_2k.jpg", true, false);
            PrepareTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_rough_2k.jpg", false, false);
            PrepareTexture(LibraryRoot + "/Ruins/DryRiverbedRock/dry_riverbed_rock_diff_2k.jpg", false, true);
            PrepareTexture(LibraryRoot + "/Ruins/DryRiverbedRock/dry_riverbed_rock_nor_gl_2k.jpg", true, false);
            PrepareTexture(LibraryRoot + "/Ruins/DryRiverbedRock/dry_riverbed_rock_rough_2k.jpg", false, false);

            Material stone = SaveStone(
                "RockBoulderDry",
                "rock_boulder_dry",
                4.6f,
                new Color(0.40f, 0.39f, 0.37f, 1f));
            stone.SetFloat("_NormalScale", 1.6f);
            stone.SetTexture("_DetailMap", LoadTexture(ArtRoot + "/Textures/RockBoulderCracked/rock_boulder_cracked_diff_2k.jpg"));
            stone.SetFloat("_DetailStrength", 0.55f);
            stone.SetFloat("_PathBlend", 0f);
            stone.SetFloat("_CliffStrength", 0f);
            Material ground = SaveStone(
                "CliffVisual",
                "rock_boulder_dry",
                4.6f,
                new Color(0.40f, 0.39f, 0.37f, 1f));
            ground.SetFloat("_NormalScale", 1.6f);
            ground.SetTexture("_DetailMap", stone.GetTexture("_DetailMap"));
            ground.SetFloat("_DetailStrength", 0.55f);
            ground.SetFloat("_PathBlend", 1f);
            ground.SetFloat("_EdgeWidth", 0f);
            ground.SetTexture("_CliffMap", LoadTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_diff_2k.jpg"));
            ground.SetTexture("_CliffBump", LoadTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_nor_gl_2k.jpg"));
            ground.SetTexture("_CliffRough", LoadTexture(LibraryRoot + "/Cliffs/DarkRock/dark_rock_rough_2k.jpg"));
            ground.SetColor("_CliffColor", new Color(0.82f, 0.80f, 0.78f, 1f));
            ground.SetFloat("_CliffTileMetres", 3.2f);
            ground.SetFloat("_CliffStrength", 1f);
            GroundVariation(ground);
            Material ruins = SaveStone(
                "RuinedBlocks",
                "dry_riverbed_rock",
                2f,
                new Color(0.78f, 0.74f, 0.70f, 1f));
            ruins.SetFloat("_NormalScale", 1.2f);
            ruins.SetFloat("_CliffStrength", 0f);
            Material cracked = SaveStone(
                "RockBoulderCracked",
                "rock_boulder_cracked",
                3.4f,
                new Color(0.32f, 0.28f, 0.25f, 1f));
            cracked.SetFloat("_NormalScale", 1.6f);
            cracked.SetFloat("_CliffStrength", 0f);
            Material pebbles = SaveStone(
                "DryRiverPebbles",
                "dry_river_pebbles",
                1.35f,
                new Color(0.56f, 0.54f, 0.50f, 1f));
            Material path = SaveStone(
                "PathPebbles",
                "dry_river_pebbles",
                1.05f,
                new Color(0.46f, 0.44f, 0.40f, 1f));
            path.SetFloat("_NormalScale", 1.2f);
            path.SetTexture("_DetailMap", LoadTexture(ArtRoot + "/Textures/RockBoulderDry/rock_boulder_dry_diff_2k.jpg"));
            path.SetFloat("_DetailStrength", 0f);
            path.SetFloat("_EdgeWidth", 0.45f);
            path.SetFloat("_EdgeTileMetres", 4.6f);
            path.SetColor("_EdgeTint", new Color(0.40f, 0.39f, 0.37f, 1f));
            Material sky = SaveSky();

            int assigned = 0;
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.scene.path != ScenePath)
                {
                    continue;
                }

                Material next = MaterialFor(renderers[i].gameObject.name, stone, cracked, pebbles, path, ground, ruins);
                if (next == null)
                {
                    continue;
                }

                renderers[i].sharedMaterial = next;
                assigned++;
            }

            TuneAtmosphere(sky);
            TuneLights();
            TuneGrade();
            PolishLighthouse();
            int boulders = RebuildDressing(stone, cracked);
            int shells = ReshapeRoundRocks();
            ClearCliffRidges();
            RebuildPathGrit(stone, cracked);
            RebuildWater();
            RebuildVisualGround(ground);
            HideCoarseSkin();
            DressLighthouse(cracked);
            ForgottenShoreBeaconApproach.Dress();
            int horizon = DressHorizon();
            ForgottenShoreCamp.Dress();
            ForgottenShoreRocks.Dress();
            ForgottenShoreTrail.Dress();
            HideRenderer("ArenaRing");
            ForgottenShoreCollision.Apply();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log(
                "Forgotten Shore visuals assigned "
                + assigned
                + " renderers, "
                + boulders
                + " dressing boulders, "
                + shells
                + " rock shells, and the sea. "
                + horizon
                + " horizon pieces, visual only. The walk mesh stays the collider. One grade volume, water has no collider.");
        }

        static Material MaterialFor(
            string name,
            Material stone,
            Material cracked,
            Material pebbles,
            Material path,
            Material ground,
            Material ruins)
        {
            if (name == "Shaft" || name == "Gallery" || name == "Roof")
            {
                return cracked;
            }

            if (name == "PathRibbon")
            {
                return path;
            }

            if (name == "ArenaRing")
            {
                return pebbles;
            }

            if (name.StartsWith("Wall_", StringComparison.Ordinal) || name.StartsWith("Slab_", StringComparison.Ordinal))
            {
                return ruins;
            }

            if (name.StartsWith("Spire_", StringComparison.Ordinal) || name.StartsWith("Outcrop_", StringComparison.Ordinal))
            {
                return (NameHash(name) & 1) == 0 ? cracked : stone;
            }

            if (name == "CliffVisual")
            {
                return ground;
            }

            if (name == "CliffSurface" || name == "Plinth" || name == "StoneRing")
            {
                return stone;
            }

            return null;
        }

        static int NameHash(string name)
        {
            int hash = 17;
            for (int i = 0; i < name.Length; i++)
            {
                hash = (hash * 31) + name[i];
            }

            return hash;
        }

        /// <summary>
        /// The shaft is a vertical face about 60 m from the spawn, so fog and sky
        /// ambient lift a pale tint into the cloud colour. A warmer, darker stone
        /// keeps an old-masonry read, and the lantern stays the warm mark.
        /// </summary>
        static void PolishLighthouse()
        {
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name != "Beacon" || renderers[i].sharedMaterial == null)
                {
                    continue;
                }

                Material lantern = renderers[i].sharedMaterial;
                if (!lantern.HasProperty("_EmissionColor"))
                {
                    continue;
                }

                lantern.EnableKeyword("_EMISSION");
                lantern.SetColor("_EmissionColor", new Color(2.4f, 1.2f, 0.42f));
                lantern.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(lantern);
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Material window = renderers[i].sharedMaterial;
                if (window == null || window.name != "Window" || !window.HasProperty("_EmissionColor"))
                {
                    continue;
                }

                window.EnableKeyword("_EMISSION");
                window.SetColor("_EmissionColor", new Color(1.15f, 0.42f, 0.14f));
                window.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                EditorUtility.SetDirty(window);
                break;
            }

            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].gameObject.name != "LanternLight")
                {
                    continue;
                }

                lights[i].color = new Color(1f, 0.78f, 0.46f);
                lights[i].intensity = 5.5f;
                lights[i].range = 16f;
                lights[i].shadows = LightShadows.None;
            }
        }

        /// <summary>
        /// Dusk without the full art pass: sky, fog, ambient, lights, grade, and
        /// the lit lighthouse. Geometry and gameplay objects are not touched.
        /// </summary>
        public static void DressDusk()
        {
            TuneAtmosphere(SaveSky());
            TuneLights();
            TuneGrade();
            PolishLighthouse();
            DressBeam();
            AssetDatabase.SaveAssets();
        }

        static void TuneAtmosphere(Material sky)
        {
            ShoreAtmosphere atmosphere = UnityEngine.Object.FindAnyObjectByType<ShoreAtmosphere>();
            if (atmosphere == null)
            {
                throw new InvalidOperationException("ShoreAtmosphere is missing from the shore scene.");
            }

            SerializedObject serialized = new SerializedObject(atmosphere);
            serialized.FindProperty("_skybox").objectReferenceValue = sky;
            serialized.FindProperty("_fogColor").colorValue = new Color(0.34f, 0.36f, 0.42f, 1f);
            serialized.FindProperty("_fogDensity").floatValue = 0.0042f;
            serialized.FindProperty("_skyColor").colorValue = new Color(0.42f, 0.47f, 0.58f, 1f);
            serialized.FindProperty("_equatorColor").colorValue = new Color(0.32f, 0.31f, 0.34f, 1f);
            serialized.FindProperty("_groundColor").colorValue = new Color(0.06f, 0.06f, 0.06f, 1f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            atmosphere.Apply();
        }

        /// <summary>
        /// Retunes the lights the blockout already created. It does not add any.
        /// The sun stays soft and low. The fill keeps shadows from going black.
        /// The bonfire is the warm pool on the plateau. The lantern is local.
        /// </summary>
        static void TuneLights()
        {
            Light sun = RequireLight("DirectionalLight");
            sun.type = LightType.Directional;
            sun.useColorTemperature = true;
            sun.colorTemperature = 3300f;
            sun.color = new Color(1f, 0.9f, 0.8f);
            sun.intensity = 0.8f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(11f, 148f, 0f);

            Light fill = RequireLight("EnvironmentLighting");
            fill.type = LightType.Directional;
            fill.color = new Color(0.42f, 0.5f, 0.68f);
            fill.intensity = 0.46f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(14f, -32f, 0f);

            GameObject bonfire = GameObject.Find("Bonfire");
            if (bonfire == null)
            {
                throw new InvalidOperationException("Bonfire is missing from the shore scene.");
            }

            Transform flame = bonfire.transform.Find("Light");
            if (flame == null)
            {
                throw new InvalidOperationException("Bonfire light is missing.");
            }

            Light warm = flame.GetComponent<Light>();
            if (warm == null)
            {
                throw new InvalidOperationException("Bonfire light component is missing.");
            }

            warm.type = LightType.Point;
            warm.color = new Color(1f, 0.48f, 0.18f);
            warm.intensity = 9f;
            warm.range = 13f;
            warm.shadows = LightShadows.None;
        }

        static Light RequireLight(string name)
        {
            GameObject lightObject = GameObject.Find(name);
            if (lightObject == null)
            {
                throw new InvalidOperationException(name + " is missing from the shore scene.");
            }

            Light light = lightObject.GetComponent<Light>();
            if (light == null)
            {
                throw new InvalidOperationException(name + " has no Light.");
            }

            return light;
        }

        /// <summary>
        /// One global volume under Lighting/Grade. A second run reuses it and
        /// writes the same profile. No bloom and no extra lights.
        /// </summary>
        static void TuneGrade()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform lighting = shore.transform.Find("Lighting");
            if (lighting == null)
            {
                throw new InvalidOperationException("Lighting root is missing.");
            }

            Transform kept = null;
            for (int i = lighting.childCount - 1; i >= 0; i--)
            {
                Transform child = lighting.GetChild(i);
                if (child.name != "Grade")
                {
                    continue;
                }

                if (kept == null)
                {
                    kept = child;
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            if (kept == null)
            {
                var created = new GameObject("Grade");
                created.transform.SetParent(lighting, false);
                kept = created.transform;
            }

            Volume[] volumes = kept.GetComponents<Volume>();
            Volume volume = volumes.Length > 0 ? volumes[0] : kept.gameObject.AddComponent<Volume>();
            for (int i = 1; i < volumes.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(volumes[i]);
            }

            volume.isGlobal = true;
            volume.priority = 1f;
            volume.weight = 1f;
            volume.blendDistance = 0f;
            volume.sharedProfile = SaveGrade();
        }

        static VolumeProfile SaveGrade()
        {
            EnsureFolder(ArtRoot + "/Volumes");
            string path = ArtRoot + "/Volumes/ShoreGrade.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            ColorAdjustments color = Component<ColorAdjustments>(profile);
            color.postExposure.Override(0.1f);
            color.contrast.Override(18f);
            color.colorFilter.Override(new Color(0.98f, 0.98f, 1f, 1f));
            color.hueShift.Override(0f);
            color.saturation.Override(-6f);

            WhiteBalance balance = Component<WhiteBalance>(profile);
            balance.temperature.Override(-4f);
            balance.tint.Override(-1f);

            Tonemapping tone = Component<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);

            Vignette vignette = Component<Vignette>(profile);
            vignette.color.Override(Color.black);
            vignette.intensity.Override(0.12f);
            vignette.smoothness.Override(0.42f);
            vignette.rounded.Override(false);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static T Component<T>(VolumeProfile profile) where T : VolumeComponent
        {
            profile.components.RemoveAll(c => c == null);
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(true);
            }

            if (!AssetDatabase.Contains(component))
            {
                component.name = typeof(T).Name;
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        static void RebuildWater()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform water = shore.transform.Find("Water");
            if (water == null)
            {
                var created = new GameObject("Water");
                created.transform.SetParent(shore.transform, false);
                water = created.transform;
            }

            water.localPosition = new Vector3(14f, 0f, 27f);
            water.localRotation = Quaternion.identity;
            water.localScale = Vector3.one;

            Collider[] colliders = water.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }

            EnsureFolder(ArtRoot + "/Water");
            Mesh saved = SaveMesh(ArtRoot + "/Water/SeaSurface.asset", BuildWaterMesh());
            MeshFilter filter = water.GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = water.gameObject.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = saved;
            MeshRenderer renderer = water.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = water.gameObject.AddComponent<MeshRenderer>();
            }

            renderer.sharedMaterial = SaveWater();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            if (water.GetComponent<ShoreWater>() == null)
            {
                water.gameObject.AddComponent<ShoreWater>();
            }

            GameObject sea = GameObject.Find("Sea");
            if (sea != null)
            {
                MeshRenderer seaRenderer = sea.GetComponent<MeshRenderer>();
                if (seaRenderer != null)
                {
                    seaRenderer.enabled = false;
                }
            }
        }

        static Mesh BuildWaterMesh()
        {
            // Three samples per old cell for the shorter cross-swell, still within UInt16.
            const int cells = 192;
            const float half = 170f;
            const float level = -1.15f;
            int side = cells + 1;
            var vertices = new Vector3[side * side];
            var uvs = new Vector2[vertices.Length];
            for (int z = 0; z < side; z++)
            {
                float v = z / (float)cells;
                for (int x = 0; x < side; x++)
                {
                    float u = x / (float)cells;
                    int index = (z * side) + x;
                    vertices[index] = new Vector3(Mathf.Lerp(-half, half, u), level, Mathf.Lerp(-half, half, v));
                    uvs[index] = new Vector2(u, v);
                }
            }

            var triangles = new int[cells * cells * 6];
            int t = 0;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    int i = (z * side) + x;
                    triangles[t++] = i;
                    triangles[t++] = i + side;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + side;
                    triangles[t++] = i + side + 1;
                }
            }

            var mesh = new Mesh();
            mesh.name = "SeaSurface";
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material SaveWater()
        {
            Shader shader = Shader.Find("TheLastBeacon/ShoreWater");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader TheLastBeacon/ShoreWater was not found.");
            }

            string path = ArtRoot + "/Materials/ShoreWater.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "ShoreWater";
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_DeepColor", new Color(0.020f, 0.040f, 0.050f, 1f));
            material.SetColor("_ShallowColor", new Color(0.055f, 0.078f, 0.086f, 1f));
            material.SetColor("_FoamColor", new Color(0.62f, 0.66f, 0.68f, 1f));
            material.SetColor("_ReflectColor", new Color(0.46f, 0.52f, 0.58f, 1f));
            material.SetVector("_WaveA", new Vector4(0.32f, 0.20f, 0.45f, 0f));
            material.SetVector("_WaveB", new Vector4(0.16f, 0.46f, 0.32f, 0f));
            material.SetVector("_WaveDirA", new Vector4(0.92f, 0.28f, 0f, 0f));
            material.SetVector("_WaveDirB", new Vector4(-0.22f, 0.88f, 0f, 0f));
            material.SetFloat("_Smoothness", 0.62f);
            material.SetFloat("_Specular", 0.35f);
            material.SetFloat("_FoamDistance", 4.5f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void RebuildVisualGround(Material ground)
        {
            GameObject cliff = GameObject.Find("CliffSurface");
            if (cliff == null)
            {
                throw new InvalidOperationException("CliffSurface is missing.");
            }

            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform parent = cliff.transform.parent != null ? cliff.transform.parent : shore.transform;
            Transform existing = parent.Find("CliffVisual");
            GameObject visual;
            if (existing == null)
            {
                visual = new GameObject("CliffVisual");
                visual.transform.SetParent(parent, false);
            }
            else
            {
                visual = existing.gameObject;
            }

            visual.transform.localPosition = cliff.transform.localPosition;
            visual.transform.localRotation = cliff.transform.localRotation;
            visual.transform.localScale = cliff.transform.localScale;
            Collider[] colliders = visual.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }

            string folder = ArtRoot + "/Shells";
            EnsureFolder(folder);
            Mesh source = ForgottenShoreMeshes.VisualGround("CliffVisual", 0.4f);
            MeshFilter filter = visual.GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = visual.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = SaveMesh(folder + "/CliffVisual.asset", source);
            MeshRenderer renderer = visual.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = visual.AddComponent<MeshRenderer>();
            }

            renderer.sharedMaterial = ground;
            renderer.enabled = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        static void DressLighthouse(Material stone)
        {
            GameObject lighthouse = GameObject.Find("Lighthouse");
            if (lighthouse == null)
            {
                throw new InvalidOperationException("Lighthouse is missing.");
            }

            Material glass = null;
            MeshRenderer[] renderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name.StartsWith("Window_", StringComparison.Ordinal)
                    && renderers[i].sharedMaterial != null)
                {
                    glass = renderers[i].sharedMaterial;
                    break;
                }
            }

            if (glass == null)
            {
                throw new InvalidOperationException("Lighthouse window material is missing.");
            }

            string folder = ArtRoot + "/Shells";
            EnsureFolder(folder);
            PlaceLighthousePart(lighthouse.transform, "BeaconMasonry", ForgottenShoreMeshes.BeaconMasonry("BeaconMasonry"), TowerStone(), folder);
            PlaceLighthousePart(lighthouse.transform, "BeaconGlass", ForgottenShoreMeshes.BeaconGlass("BeaconGlass"), glass, folder);
            HideRenderer("Shaft");
            HideRenderer("Gallery");
            HideRenderer("Cage");
            HideRenderer("Roof");
            HideRenderer("Plinth");
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name.StartsWith("Window_", StringComparison.Ordinal))
                {
                    renderers[i].enabled = false;
                }
            }
        }

        public static void DressSky()
        {
            PrepareTexture(ArtRoot + "/Textures/Sky/snow_field_puresky_2k.hdr", false, false);
            SaveSky();
            AssetDatabase.SaveAssets();
        }

        public static void DressGround()
        {
            Material ground = AssetDatabase.LoadAssetAtPath<Material>(ArtRoot + "/Materials/CliffVisual.mat");
            if (ground == null)
            {
                throw new InvalidOperationException("CliffVisual material is missing.");
            }

            GroundVariation(ground);
            EditorUtility.SetDirty(ground);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Two opposed light cones in the lantern room, turned by BeaconSweep in play.
        /// No collider and no Light: it only adds glow, so nothing in combat reads it.
        /// </summary>
        public static void DressBeam()
        {
            GameObject lighthouse = GameObject.Find("Lighthouse");
            if (lighthouse == null)
            {
                throw new InvalidOperationException("Lighthouse is missing.");
            }

            Transform lamp = lighthouse.transform.Find("Lantern/LanternLight");
            if (lamp == null)
            {
                throw new InvalidOperationException("LanternLight is missing.");
            }

            Shader shader = Shader.Find("TheLastBeacon/BeaconBeam");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader TheLastBeacon/BeaconBeam was not found.");
            }

            string path = ArtRoot + "/Materials/BeaconBeam.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.name = "BeaconBeam";
            material.SetColor("_Color", new Color(1f, 0.82f, 0.55f, 1f));
            material.SetFloat("_Intensity", 0.36f);
            material.SetFloat("_EdgeSoftness", 1.6f);
            EditorUtility.SetDirty(material);

            string folder = ArtRoot + "/Shells";
            EnsureFolder(folder);
            Mesh cone = SaveMesh(folder + "/BeaconBeam.asset", BeamCone(55f, 0.45f, 6f, 28));

            Transform pivot = lighthouse.transform.Find("BeamPivot");
            if (pivot == null)
            {
                pivot = new GameObject("BeamPivot").transform;
                pivot.SetParent(lighthouse.transform, false);
            }

            pivot.position = lamp.position;
            pivot.rotation = Quaternion.identity;
            if (pivot.GetComponent<BeaconSweep>() == null)
            {
                pivot.gameObject.AddComponent<BeaconSweep>();
            }

            for (int side = 0; side < 2; side++)
            {
                string name = "Beam_" + side;
                Transform beam = pivot.Find(name);
                if (beam == null)
                {
                    beam = new GameObject(name).transform;
                    beam.SetParent(pivot, false);
                }

                beam.localPosition = Vector3.zero;
                beam.localRotation = Quaternion.Euler(3f, side * 180f, 0f);
                MeshFilter filter = beam.GetComponent<MeshFilter>();
                if (filter == null)
                {
                    filter = beam.gameObject.AddComponent<MeshFilter>();
                }

                filter.sharedMesh = cone;
                MeshRenderer renderer = beam.GetComponent<MeshRenderer>();
                if (renderer == null)
                {
                    renderer = beam.gameObject.AddComponent<MeshRenderer>();
                }

                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }

            AssetDatabase.SaveAssets();
        }

        static Mesh BeamCone(float length, float startRadius, float endRadius, int sides)
        {
            const int rings = 8;
            var vertices = new Vector3[(rings + 1) * (sides + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            float slope = (endRadius - startRadius) / length;
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float radius = Mathf.Lerp(startRadius, endRadius, t);
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s / (float)sides * Mathf.PI * 2f;
                    Vector3 round = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    int index = (r * (sides + 1)) + s;
                    vertices[index] = (round * radius) + new Vector3(0f, 0f, t * length);
                    normals[index] = new Vector3(round.x, round.y, -slope).normalized;
                    uvs[index] = new Vector2(s / (float)sides, t);
                }
            }

            var triangles = new int[rings * sides * 6];
            int k = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = (r * (sides + 1)) + s;
                    int b = a + sides + 1;
                    triangles[k++] = a;
                    triangles[k++] = b;
                    triangles[k++] = a + 1;
                    triangles[k++] = a + 1;
                    triangles[k++] = b;
                    triangles[k++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "BeaconBeam" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        static void GroundVariation(Material ground)
        {
            ground.SetFloat("_GroundVariation", 1f);
            ground.SetColor("_HighTint", new Color(1.08f, 0.98f, 0.86f, 1f));
            ground.SetColor("_LowTint", new Color(0.86f, 0.86f, 0.88f, 1f));
            ground.SetColor("_MossTint", new Color(0.62f, 0.70f, 0.46f, 1f));
            ground.SetColor("_WetTint", new Color(0.42f, 0.42f, 0.44f, 1f));
        }

        public static void DressTower()
        {
            GameObject lighthouse = GameObject.Find("Lighthouse");
            if (lighthouse == null)
            {
                throw new InvalidOperationException("Lighthouse is missing.");
            }

            Transform masonry = lighthouse.transform.Find("BeaconMasonry");
            if (masonry == null)
            {
                throw new InvalidOperationException("Beacon masonry is missing.");
            }

            MeshRenderer renderer = masonry.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                throw new InvalidOperationException("Beacon masonry has no renderer.");
            }

            renderer.sharedMaterial = TowerStone();
            EditorUtility.SetDirty(renderer);
        }

        static Material TowerStone()
        {
            Shader shader = Shader.Find("TheLastBeacon/TowerStone");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader TheLastBeacon/TowerStone was not found.");
            }

            string path = ArtRoot + "/Materials/TowerStone.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "TowerStone" };
                AssetDatabase.CreateAsset(material, path);
            }

            string rock = LibraryRoot + "/Cliffs/DarkRock/dark_rock_";
            material.shader = shader;
            material.SetTexture("_BaseMap", LoadTexture(rock + "diff_2k.jpg"));
            material.SetTexture("_BumpMap", LoadTexture(rock + "nor_gl_2k.jpg"));
            material.SetTexture("_RoughMap", LoadTexture(rock + "rough_2k.jpg"));
            material.SetTexture("_OcclusionMap", LoadTexture(rock + "ao_2k.jpg"));
            material.SetColor("_BaseColor", new Color(1.05f, 1.0f, 0.94f, 1f));
            material.SetColor("_Grime", new Color(0.42f, 0.38f, 0.34f, 1f));
            material.SetFloat("_TileMetres", 2.6f);
            material.SetFloat("_NormalScale", 1.15f);
            material.SetFloat("_GrimeHeight", 9f);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static int DressHorizon()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            EnsureFolder(ArtRoot + "/Wilds/Distant");
            Transform horizon = ClearGroup(shore.transform, "Horizon");
            Vector3[] peaks =
            {
                new Vector3(-72f, -8f, 16f),
                new Vector3(-54f, -6f, 74f),
                new Vector3(4f, -8f, -70f),
                new Vector3(-28f, -4f, -60f)
            };
            float[] peakHeight = { 28f, 22f, 26f, 18f };
            float[] peakRadius = { 32f, 28f, 30f, 24f };
            int count = 0;
            for (int i = 0; i < peaks.Length; i++)
            {
                float radius = peakRadius[i];
                float height = peakHeight[i];
                count += PlaceHorizonRock(horizon, "Headland_" + i, "namaqualand_boulder_02", peaks[i], 20f * i, radius * 1.35f, height);
                count += PlaceHorizonRock(horizon, "Crag_" + i + "A", "boulder_01", peaks[i] + new Vector3(radius * 0.42f, 0f, radius * 0.18f), 40f + (25f * i), radius * 0.72f, height * 0.78f);
                count += PlaceHorizonRock(horizon, "Crag_" + i + "B", "boulder_01", peaks[i] + new Vector3(-radius * 0.38f, 0f, radius * 0.22f), 110f + (15f * i), radius * 0.62f, height * 0.7f);
                count += PlaceHorizonRock(horizon, "Spur_" + i, "rock_09", peaks[i] + new Vector3(radius * 0.12f, 0f, -radius * 0.36f), 200f + (20f * i), radius * 0.48f, height * 0.55f);
            }

            return count;
        }

        static int PlaceHorizonRock(Transform parent, string name, string asset, Vector3 anchor, float yaw, float width, float height)
        {
            string path = ArtRoot + "/Rocks/Scanned/" + asset + "/" + asset + "_1k.gltf";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                throw new InvalidOperationException("Horizon rock is missing: " + path);
            }

            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            copy.name = name;
            copy.transform.position = anchor;
            copy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            copy.transform.localScale = Vector3.one;
            Collider[] colliders = copy.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }

            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Vector3 size = renderers[i].bounds.size;
                float wide = Mathf.Max(size.x, size.z);
                if (wide > 0.2f && size.y < wide * 0.08f)
                {
                    renderers[i].enabled = false;
                }

                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }

            if (!TryRendererBounds(copy, out Bounds bounds))
            {
                UnityEngine.Object.DestroyImmediate(copy);
                return 0;
            }

            float span = Mathf.Max(bounds.size.x, bounds.size.z);
            float uniform = width / Mathf.Max(0.001f, span);
            float vertical = Mathf.Clamp(height / Mathf.Max(0.001f, bounds.size.y * uniform), 0.85f, 2.2f);
            copy.transform.localScale = new Vector3(uniform, uniform * vertical, uniform);
            if (!TryRendererBounds(copy, out bounds))
            {
                UnityEngine.Object.DestroyImmediate(copy);
                return 0;
            }

            copy.transform.position += new Vector3(anchor.x - bounds.center.x, anchor.y - bounds.min.y, anchor.z - bounds.center.z);
            TintDistant(copy, asset);
            return 1;
        }

        static void TintDistant(GameObject copy, string asset)
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    if (slots[slot] == null)
                    {
                        continue;
                    }

                    slots[slot] = DistantMaterial(asset, slot, slots[slot]);
                }

                renderers[i].sharedMaterials = slots;
            }
        }

        static Material DistantMaterial(string asset, int slot, Material source)
        {
            string path = ArtRoot + "/Wilds/Distant/" + asset + "_" + slot + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source) { name = asset + "_" + slot };
                AssetDatabase.CreateAsset(material, path);
            }

            material.CopyPropertiesFromMaterial(source);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", new Color(0.34f, 0.38f, 0.42f, 1f));
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.06f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static bool TryRendererBounds(GameObject copy, out Bounds bounds)
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
            bounds = new Bounds();
            bool any = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i].enabled)
                {
                    continue;
                }

                if (!any)
                {
                    bounds = renderers[i].bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }

            return any;
        }

        static bool WildClear(float x, float z, float minHeight)
        {
            if (ForgottenShoreLayout.Height(x, z) < minHeight)
            {
                return false;
            }

            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 6.8f)
            {
                return false;
            }

            if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.04f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < 8f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < 6f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z) < 14f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z) < 14f)
            {
                return false;
            }

            return true;
        }

        static float HashStep(int salt)
        {
            int n = (salt * 1103515245) + 12345;
            n = (n << 13) ^ n;
            int positive = (n * ((n * n * 15731) + 789221) + 1376312589) & 0x7fffffff;
            return positive / 2147483648f;
        }

        static Transform ClearGroup(Transform shore, string name)
        {
            Transform group = shore.Find(name);
            if (group == null)
            {
                var created = new GameObject(name);
                created.transform.SetParent(shore, false);
                group = created.transform;
            }

            for (int i = group.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(group.GetChild(i).gameObject);
            }

            return group;
        }

        static Material SaveLit(string materialName, Color color, float smoothness, bool twoSided)
        {
            string folder = ArtRoot + "/Materials";
            EnsureFolder(folder);
            string path = folder + "/" + materialName + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader was not found.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Cull", twoSided ? 0f : 2f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PlaceVisual(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            bool castShadows)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.position = position;
            part.transform.rotation = rotation;
            part.transform.localScale = scale;
            MeshFilter filter = part.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = castShadows;
        }

        static void PlaceLighthousePart(Transform parent, string name, Mesh source, Material material, string folder)
        {
            Transform existing = parent.Find(name);
            GameObject part = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null)
            {
                part.transform.SetParent(parent, false);
            }

            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one;
            Collider[] colliders = part.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(colliders[i]);
            }

            MeshFilter filter = part.GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = part.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = SaveMesh(folder + "/" + name + ".asset", source);
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = part.AddComponent<MeshRenderer>();
            }

            renderer.sharedMaterial = material;
            renderer.enabled = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        static void HideCoarseSkin()
        {
            HideRenderer("CliffSurface");
            HideRenderer("PathRibbon");
        }

        static void HideRenderer(string name)
        {
            GameObject target = GameObject.Find(name);
            if (target == null)
            {
                return;
            }

            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        static int RebuildDressing(Material stone, Material cracked)
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform dressing = shore.transform.Find("Dressing");
            if (dressing == null)
            {
                var created = new GameObject("Dressing");
                created.transform.SetParent(shore.transform, false);
                dressing = created.transform;
            }

            if (dressing.parent != shore.transform)
            {
                throw new InvalidOperationException("Dressing must stay beside Environment, not under it.");
            }

            for (int i = dressing.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(dressing.GetChild(i).gameObject);
            }

            EnsureFolder(BoulderFolder);
            for (int i = 0; i < Boulders.Length; i++)
            {
                Material material = (Boulders[i].Seed % 2) == 0 ? stone : cracked;
                PlaceBoulder(dressing, Boulders[i], material);
            }

            RemoveRetiredMeshes();
            return Boulders.Length;
        }

        static void RebuildPathGrit(Material stone, Material cracked)
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform grit = shore.transform.Find("PathGrit");
            if (grit == null)
            {
                var created = new GameObject("PathGrit");
                created.transform.SetParent(shore.transform, false);
                grit = created.transform;
            }

            for (int i = grit.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(grit.GetChild(i).gameObject);
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(BoulderFolder + "/Boulder_CliffWest.asset");
            if (mesh == null)
            {
                throw new InvalidOperationException("Path grit needs the west cliff boulder mesh.");
            }

            Vector3 bonfire = ForgottenShoreLayout.BonfireFlat;
            Vector3 player = ForgottenShoreLayout.PlayerFlat;
            int index = 0;
            for (int segment = 0; segment < ForgottenShoreLayout.Path.Length - 1; segment++)
            {
                Vector3 a = ForgottenShoreLayout.Path[segment];
                Vector3 b = ForgottenShoreLayout.Path[segment + 1];
                Vector3 flat = b - a;
                flat.y = 0f;
                float length = flat.magnitude;
                if (length < 1f)
                {
                    continue;
                }

                Vector3 tangent = flat / length;
                Vector3 side = Vector3.Cross(Vector3.up, tangent);
                for (float distance = 2.2f; distance < length - 1.2f; distance += 3.6f)
                {
                    float t = distance / length;
                    Vector3 center = Vector3.Lerp(a, b, t);
                    for (int hand = -1; hand <= 1; hand += 2)
                    {
                        float offset = 2.05f + (((index + hand) & 1) * 0.28f);
                        float x = center.x + (side.x * hand * offset);
                        float z = center.z + (side.z * hand * offset);
                        if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.18f)
                        {
                            continue;
                        }

                        if (Distance(x, z, bonfire.x, bonfire.z) < 4.2f || Distance(x, z, player.x, player.z) < 3.2f)
                        {
                            continue;
                        }

                        var chip = new GameObject("PathChip_" + index);
                        chip.transform.SetParent(grit, false);
                        chip.transform.position = ForgottenShoreLayout.Surface(x, z, 0.02f);
                        chip.transform.rotation = Quaternion.Euler(0f, (index * 47f) % 360f, 0f);
                        float scale = 0.16f + ((index % 3) * 0.05f);
                        chip.transform.localScale = new Vector3(scale, scale * 0.72f, scale);
                        MeshFilter filter = chip.AddComponent<MeshFilter>();
                        filter.sharedMesh = mesh;
                        MeshRenderer renderer = chip.AddComponent<MeshRenderer>();
                        renderer.sharedMaterial = (index % 2) == 0 ? stone : cracked;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        renderer.receiveShadows = true;
                        index++;
                    }
                }
            }
        }

        /// <summary>
        /// Replaces the visible sphere with a faceted mass of about the same size.
        /// The mesh collider keeps the sphere, and the transform scale stays put.
        /// </summary>
        static int ReshapeRoundRocks()
        {
            string folder = ArtRoot + "/Shells";
            EnsureFolder(folder);
            MeshFilter[] filters = UnityEngine.Object.FindObjectsByType<MeshFilter>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            int count = 0;
            for (int i = 0; i < filters.Length; i++)
            {
                GameObject rock = filters[i].gameObject;
                if (rock.scene.path != ScenePath)
                {
                    continue;
                }

                if (!rock.name.StartsWith("Spire_", StringComparison.Ordinal)
                    && !rock.name.StartsWith("Outcrop_", StringComparison.Ordinal))
                {
                    continue;
                }

                MeshCollider collider = rock.GetComponent<MeshCollider>();
                if (collider == null || collider.sharedMesh == null)
                {
                    continue;
                }

                Vector3 size = collider.sharedMesh.bounds.size;
                size = new Vector3(size.x * 0.96f, size.y * 0.62f, size.z * 0.78f);
                Mesh source = ForgottenShoreMeshes.Mass(rock.name + "_Mass", NameHash(rock.name), size);
                filters[i].sharedMesh = SaveMesh(folder + "/" + rock.name + "_Mass.asset", source);
                count++;
            }

            return count;
        }

        static void ClearCliffRidges()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform ridges = shore.transform.Find("CliffRidges");
            if (ridges == null)
            {
                return;
            }

            for (int i = ridges.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(ridges.GetChild(i).gameObject);
            }
        }

        static void RemoveRetiredMeshes()
        {
            string[] guids = AssetDatabase.FindAssets("t:Mesh", new[] { BoulderFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string name = Path.GetFileNameWithoutExtension(path);
                bool keep = false;
                for (int b = 0; b < Boulders.Length; b++)
                {
                    if (Boulders[b].Name == name)
                    {
                        keep = true;
                        break;
                    }
                }

                if (!keep)
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }
        }

        static void PlaceBoulder(Transform dressing, DressingRock rock, Material stone)
        {
            RequireClear(rock);
            Mesh source = ForgottenShoreMeshes.Rock(rock.Name, rock.Radius, rock.Seed);
            Mesh saved = SaveMesh(BoulderFolder + "/" + rock.Name + ".asset", source);
            var go = new GameObject(rock.Name);
            go.transform.SetParent(dressing, false);
            go.transform.position = ForgottenShoreLayout.Surface(rock.X, rock.Z, -0.12f * rock.Radius);
            go.transform.rotation = Quaternion.Euler(0f, rock.Yaw, 0f);
            float widen = 1.08f + ((rock.Seed % 3) * 0.1f);
            float squash = 0.58f + ((rock.Seed % 4) * 0.06f);
            go.transform.localScale = new Vector3(widen, squash, 1.12f);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = saved;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        static void RequireClear(DressingRock rock)
        {
            float path = ForgottenShoreLayout.DistanceToPath(rock.X, rock.Z, out _);
            float pathLimit = PathHalfWidth + rock.Radius + PathGap;
            if (path < pathLimit)
            {
                throw new InvalidOperationException(
                    rock.Name + " is " + path.ToString("0.00") + " m from the path. It needs " + pathLimit.ToString("0.00") + " m.");
            }

            float combat = Distance(rock.X, rock.Z, ForgottenShoreLayout.CombatCenter.x, ForgottenShoreLayout.CombatCenter.z);
            if (combat < CombatRadius + rock.Radius + 0.4f)
            {
                throw new InvalidOperationException(rock.Name + " overlaps the combat floor.");
            }

            float tower = Distance(rock.X, rock.Z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z);
            if (tower < PlinthRadius + rock.Radius + 0.35f)
            {
                throw new InvalidOperationException(rock.Name + " overlaps the lighthouse plinth.");
            }

            float bonfire = Distance(rock.X, rock.Z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z);
            if (bonfire < 3.6f + rock.Radius)
            {
                throw new InvalidOperationException(rock.Name + " overlaps the bonfire.");
            }

            float player = Distance(rock.X, rock.Z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z);
            if (player < 2.4f + rock.Radius)
            {
                throw new InvalidOperationException(rock.Name + " overlaps the player spawn.");
            }

            float enemy = Distance(rock.X, rock.Z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z);
            if (enemy < 2.4f + rock.Radius)
            {
                throw new InvalidOperationException(rock.Name + " overlaps the enemy spawn.");
            }

            if (rock.X < -16.2f || rock.X > 46.4f || rock.Z < -15.8f || rock.Z > 67.8f)
            {
                throw new InvalidOperationException(rock.Name + " sits on the fall lip.");
            }
        }

        static float Distance(float x, float z, float otherX, float otherZ)
        {
            float dx = x - otherX;
            float dz = z - otherZ;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        static Mesh SaveMesh(string path, Mesh source)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(source, path);
                return AssetDatabase.LoadAssetAtPath<Mesh>(path);
            }

            existing.Clear(false);
            existing.vertices = source.vertices;
            existing.triangles = source.triangles;
            existing.uv = source.uv;
            existing.normals = source.normals;
            existing.colors = source.colors;
            existing.RecalculateBounds();
            existing.name = source.name;
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(source);
            return existing;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Material SaveStone(string materialName, string textureStem, float metres, Color tint)
        {
            string textureRoot = textureStem == "dry_riverbed_rock"
                ? LibraryRoot + "/Ruins/DryRiverbedRock/" + textureStem
                : ArtRoot + "/Textures/" + (textureStem == "dry_river_pebbles"
                    ? "DryRiverPebbles"
                    : textureStem == "rock_boulder_cracked"
                        ? "RockBoulderCracked"
                        : "RockBoulderDry") + "/" + textureStem;
            Shader shader = Shader.Find("TheLastBeacon/ShoreTriplanar");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader TheLastBeacon/ShoreTriplanar was not found.");
            }

            string path = ArtRoot + "/Materials/" + materialName + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = materialName;
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", LoadTexture(textureRoot + "_diff_2k.jpg"));
            material.SetTexture("_BumpMap", LoadTexture(textureRoot + "_nor_gl_2k.jpg"));
            material.SetTexture("_RoughMap", LoadTexture(textureRoot + "_rough_2k.jpg"));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_TileMetres", metres);
            material.SetFloat("_NormalScale", 1f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material SaveSky()
        {
            Shader shader = Shader.Find("TheLastBeacon/LayeredSky");
            if (shader == null)
            {
                throw new InvalidOperationException("Shader TheLastBeacon/LayeredSky was not found.");
            }

            string path = ArtRoot + "/Materials/OvercastSky.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                material.name = "OvercastSky";
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_MainTex", LoadTexture(ArtRoot + "/Textures/Sky/snow_field_puresky_2k.hdr"));
            material.SetFloat("_Exposure", 0.17f);
            material.SetFloat("_Contrast", 2.4f);
            material.SetFloat("_Pivot", 0.78f);
            material.SetColor("_Tint", new Color(0.86f, 0.80f, 0.80f, 1f));
            material.SetColor("_ZenithTint", new Color(0.5f, 0.56f, 0.72f, 1f));
            material.SetColor("_GlowColor", new Color(0.62f, 0.32f, 0.14f, 1f));
            material.SetFloat("_GlowAzimuth", 328f);
            material.SetFloat("_GlowSpread", 3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture LoadTexture(string path)
        {
            Texture texture = AssetDatabase.LoadAssetAtPath<Texture>(path);
            if (texture == null)
            {
                throw new InvalidOperationException("Texture was not imported: " + path);
            }

            return texture;
        }

        static void PrepareTexture(string path, bool normalMap, bool sRgb)
        {
            string absolute = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                path);
            if (!File.Exists(absolute))
            {
                throw new FileNotFoundException("Shore texture is missing.", absolute);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("Texture importer is missing for " + path);
            }

            bool hdr = path.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase);
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = sRgb && !normalMap && !hdr;
            importer.mipmapEnabled = true;
            importer.wrapMode = hdr ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }
    }
}
