using TheLastBeacon.Presentation.World;
using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Replaces the plateau boxes with tents and dresses the bonfire and grove.
    /// The bonfire transform, its light, and the rest marker stay where they are.
    /// </summary>
    public static class ForgottenShoreCamp
    {
        const string CampRoot = "Assets/_Project/Art/Environment/ForgottenShore/Camp";

        public static void WeatherTents()
        {
            CanvasMaterial();
            BarkMaterial();
            AssetDatabase.SaveAssets();
        }

        public static int RaiseCampGrass()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform grove = shore.transform.Find("Grove");
            if (grove == null)
            {
                throw new System.InvalidOperationException("Grove is missing.");
            }

            int raised = 0;
            for (int i = 0; i < grove.childCount; i++)
            {
                Transform tuft = grove.GetChild(i);
                if (!tuft.name.StartsWith("Tuft_") && !tuft.name.StartsWith("Grass_"))
                {
                    continue;
                }

                Vector3 place = tuft.position;
                if (!NearCampGrass(place.x, place.z))
                {
                    continue;
                }

                if (ForgottenShoreLayout.DistanceToPath(place.x, place.z, out _) < 3.2f)
                {
                    continue;
                }

                if (!TryBounds(tuft.gameObject, out Bounds bounds) || bounds.size.y < 0.02f)
                {
                    continue;
                }

                float uniform = Mathf.Max(0.0001f, tuft.localScale.x);
                float rawHeight = bounds.size.y / uniform;
                float rawFoot = Mathf.Max(bounds.size.x, bounds.size.z) / uniform;
                bool plateau = bounds.center.y > 18f;
                float target = plateau
                    ? 0.82f + (Hash(NameSalt(tuft.name)) * 0.22f)
                    : 0.36f;
                float scale = target / Mathf.Max(0.001f, rawHeight);
                float footprint = rawFoot * scale;
                float cap = plateau ? 1.05f : 0.62f;
                if (footprint > cap)
                {
                    scale *= cap / footprint;
                }

                float ground = bounds.min.y;
                tuft.localScale = Vector3.one * scale;
                if (!TryBounds(tuft.gameObject, out bounds))
                {
                    continue;
                }

                tuft.position += new Vector3(0f, ground - bounds.min.y, 0f);
                raised++;
            }

            return raised;
        }

        public static Vector2Int DressLowShore()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            MeshCollider probe = BeginVisualProbe();
            try
            {
                Transform group = ClearGroup(shore.transform, "LowShore");
                Transform environment = shore.transform.Find("Environment");
                if (environment != null && group.IsChildOf(environment))
                {
                    throw new System.InvalidOperationException("Low shore dressing must stay outside Environment.");
                }

                string grassA = CampRoot + "/grass_medium_01/grass_medium_01_1k.gltf";
                string grassB = CampRoot + "/grass_medium_02/grass_medium_02_1k.gltf";
                const string scans = "Assets/_Project/Art/Environment/ForgottenShore/Rocks/Scanned";
                string stoneA = scans + "/stone_01/stone_01_1k.gltf";
                string stoneB = scans + "/rock_09/rock_09_1k.gltf";
                Transform rocks = shore.transform.Find("ScannedRocks");
                Material meadowA = MeadowMaterial(grassA, "MeadowGrassA");
                Material meadowB = MeadowMaterial(grassB, "MeadowGrassB");
                const float step = 1.35f;
                int salt = 5000;
                int grass = 0;
                int stones = 0;
                for (float z = ForgottenShoreLayout.MinZ; z <= ForgottenShoreLayout.MaxZ; z += step)
                {
                    for (float x = ForgottenShoreLayout.MinX; x <= ForgottenShoreLayout.MaxX; x += step)
                    {
                        salt++;
                        float placeX = x + ((Hash(salt) - 0.5f) * 1.1f);
                        float placeZ = z + ((Hash(salt + 3) - 0.5f) * 1.1f);
                        float cluster = Mathf.PerlinNoise((placeX * 0.09f) + 13.7f, (placeZ * 0.09f) + 4.1f);
                        if (cluster < 0.46f)
                        {
                            continue;
                        }

                        if (!LowShoreClear(placeX, placeZ, rocks))
                        {
                            continue;
                        }

                        if (!SampleGround(placeX, placeZ, out Vector3 ground, out Vector3 normal))
                        {
                            continue;
                        }

                        if (ground.y < 0.6f || ground.y > 20.6f || normal.y < 0.86f)
                        {
                            continue;
                        }

                        float dense = Mathf.InverseLerp(0.46f, 0.72f, cluster);
                        if (Hash(salt + 7) > 0.35f + (dense * 0.6f))
                        {
                            continue;
                        }

                        Quaternion yaw = Quaternion.Euler(0f, Hash(salt + 11) * 360f, 0f);
                        if (Hash(salt + 13) < 0.09f)
                        {
                            string name = "Stone_" + salt;
                            PlaceModel(group, name, (salt & 1) == 0 ? stoneA : stoneB, ground, yaw, 0.22f + (Hash(salt + 17) * 0.3f), 0f);
                            if (group.Find(name) != null)
                            {
                                stones++;
                            }

                            continue;
                        }

                        string tuft = "Meadow_" + salt;
                        float height = 0.55f + (dense * 0.4f) + (Hash(salt + 2) * 0.18f);
                        bool first = (salt & 1) == 0;
                        PlaceModel(group, tuft, first ? grassA : grassB, ground, yaw, height, 0f, true);
                        Transform placed = group.Find(tuft);
                        if (placed != null)
                        {
                            Renderer[] renderers = placed.GetComponentsInChildren<Renderer>();
                            for (int r = 0; r < renderers.Length; r++)
                            {
                                renderers[r].sharedMaterial = first ? meadowA : meadowB;
                            }

                            grass++;
                        }
                    }
                }

                return new Vector2Int(grass, stones);
            }
            finally
            {
                if (probe != null)
                {
                    Object.DestroyImmediate(probe);
                }
            }
        }

        static Material MeadowMaterial(string grassPath, string name)
        {
            string path = CampRoot + "/" + name + ".mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>(grassPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("Grass material is missing: " + grassPath);
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = source.shader;
                material.CopyPropertiesFromMaterial(source);
            }

            material.name = name;
            material.SetColor("baseColorFactor", new Color(0.78f, 0.8f, 0.52f, 1f));
            material.SetFloat("roughnessFactor", 1f);
            material.SetFloat("metallicFactor", 0f);
            material.SetTexture("metallicRoughnessTexture", null);
            material.SetTexture("normalTexture", null);
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("alphaCutoff", 0.45f);
            material.SetFloat("_SrcBlend", 1f);
            material.SetFloat("_DstBlend", 0f);
            material.SetFloat("_SrcBlendAlpha", 1f);
            material.SetFloat("_DstBlendAlpha", 0f);
            material.SetFloat("_ZWrite", 1f);
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_DISABLE_SSR_TRANSPARENT");
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = 2450;
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        static bool LowShoreClear(float x, float z, Transform rocks)
        {
            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 3.4f)
            {
                return false;
            }

            if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.02f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z) < 6f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z) < 6.5f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < 4f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < 3f)
            {
                return false;
            }

            return rocks == null || ClearOfBounds(rocks, x, z, 0.25f);
        }

        public static void Dress()
        {
            MeshCollider probe = BeginVisualProbe();
            try
            {
                RetireSquares();
                DressTents();
                DressFire();
                DressGrove();
                DressKit();
                ForgottenShoreWilds.MatteAllFoliage();
            }
            finally
            {
                if (probe != null)
                {
                    Object.DestroyImmediate(probe);
                }
            }
        }

        static MeshCollider BeginVisualProbe()
        {
            GameObject visual = GameObject.Find("CliffVisual");
            if (visual == null)
            {
                throw new System.InvalidOperationException("CliffVisual is missing.");
            }

            if (visual.GetComponent<MeshCollider>() != null)
            {
                return null;
            }

            MeshFilter filter = visual.GetComponent<MeshFilter>();
            MeshCollider collider = visual.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
            collider.convex = false;
            Physics.SyncTransforms();
            return collider;
        }

        static void RetireSquares()
        {
            string[] names = { "Wall_A", "Wall_B", "Wall_C" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject wall = GameObject.Find(names[i]);
                if (wall == null)
                {
                    throw new System.InvalidOperationException(names[i] + " is missing from the shore scene.");
                }

                MeshRenderer renderer = wall.GetComponent<MeshRenderer>();
                if (renderer != null)
                {
                    renderer.enabled = false;
                }

                Collider[] colliders = wall.GetComponents<Collider>();
                for (int c = 0; c < colliders.Length; c++)
                {
                    colliders[c].enabled = false;
                }
            }
        }

        static void DressTents()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform camp = ClearGroup(shore.transform, "Camp");
            PlaceTent(camp, "Tent_A", "tent_detailedOpen", -5.2f, 3.2f, 190f, 3.2f, 2.2f);
            PlaceTent(camp, "Tent_B", "tent_detailedClosed", -7.8f, 6.8f, 150f, 2.6f, 1.9f);
            PlaceTent(camp, "Tent_C", "tent_smallOpen", -3.2f, 8.4f, 220f, 2.3f, 1.65f);
        }

        static void PlaceTent(
            Transform parent,
            string name,
            string model,
            float x,
            float z,
            float yaw,
            float length,
            float width)
        {
            if (!FindLevelSite(x, z, yaw, length, width, out Vector3 site))
            {
                throw new System.InvalidOperationException(name + " has no flat patch of ground.");
            }

            string assetPath = CampRoot + "/Kenney/" + model + ".glb";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("Tent model is missing: " + assetPath);
            }

            GameObject tent = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            tent.name = name;
            tent.transform.position = site;
            tent.transform.rotation = Quaternion.identity;
            tent.transform.localScale = Vector3.one;
            StripColliders(tent);
            if (!TryBounds(tent, out Bounds bounds))
            {
                throw new System.InvalidOperationException(name + " has no renderer.");
            }

            float extraYaw = bounds.size.x > bounds.size.z ? 90f : 0f;
            float modelLength = Mathf.Max(bounds.size.x, bounds.size.z);
            float modelWidth = Mathf.Min(bounds.size.x, bounds.size.z);
            float scale = Mathf.Min(length / Mathf.Max(0.001f, modelLength), width / Mathf.Max(0.001f, modelWidth));
            tent.transform.localScale = Vector3.one * scale;
            tent.transform.rotation = Quaternion.Euler(0f, yaw + extraYaw, 0f);
            if (!TryBounds(tent, out bounds))
            {
                throw new System.InvalidOperationException(name + " has no renderer.");
            }

            tent.transform.position += new Vector3(site.x - bounds.center.x, 0f, site.z - bounds.center.z);
            SeatOnGround(tent.transform, site.y);
            DressClothAndWood(tent);
            AddFootCollider(tent.transform);
        }

        static void DressClothAndWood(GameObject model)
        {
            Material canvas = CanvasMaterial();
            Material wood = BarkMaterial();
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string materialName = slots[slot] != null ? slots[slot].name.ToLowerInvariant() : string.Empty;
                    slots[slot] = materialName.Contains("wood") ? wood : canvas;
                }

                renderers[i].sharedMaterials = slots;
                renderers[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        static void DressFire()
        {
            GameObject bonfire = GameObject.Find("Bonfire");
            if (bonfire == null)
            {
                throw new System.InvalidOperationException("Bonfire is missing from the shore scene.");
            }

            HideChildRenderer(bonfire.transform, "StoneRing");
            HideChildRenderer(bonfire.transform, "Flame");
            RetireChild(bonfire.transform, "Log_A");
            RetireChild(bonfire.transform, "Log_B");

            string folder = CampRoot + "/Fire";
            EnsureFolder(folder);
            Transform flames = bonfire.transform.Find("Flames");
            if (flames == null)
            {
                var created = new GameObject("Flames");
                created.transform.SetParent(bonfire.transform, false);
                flames = created.transform;
            }

            flames.localPosition = new Vector3(0f, 0.42f, 0f);
            flames.localRotation = Quaternion.identity;
            flames.localScale = Vector3.one;
            MeshFilter filter = flames.GetComponent<MeshFilter>();
            if (filter == null)
            {
                filter = flames.gameObject.AddComponent<MeshFilter>();
            }

            filter.sharedMesh = SaveMesh(folder + "/FlameCross.asset", ForgottenShoreMeshes.FlameCross("FlameCross"));
            MeshRenderer renderer = flames.GetComponent<MeshRenderer>();
            if (renderer == null)
            {
                renderer = flames.gameObject.AddComponent<MeshRenderer>();
            }

            renderer.sharedMaterial = FlameMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            PlaceModel(
                bonfire.transform,
                "FirePit",
                CampRoot + "/stone_fire_pit/stone_fire_pit_1k.gltf",
                bonfire.transform.position,
                bonfire.transform.rotation,
                0f,
                1.65f);
            SeatOnGround(bonfire.transform.Find("FirePit"), bonfire.transform.position.y);
            PlaceFirewood(bonfire.transform, "Firewood_A", 28f, 8f, 1.55f, 0.16f);
            PlaceFirewood(bonfire.transform, "Firewood_B", 112f, -7f, 1.4f, 0.28f);
            Transform scorch = bonfire.transform.Find("Scorch");
            if (scorch != null)
            {
                Object.DestroyImmediate(scorch.gameObject);
            }

            Transform light = bonfire.transform.Find("Light");
            if (light == null)
            {
                throw new System.InvalidOperationException("Bonfire light is missing.");
            }

            if (light.GetComponent<CampfireFlicker>() == null)
            {
                light.gameObject.AddComponent<CampfireFlicker>();
            }
        }

        static void DressGrove()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            ClearGroup(shore.transform, "Scrub");
            Transform grove = ClearGroup(shore.transform, "Grove");
            string grassA = CampRoot + "/grass_medium_01/grass_medium_01_1k.gltf";
            string grassB = CampRoot + "/grass_medium_02/grass_medium_02_1k.gltf";
            string fern = CampRoot + "/fern_02/fern_02_1k.gltf";
            string sapling = CampRoot + "/pine_sapling_small/pine_sapling_small_1k.gltf";
            string fir = CampRoot + "/fir_sapling/fir_sapling_1k.gltf";
            string shrub = CampRoot + "/shrub_01/shrub_01_1k.gltf";

            Vector2[] tufts =
            {
                new Vector2(-8.5f, 1.2f), new Vector2(-9.2f, 6.5f), new Vector2(-4.2f, 9.4f),
                new Vector2(8.4f, 7.2f), new Vector2(9.6f, 1.4f), new Vector2(7.2f, -3.6f),
                new Vector2(-6.4f, -5.2f), new Vector2(12.5f, 5.5f), new Vector2(-11.5f, 4.2f),
                new Vector2(1.2f, 11.2f), new Vector2(11.4f, 10.2f), new Vector2(-12.4f, -1.5f),
                new Vector2(5.5f, 12.4f), new Vector2(-2.4f, -6.5f), new Vector2(14.2f, -1.2f),
                new Vector2(-14.2f, 8.6f), new Vector2(16.5f, 6.4f), new Vector2(4.8f, 16.2f),
                new Vector2(9.2f, 15.4f),                 new Vector2(-8.8f, 14.6f), new Vector2(18.4f, 12.2f),
                new Vector2(2.2f, 18.6f), new Vector2(-6.2f, -2.4f),
                new Vector2(-4.4f, -4.6f), new Vector2(6.4f, -2.2f),
                new Vector2(-9.4f, -3.2f), new Vector2(5.2f, -5.4f),
                new Vector2(-7.6f, 0.4f)
            };
            int placed = 0;
            for (int i = 0; i < tufts.Length; i++)
            {
                if (!GroveClear(tufts[i].x, tufts[i].y, 2.6f, 2.4f, 3.1f))
                {
                    continue;
                }

                string path = (i & 1) == 0 ? grassA : grassB;
                float height = NearCampGrass(tufts[i].x, tufts[i].y)
                    ? 0.82f + (Hash(i) * 0.22f)
                    : 0.28f + (Hash(i) * 0.16f);
                PlaceModel(
                    grove,
                    "Grass_" + placed,
                    path,
                    ForgottenShoreLayout.Surface(tufts[i].x, tufts[i].y, 0f),
                    Quaternion.Euler(0f, Hash(i + 4) * 360f, 0f),
                    height,
                    0f,
                    true);
                placed++;
            }

            FillPlateau(grove, grassA, grassB);

            Vector2[] ferns =
            {
                new Vector2(-10.4f, 3.2f), new Vector2(10.2f, 4.4f), new Vector2(-7.6f, 11.5f),
                new Vector2(13.4f, 8.8f), new Vector2(6.8f, 14.8f), new Vector2(-13.2f, 6.2f)
            };
            for (int i = 0; i < ferns.Length; i++)
            {
                if (!GroveClear(ferns[i].x, ferns[i].y, 2.8f, 2.6f, 3.4f))
                {
                    continue;
                }

                PlaceModel(
                    grove,
                    "Fern_" + i,
                    fern,
                    ForgottenShoreLayout.Surface(ferns[i].x, ferns[i].y, 0f),
                    Quaternion.Euler(0f, Hash(i + 9) * 360f, 0f),
                    0.36f + (Hash(i + 2) * 0.12f),
                    0f,
                    true);
            }

            Vector2[] shrubs =
            {
                new Vector2(-10.8f, 7.4f), new Vector2(12.2f, 2.8f), new Vector2(-8.2f, 12.8f),
                new Vector2(14.8f, 9.6f)
            };
            for (int i = 0; i < shrubs.Length; i++)
            {
                if (!GroveClear(shrubs[i].x, shrubs[i].y, 3.2f, 3.2f, 4f))
                {
                    continue;
                }

                PlaceModel(
                    grove,
                    "Shrub_" + i,
                    shrub,
                    ForgottenShoreLayout.Surface(shrubs[i].x, shrubs[i].y, 0f),
                    Quaternion.Euler(0f, Hash(i + 21) * 360f, 0f),
                    0.55f + (Hash(i + 7) * 0.25f),
                    0f,
                    true);
            }

            Vector2[] saplings =
            {
                new Vector2(-11.6f, 9.2f), new Vector2(13.8f, -4.2f), new Vector2(-9.4f, -7.2f),
                new Vector2(15.6f, 11.4f), new Vector2(-15.5f, 2.4f), new Vector2(8.8f, 18.2f),
                new Vector2(-9.2f, 0.4f), new Vector2(9.4f, -1.6f), new Vector2(-1.8f, 12.4f)
            };
            for (int i = 0; i < saplings.Length; i++)
            {
                if (!GroveClear(saplings[i].x, saplings[i].y, 4.2f, 4.5f, 5.5f))
                {
                    continue;
                }

                PlaceModel(
                    grove,
                    "Sapling_" + i,
                    sapling,
                    ForgottenShoreLayout.Surface(saplings[i].x, saplings[i].y, 0f),
                    Quaternion.Euler(0f, Hash(i + 13) * 360f, 0f),
                    1.15f + (Hash(i + 6) * 0.55f),
                    0f,
                    true);
            }

            Vector2[] firs =
            {
                new Vector2(-16.5f, 11.5f), new Vector2(18.2f, -8.4f), new Vector2(-14.8f, -8.6f),
                new Vector2(17.4f, 16.8f)
            };
            for (int i = 0; i < firs.Length; i++)
            {
                if (!GroveClear(firs[i].x, firs[i].y, 5.2f, 6f, 7f))
                {
                    continue;
                }

                PlaceModel(
                    grove,
                    "Fir_" + i,
                    fir,
                    ForgottenShoreLayout.Surface(firs[i].x, firs[i].y, 0f),
                    Quaternion.Euler(0f, Hash(i + 17) * 360f, 0f),
                    2.6f + (Hash(i + 3) * 0.8f),
                    0f,
                    true);
            }
        }

        static void DressKit()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform kit = ClearGroup(shore.transform, "CampKit");
            PlaceKit(kit, "Chest", "wooden_crate_01", -3.8f, -3.5f, 0f, 24f, 0.5f, true);
            PlaceKit(kit, "Basket", "wicker_basket_01", -2.4f, -4.2f, 0f, -18f, 0.22f, false);
            PlaceKit(kit, "Bowl", "wooden_bowl_01", -1.6f, -3.4f, 0f, 40f, 0.1f, false);
            PlaceKit(kit, "Axe", "wooden_axe", -4.6f, -2.3f, 16f, 48f, 0.78f, false);
            PlaceKit(kit, "Bucket", "wooden_bucket_02", 2.5f, -3.7f, 0f, 12f, 0.36f, true);
            PlaceKit(kit, "Lantern", "wooden_lantern_01", -3.3f, 1.5f, 0f, 200f, 0.4f, false);
            PlaceKit(kit, "Stool", "wooden_stool_01", 5.5f, 1.9f, 0f, 150f, 0.46f, true);
            PlaceKit(kit, "Table", "folding_wooden_stool", 6.4f, 0.3f, 0f, 74f, 0.44f, true);
            PlaceKit(kit, "Pot", "brass_pot_01", 5.7f, 3.3f, 0f, 25f, 0.22f, false);
            PlaceKit(kit, "Cup", "wooden_bowl_01", 4.8f, -2.8f, 0f, 10f, 0.09f, false);
        }

        static void PlaceKit(
            Transform parent,
            string name,
            string asset,
            float x,
            float z,
            float pitch,
            float yaw,
            float height,
            bool solid)
        {
            if (!KitClear(x, z))
            {
                return;
            }

            PlaceModel(
                parent,
                name,
                CampRoot + "/" + asset + "/" + asset + "_1k.gltf",
                new Vector3(x, 30f, z),
                Quaternion.Euler(pitch, yaw, 0f),
                height,
                0f,
                false);
            Transform placed = parent.Find(name);
            if (placed == null)
            {
                return;
            }

            if (solid)
            {
                AddFootCollider(placed);
            }

            if (name != "Lantern")
            {
                return;
            }

            Renderer glass = placed.GetComponentInChildren<Renderer>();
            var glowObject = new GameObject("Glow");
            glowObject.transform.SetParent(placed, false);
            if (glass != null)
            {
                glowObject.transform.position = glass.bounds.center;
            }

            Light glow = glowObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.62f, 0.32f, 1f);
            glow.intensity = 1.3f;
            glow.range = 3.2f;
            glow.shadows = LightShadows.None;
        }

        static bool KitClear(float x, float z)
        {
            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 2.1f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < 1.7f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < 2.6f)
            {
                return false;
            }

            Transform camp = GameObject.Find("ForgottenShore").transform.Find("Camp");
            if (camp == null)
            {
                return true;
            }

            for (int i = 0; i < camp.childCount; i++)
            {
                Vector3 tent = camp.GetChild(i).position;
                if (camp.GetChild(i).name.StartsWith("Tent_") && Distance(x, z, tent.x, tent.z) < 1.7f)
                {
                    return false;
                }
            }

            return true;
        }

        static void AddFootCollider(Transform model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            BoxCollider box = model.gameObject.AddComponent<BoxCollider>();
            Vector3 scale = model.lossyScale;
            box.center = model.InverseTransformPoint(bounds.center);
            box.size = new Vector3(
                bounds.size.x / Mathf.Max(0.001f, Mathf.Abs(scale.x)),
                bounds.size.y / Mathf.Max(0.001f, Mathf.Abs(scale.y)),
                bounds.size.z / Mathf.Max(0.001f, Mathf.Abs(scale.z)));
        }

        static void FillPlateau(Transform grove, string grassA, string grassB)
        {
            const float step = 1.55f;
            int index = 0;
            for (float z = -6.5f; z <= 9.6f; z += step)
            {
                for (float x = -13.2f; x <= 13.4f; x += step)
                {
                    for (int blade = 0; blade < 3; blade++)
                    {
                        int salt = index;
                        index++;
                        float placeX = x + ((Hash(salt) - 0.5f) * 0.7f);
                        float placeZ = z + ((Hash(salt + 5) - 0.5f) * 0.7f);
                        if (!PlateauTuftClear(grove, placeX, placeZ))
                        {
                            continue;
                        }

                        if (!SampleGround(placeX, placeZ, out Vector3 ground, out _))
                        {
                            continue;
                        }

                        float height = NearCampGrass(placeX, placeZ)
                            ? 0.82f + (Hash(salt + 2) * 0.22f)
                            : 0.34f + (Hash(salt + 2) * 0.14f);
                        PlaceModel(
                            grove,
                            "Tuft_" + salt,
                            (salt & 1) == 0 ? grassA : grassB,
                            ground,
                            Quaternion.Euler(0f, Hash(salt + 11) * 360f, 0f),
                            height,
                            0f,
                            true);
                    }
                }
            }
        }

        static bool NearCampGrass(float x, float z)
        {
            if (Distance(x, z, 5.5f, 1.9f) <= 3.8f
                && Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) >= 3.2f)
            {
                return true;
            }

            Vector2[] anchors =
            {
                new Vector2(-5.2f, 3.2f),
                new Vector2(-7.8f, 6.8f),
                new Vector2(-3.2f, 8.4f),
                new Vector2(-3.3f, 1.5f)
            };
            for (int i = 0; i < anchors.Length; i++)
            {
                if (Distance(x, z, anchors[i].x, anchors[i].y) <= 7.2f)
                {
                    return true;
                }
            }

            return false;
        }

        static int NameSalt(string name)
        {
            int salt = 17;
            for (int i = 0; i < name.Length; i++)
            {
                salt = (salt * 31) + name[i];
            }

            return salt & 1023;
        }

        static bool PlateauTuftClear(Transform grove, float x, float z)
        {
            if (ForgottenShoreLayout.Height(x, z) < 20.8f)
            {
                return false;
            }

            if (!GroveClear(x, z, 3.2f, 2.2f, 3.3f))
            {
                return false;
            }

            if (!ClearOfNamed(grove, x, z, 0.55f))
            {
                return false;
            }

            Transform kit = grove.parent.Find("CampKit");
            if (kit != null && !ClearOfNamed(kit, x, z, 0.9f))
            {
                return false;
            }

            Transform rocks = grove.parent.Find("ScannedRocks");
            if (rocks != null && !ClearOfBounds(rocks, x, z, 0.3f))
            {
                return false;
            }

            return SampleGround(x, z, out _, out Vector3 normal) && normal.y >= 0.92f;
        }

        static bool ClearOfNamed(Transform group, float x, float z, float gap)
        {
            for (int i = 0; i < group.childCount; i++)
            {
                Vector3 point = group.GetChild(i).position;
                if (Distance(x, z, point.x, point.z) < gap)
                {
                    return false;
                }
            }

            return true;
        }

        static bool ClearOfBounds(Transform group, float x, float z, float pad)
        {
            for (int i = 0; i < group.childCount; i++)
            {
                Renderer[] renderers = group.GetChild(i).GetComponentsInChildren<Renderer>();
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (!renderers[r].enabled)
                    {
                        continue;
                    }

                    Bounds bounds = renderers[r].bounds;
                    if (x < bounds.min.x - pad || x > bounds.max.x + pad || z < bounds.min.z - pad || z > bounds.max.z + pad)
                    {
                        continue;
                    }

                    return false;
                }
            }

            return true;
        }

        static bool GroveClear(float x, float z, float pathGap, float spawnGap, float fireGap)
        {
            if (ForgottenShoreLayout.Height(x, z) < 6f)
            {
                return false;
            }

            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < pathGap)
            {
                return false;
            }

            if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.04f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < fireGap)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < spawnGap)
            {
                return false;
            }

            Transform camp = GameObject.Find("ForgottenShore").transform.Find("Camp");
            if (camp != null)
            {
                for (int i = 0; i < camp.childCount; i++)
                {
                    Vector3 tent = camp.GetChild(i).position;
                    if (Distance(x, z, tent.x, tent.z) < 2.4f)
                    {
                        return false;
                    }
                }
            }

            if (Distance(x, z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z) < 12f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z) < 12f)
            {
                return false;
            }

            return true;
        }

        static void PlaceModel(
            Transform parent,
            string name,
            string assetPath,
            Vector3 position,
            Quaternion rotation,
            float targetHeight,
            float targetWidth,
            bool oneClump = false)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("Camp model is missing: " + assetPath);
            }

            Transform existing = parent.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            copy.name = name;
            copy.transform.position = position;
            copy.transform.rotation = rotation;
            copy.transform.localScale = Vector3.one;
            if (targetHeight > 0.01f && oneClump)
            {
                KeepOneClump(copy);
            }

            if (!TryBounds(copy, out Bounds bounds))
            {
                throw new System.InvalidOperationException("Camp model has no renderer: " + assetPath);
            }

            float scale = 1f;
            if (targetHeight > 0.01f && bounds.size.y > 0.001f)
            {
                scale = targetHeight / bounds.size.y;
                float footprint = Mathf.Max(bounds.size.x, bounds.size.z) * scale;
                float cap = targetHeight < 0.5f ? 0.62f : targetHeight < 1.1f ? 1.15f : targetHeight < 2.2f ? 1.25f : 2.1f;
                if (footprint > cap)
                {
                    scale *= cap / footprint;
                }
            }
            else if (targetWidth > 0.01f)
            {
                float width = Mathf.Max(bounds.size.x, bounds.size.z);
                if (width > 0.001f)
                {
                    scale = targetWidth / width;
                }
            }

            copy.transform.localScale = Vector3.one * scale;
            Collider[] colliders = copy.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            if (targetHeight > 0.01f)
            {
                if (!TryBounds(copy, out bounds))
                {
                    Object.DestroyImmediate(copy);
                    return;
                }

                copy.transform.position += new Vector3(position.x - bounds.center.x, 0f, position.z - bounds.center.z);
                if (!SampleGround(position.x, position.z, out Vector3 ground, out Vector3 normal) || normal.y < 0.86f)
                {
                    Object.DestroyImmediate(copy);
                    return;
                }

                SeatOnGround(copy.transform, ground.y);
                if (!TryBounds(copy, out bounds) || !ClumpSits(bounds))
                {
                    Object.DestroyImmediate(copy);
                }
            }
        }

        static void KeepOneClump(GameObject copy)
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length <= 1)
            {
                return;
            }

            Renderer keep = renderers[0];
            float best = -1f;
            for (int i = 0; i < renderers.Length; i++)
            {
                Vector3 size = renderers[i].bounds.size;
                float volume = size.x * size.y * size.z;
                if (volume > best)
                {
                    best = volume;
                    keep = renderers[i];
                }
            }

            GameObject[] extras = new GameObject[renderers.Length];
            int extraCount = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == keep)
                {
                    continue;
                }

                Transform node = renderers[i].transform;
                if (node == copy.transform || keep.transform.IsChildOf(node))
                {
                    renderers[i].enabled = false;
                    continue;
                }

                extras[extraCount] = node.gameObject;
                extraCount++;
            }

            for (int i = 0; i < extraCount; i++)
            {
                if (extras[i] != null)
                {
                    Object.DestroyImmediate(extras[i]);
                }
            }
        }

        static bool TryBounds(GameObject copy, out Bounds bounds)
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                bounds = new Bounds();
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return true;
        }

        static bool ClumpSits(Bounds bounds)
        {
            Vector3[] corners =
            {
                new Vector3(bounds.min.x, 0f, bounds.min.z),
                new Vector3(bounds.max.x, 0f, bounds.min.z),
                new Vector3(bounds.min.x, 0f, bounds.max.z),
                new Vector3(bounds.max.x, 0f, bounds.max.z)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                if (!SampleGround(corners[i].x, corners[i].z, out Vector3 ground, out Vector3 normal) || normal.y < 0.86f)
                {
                    return false;
                }

                if (bounds.min.y - ground.y > 0.08f)
                {
                    return false;
                }
            }

            return true;
        }

        static bool FindLevelSite(float x, float z, float yaw, float length, float width, out Vector3 site)
        {
            Vector3 home = new Vector3(0.4f, 0f, 1.2f);
            for (int step = 0; step < 14; step++)
            {
                Vector3 flat = Vector3.MoveTowards(new Vector3(x, 0f, z), home, step * 0.65f);
                if (ForgottenShoreLayout.DistanceToPath(flat.x, flat.z, out _) < 2.3f)
                {
                    continue;
                }

                if (Distance(flat.x, flat.z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < 3.2f)
                {
                    continue;
                }

                if (Distance(flat.x, flat.z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < 2.4f)
                {
                    continue;
                }

                if (FootprintSits(flat.x, flat.z, yaw, length, width, 0.16f, out float groundY))
                {
                    site = new Vector3(flat.x, groundY + 0.02f, flat.z);
                    return true;
                }
            }

            site = Vector3.zero;
            return false;
        }

        static bool FootprintSits(float x, float z, float yaw, float length, float width, float maxDrop, out float groundY)
        {
            groundY = 0f;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            float hx = width * 0.46f;
            float hz = length * 0.46f;
            Vector3[] corners =
            {
                new Vector3(-hx, 0f, -hz),
                new Vector3(hx, 0f, -hz),
                new Vector3(hx, 0f, hz),
                new Vector3(-hx, 0f, hz)
            };
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 world = new Vector3(x, 0f, z) + (rotation * corners[i]);
                if (!SampleGround(world.x, world.z, out Vector3 ground, out Vector3 normal) || normal.y < 0.72f)
                {
                    return false;
                }

                lowest = Mathf.Min(lowest, ground.y);
                highest = Mathf.Max(highest, ground.y);
            }

            if (highest - lowest > maxDrop)
            {
                return false;
            }

            groundY = lowest;
            return true;
        }

        static bool SampleGround(float x, float z, out Vector3 point, out Vector3 normal)
        {
            point = Vector3.zero;
            normal = Vector3.up;
            Physics.SyncTransforms();
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 90f, z), Vector3.down, 140f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false;
            float highest = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].collider.gameObject.name != "CliffVisual")
                {
                    continue;
                }

                if (hits[i].point.y <= highest)
                {
                    continue;
                }

                highest = hits[i].point.y;
                point = hits[i].point;
                normal = hits[i].normal;
                if (normal.y < 0f)
                {
                    normal = -normal;
                }

                found = true;
            }

            return found;
        }

        static void SeatOnGround(Transform model, float groundY)
        {
            if (model == null)
            {
                return;
            }

            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            float lift = groundY - bounds.min.y;
            model.position += new Vector3(0f, lift, 0f);
        }

        static Material CanvasMaterial()
        {
            Material material = TexturedLit(
                "TentCanvas",
                CampRoot + "/Textures/cotton_jersey/cotton_jersey_diff_1k.jpg",
                CampRoot + "/Textures/cotton_jersey/cotton_jersey_nor_gl_1k.jpg",
                new Color(0.56f, 0.44f, 0.32f, 1f),
                0.08f,
                2.4f,
                true);
            Shader shader = Shader.Find("TheLastBeacon/TentCanvas");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Tent canvas shader was not found.");
            }

            material.shader = shader;
            material.SetColor("_BaseColor", new Color(0.56f, 0.44f, 0.32f, 1f));
            material.SetColor("_Stain", new Color(0.28f, 0.18f, 0.12f, 1f));
            material.SetFloat("_StainFloor", 21.95f);
            material.SetFloat("_StainRise", 1.7f);
            material.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material BarkMaterial()
        {
            return TexturedLit(
                "CampBark",
                CampRoot + "/Textures/rough_wood/rough_wood_diff_1k.jpg",
                CampRoot + "/Textures/rough_wood/rough_wood_nor_gl_1k.jpg",
                new Color(0.14f, 0.09f, 0.06f, 1f),
                0.16f,
                1.6f,
                false);
        }

        static Material FlameMaterial()
        {
            string folder = "Assets/_Project/Art/Environment/ForgottenShore/Materials";
            EnsureFolder(folder);
            string path = folder + "/CampfireFlame.mat";
            Shader shader = Shader.Find("TheLastBeacon/CampfireFlame");
            if (shader == null)
            {
                throw new System.InvalidOperationException("Campfire shader was not found.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = "CampfireFlame" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            Texture2D flame = AssetDatabase.LoadAssetAtPath<Texture2D>(CampRoot + "/Flame/flame.png");
            if (flame == null)
            {
                throw new System.InvalidOperationException("Flame texture is missing.");
            }

            material.SetTexture("_Flame", flame);
            material.SetColor("_Tint", new Color(1f, 0.46f, 0.1f, 1f));
            material.SetFloat("_Speed", 1.6f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material TexturedLit(
            string materialName,
            string albedoPath,
            string normalPath,
            Color tint,
            float smoothness,
            float tile,
            bool twoSided)
        {
            string folder = "Assets/_Project/Art/Environment/ForgottenShore/Materials";
            EnsureFolder(folder);
            string path = folder + "/" + materialName + ".mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new System.InvalidOperationException("URP Lit shader was not found.");
            }

            PrepareTexture(albedoPath, false);
            PrepareTexture(normalPath, true);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_BumpScale", 1f);
            material.SetTextureScale("_BaseMap", new Vector2(tile, tile));
            material.SetTextureScale("_BumpMap", new Vector2(tile, tile));
            material.SetFloat("_Cull", twoSided ? 0f : 2f);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareTexture(string path, bool normal)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("Texture is missing: " + path);
            }

            bool changed = false;
            TextureImporterType wanted = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != wanted)
            {
                importer.textureType = wanted;
                changed = true;
            }

            if (!normal && !importer.sRGBTexture)
            {
                importer.sRGBTexture = true;
                changed = true;
            }

            if (importer.maxTextureSize != 1024)
            {
                importer.maxTextureSize = 1024;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        static void HideChildRenderer(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                return;
            }

            MeshRenderer renderer = child.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        static void RetireChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                return;
            }

            MeshRenderer renderer = child.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }

            Collider[] colliders = child.GetComponents<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }

        static void StripColliders(GameObject model)
        {
            Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }
        }

        static void PlaceFirewood(Transform bonfire, string name, float yaw, float pitch, float length, float lift)
        {
            string assetPath = CampRoot + "/dead_tree_trunk/dead_tree_trunk_1k.gltf";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("Firewood model is missing: " + assetPath);
            }

            Transform existing = bonfire.Find(name);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject log = (GameObject)PrefabUtility.InstantiatePrefab(source, bonfire);
            log.name = name;
            log.transform.position = bonfire.position;
            log.transform.rotation = Quaternion.identity;
            log.transform.localScale = Vector3.one;
            StripColliders(log);
            if (!TryBounds(log, out Bounds bounds))
            {
                throw new System.InvalidOperationException(name + " has no renderer.");
            }

            float span = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            bool upright = bounds.size.y > Mathf.Max(bounds.size.x, bounds.size.z);
            log.transform.localScale = Vector3.one * (length / Mathf.Max(0.001f, span));
            Quaternion lay = upright ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            log.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, 0f) * lay;
            if (!TryBounds(log, out bounds))
            {
                throw new System.InvalidOperationException(name + " has no renderer.");
            }

            log.transform.position += new Vector3(bonfire.position.x - bounds.center.x, 0f, bonfire.position.z - bounds.center.z);
            SeatOnGround(log.transform, bonfire.position.y + lift);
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
                Object.DestroyImmediate(group.GetChild(i).gameObject);
            }

            return group;
        }

        static Mesh SaveMesh(string path, Mesh source)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(source, path);
                return source;
            }

            existing.Clear();
            existing.vertices = source.vertices;
            existing.triangles = source.triangles;
            existing.uv = source.uv;
            existing.normals = source.normals;
            existing.bounds = source.bounds;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(source);
            return existing;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(folder);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, leaf);
        }

        static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        static float Hash(int salt)
        {
            int n = (salt * 1103515245) + 12345;
            n = (n << 13) ^ n;
            int positive = (n * ((n * n * 15731) + 789221) + 1376312589) & 0x7fffffff;
            return positive / 2147483648f;
        }
    }
}
