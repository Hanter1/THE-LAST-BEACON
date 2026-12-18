using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Thickets, mossy rocks, and deadwood on the lower shore. Visual only:
    /// nothing here has a collider, and the group stays outside Environment
    /// so the play-time NavMesh never sees it.
    /// </summary>
    public static class ForgottenShoreWilds
    {
        const string Root = "Assets/_Project/Art/Environment/ForgottenShore/Wilds";

        public static string Dress()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            MeshCollider probe = BeginProbe();
            try
            {
                Transform group = ClearGroup(shore.transform, "Thickets");
                Transform environment = shore.transform.Find("Environment");
                if (environment != null && group.IsChildOf(environment))
                {
                    throw new System.InvalidOperationException("Thickets must stay outside Environment.");
                }

                int bushes = PlaceBushes(group);
                int rocks = PlaceMossRocks(group);
                int wood = PlaceDeadwood(group);
                int coast = PlaceCoast(group);
                MatteAllFoliage();
                return "bushes " + bushes + " rocks " + rocks + " wood " + wood + " coast " + coast;
            }
            finally
            {
                if (probe != null)
                {
                    Object.DestroyImmediate(probe);
                }
            }
        }

        public static string DressCliffs()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            MeshCollider probe = BeginProbe();
            try
            {
                Transform group = ClearGroup(shore.transform, "CoastCliffs");
                Transform environment = shore.transform.Find("Environment");
                if (environment != null && group.IsChildOf(environment))
                {
                    throw new System.InvalidOperationException("Coast cliffs must stay outside Environment.");
                }

                Material source = AssetDatabase.LoadAssetAtPath<Material>(Root + "/mountainside/mountainside_1k.gltf");
                cliffStone = AssetDatabase.LoadAssetAtPath<Material>(Root + "/CoastCliffStone.mat");
                if (cliffStone == null)
                {
                    cliffStone = new Material(source);
                    AssetDatabase.CreateAsset(cliffStone, Root + "/CoastCliffStone.mat");
                }

                cliffStone.name = "CoastCliffStone";
                cliffStone.SetColor("baseColorFactor", new Color(0.4f, 0.41f, 0.43f, 1f));
                cliffStone.SetTexture("metallicRoughnessTexture", null);
                cliffStone.SetFloat("roughnessFactor", 1f);
                cliffStone.SetFloat("metallicFactor", 0f);
                EditorUtility.SetDirty(cliffStone);
                AssetDatabase.SaveAssets();

                int placed = 0;
                placed += LineSide(group, new Vector3(-18f, 0f, -17f), new Vector3(48f, 0f, -17f), Vector3.back, 20000);
                placed += LineSide(group, new Vector3(48f, 0f, -17f), new Vector3(48f, 0f, 69f), Vector3.right, 21000);
                placed += LineSide(group, new Vector3(48f, 0f, 69f), new Vector3(-18f, 0f, 69f), Vector3.forward, 22000);
                placed += LineSide(group, new Vector3(-18f, 0f, 69f), new Vector3(-18f, 0f, -17f), Vector3.left, 23000);
                return "cliffs " + placed;
            }
            finally
            {
                if (probe != null)
                {
                    Object.DestroyImmediate(probe);
                }
            }
        }

        static int LineSide(Transform group, Vector3 from, Vector3 to, Vector3 outward, int salt)
        {
            const float segment = 7.5f;
            const float bottom = -3.5f;
            const float inset = 0.6f;
            Vector3 along = (to - from).normalized;
            float length = Vector3.Distance(from, to);
            int count = Mathf.CeilToInt(length / segment) + 1;
            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                salt++;
                float t = (i * segment) + ((Hash(salt) - 0.5f) * 1.6f);
                Vector3 mid = from + (along * t);
                float top = float.NegativeInfinity;
                for (int s = -1; s <= 1; s++)
                {
                    for (int d = 0; d < 2; d++)
                    {
                        Vector3 inside = mid + (along * (s * 4.5f)) - (outward * (d == 0 ? 1.2f : 3.6f));
                        if (SampleGround(inside.x, inside.z, out Vector3 hit, out _))
                        {
                            top = Mathf.Max(top, hit.y);
                        }
                    }
                }

                if (float.IsNegativeInfinity(top))
                {
                    top = 2f;
                }

                float crag = Hash(salt + 1);
                top += 0.35f + (crag * crag * 3.2f);
                GameObject copy = Spawn(group, "Cliff_" + salt, "mountainside", -1);
                if (copy == null)
                {
                    continue;
                }

                float yaw = Quaternion.LookRotation(outward).eulerAngles.y + CliffFacing + ((Hash(salt + 2) - 0.5f) * 8f);
                copy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (!TryBounds(copy, out Bounds bounds))
                {
                    Object.DestroyImmediate(copy);
                    continue;
                }

                float wide = 10.5f + (Hash(salt + 3) * 2.5f);
                float flat = wide / 10.2f;
                float tall = (top - bottom) / Mathf.Max(0.001f, bounds.size.y);
                copy.transform.localScale = new Vector3(flat, tall, flat * (1f + (Hash(salt + 4) * 1.1f)));
                TryBounds(copy, out bounds);

                Vector3 extent = bounds.extents;
                float back = Vector3.Dot(bounds.center, outward) - Mathf.Abs(Vector3.Dot(extent, new Vector3(Mathf.Abs(outward.x), 0f, Mathf.Abs(outward.z))));
                float wall = Vector3.Dot(from, outward) - inset;
                Vector3 shift = outward * (wall - back);
                Vector3 slide = along * (Vector3.Dot(mid, along) - Vector3.Dot(bounds.center, along));
                copy.transform.position += shift + slide + new Vector3(0f, bottom - bounds.min.y, 0f);
                Paint(group, copy.name, cliffStone);
                placed++;
            }

            return placed;
        }

        const float CliffFacing = 0f;
        static Material cliffStone;

        /// <summary>
        /// Swaps every glTF foliage material on the island for a matte cutout
        /// copy. The shared glTF materials stay untouched.
        /// </summary>
        public static string MatteAllFoliage()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            string folder = Root + "/Matte";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Root, "Matte");
            }

            var copies = new System.Collections.Generic.Dictionary<Material, Material>();
            int swapped = 0;
            Renderer[] renderers = shore.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                bool changed = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    if (source == null || !AssetDatabase.GetAssetPath(source).EndsWith(".gltf")
                        || !TryFoliageTint(source.name, out Color tint))
                    {
                        continue;
                    }

                    if (!copies.TryGetValue(source, out Material copy))
                    {
                        copy = MatteCopy(source, folder + "/" + source.name + ".mat", tint);
                        copies[source] = copy;
                    }

                    materials[m] = copy;
                    changed = true;
                }

                if (changed)
                {
                    renderers[i].sharedMaterials = materials;
                    swapped++;
                }
            }

            Material shrub = AssetDatabase.LoadAssetAtPath<Material>(Root + "/ThicketShrub.mat");
            if (shrub != null)
            {
                Cutout(shrub);
                EditorUtility.SetDirty(shrub);
            }

            AssetDatabase.SaveAssets();
            return "foliage " + swapped + " materials " + copies.Count;
        }

        static bool TryFoliageTint(string name, out Color tint)
        {
            string lower = name.ToLowerInvariant();
            if (lower.Contains("dry_branches"))
            {
                tint = new Color(0.62f, 0.58f, 0.52f, 1f);
            }
            else if (lower.Contains("grass"))
            {
                tint = new Color(0.78f, 0.8f, 0.52f, 1f);
            }
            else if (lower.Contains("fern"))
            {
                tint = new Color(0.6f, 0.68f, 0.42f, 1f);
            }
            else if (lower.Contains("shrub"))
            {
                tint = new Color(0.44f, 0.5f, 0.3f, 1f);
            }
            else if (lower.Contains("twig") || lower.Contains("branches") || lower.Contains("needle"))
            {
                tint = new Color(0.5f, 0.56f, 0.42f, 1f);
            }
            else
            {
                tint = Color.white;
                return false;
            }

            return true;
        }

        static Material MatteCopy(Material source, string path, Color tint)
        {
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

            material.name = source.name + "_Matte";
            material.SetColor("baseColorFactor", tint);
            material.SetFloat("roughnessFactor", 1f);
            material.SetFloat("metallicFactor", 0f);
            material.SetTexture("metallicRoughnessTexture", null);
            material.SetTexture("normalTexture", null);
            if (source.GetFloat("_Surface") > 0.5f || source.GetFloat("_AlphaClip") > 0.5f)
            {
                Cutout(material);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        static void Cutout(Material material)
        {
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
        }

        static Material MatteFoliage(string asset, string name, Color tint)
        {
            string path = Root + "/" + name + ".mat";
            Material source = AssetDatabase.LoadAssetAtPath<Material>(Root + "/" + asset + "/" + asset + "_1k.gltf");
            if (source == null)
            {
                throw new System.InvalidOperationException("Foliage material is missing: " + asset);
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
            material.SetColor("baseColorFactor", tint);
            material.SetFloat("roughnessFactor", 1f);
            material.SetFloat("metallicFactor", 0f);
            material.SetTexture("metallicRoughnessTexture", null);
            material.SetTexture("normalTexture", null);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        static void Paint(Transform group, string name, Material material)
        {
            Transform placed = group.Find(name);
            if (placed == null)
            {
                return;
            }

            Renderer[] renderers = placed.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterial = material;
            }
        }

        static int PlaceBushes(Transform group)
        {
            Material leaves = MatteFoliage("shrub_02", "ThicketShrub", new Color(0.44f, 0.5f, 0.3f, 1f));
            int placed = 0;
            int salt = 9000;
            const float step = 3.4f;
            for (float z = ForgottenShoreLayout.MinZ; z <= ForgottenShoreLayout.MaxZ; z += step)
            {
                for (float x = ForgottenShoreLayout.MinX; x <= ForgottenShoreLayout.MaxX; x += step)
                {
                    salt++;
                    float px = x + ((Hash(salt) - 0.5f) * 2.2f);
                    float pz = z + ((Hash(salt + 1) - 0.5f) * 2.2f);
                    float cluster = Cluster(px, pz);
                    if (cluster < 0.55f || Hash(salt + 2) > Mathf.InverseLerp(0.55f, 0.75f, cluster) + 0.25f)
                    {
                        continue;
                    }

                    float height = 1.15f + (Hash(salt + 3) * 0.75f);
                    if (Place(group, "Bush_" + salt, "shrub_02", (int)(Hash(salt + 4) * 4f), px, pz, Hash(salt + 5) * 360f, height, 0f, 1.1f, 0.84f, 0.06f))
                    {
                        Paint(group, "Bush_" + salt, leaves);
                        placed++;
                    }
                }
            }

            return placed;
        }

        static int PlaceMossRocks(Transform group)
        {
            int placed = 0;
            int salt = 12000;
            const float step = 5.2f;
            for (float z = ForgottenShoreLayout.MinZ; z <= ForgottenShoreLayout.MaxZ; z += step)
            {
                for (float x = ForgottenShoreLayout.MinX; x <= ForgottenShoreLayout.MaxX; x += step)
                {
                    salt++;
                    float px = x + ((Hash(salt) - 0.5f) * 3.4f);
                    float pz = z + ((Hash(salt + 1) - 0.5f) * 3.4f);
                    float scatter = Mathf.PerlinNoise((px * 0.07f) + 31.3f, (pz * 0.07f) + 8.9f);
                    if (scatter < 0.56f || Hash(salt + 2) > 0.55f)
                    {
                        continue;
                    }

                    bool first = Hash(salt + 3) < 0.5f;
                    string asset = first ? "rock_moss_set_01" : "rock_moss_set_02";
                    int variant = (int)(Hash(salt + 4) * (first ? 6f : 7f));
                    float width = 1.1f + (Hash(salt + 5) * 1.6f);
                    if (Place(group, "MossRock_" + salt, asset, variant, px, pz, Hash(salt + 6) * 360f, 0f, width, 1.4f, 0.7f, 0.18f))
                    {
                        placed++;
                    }
                }
            }

            return placed;
        }

        static int PlaceDeadwood(Transform group)
        {
            int placed = 0;
            int logs = 0;
            int stumps = 0;
            int salt = 15000;
            for (int attempt = 0; attempt < 900 && placed < 16; attempt++)
            {
                salt++;
                float px = Mathf.Lerp(ForgottenShoreLayout.MinX, ForgottenShoreLayout.MaxX, Hash(salt));
                float pz = Mathf.Lerp(ForgottenShoreLayout.MinZ, ForgottenShoreLayout.MaxZ, Hash(salt + 1));
                if (Cluster(px, pz) < 0.5f)
                {
                    continue;
                }

                float yaw = Hash(salt + 2) * 360f;
                bool done;
                if (logs < 4)
                {
                    done = Place(group, "Log_" + salt, "dead_tree_trunk_02", -1, px, pz, yaw, 0f, 3.2f + (Hash(salt + 3) * 1.2f), 2.4f, 0.9f, 0.12f);
                    if (done)
                    {
                        logs++;
                    }
                }
                else if (stumps < 4)
                {
                    done = Place(group, "Stump_" + salt, "tree_stump_01", -1, px, pz, yaw, 0f, 1.1f + (Hash(salt + 3) * 0.5f), 1f, 0.88f, 0.08f);
                    if (done)
                    {
                        stumps++;
                    }
                }
                else
                {
                    done = Place(group, "Branches_" + salt, "dry_branches_medium_01", -1, px, pz, yaw, 0f, 1.3f, 0.8f, 0.88f, 0.02f);
                }

                if (done)
                {
                    placed++;
                }
            }

            return placed;
        }

        static int PlaceCoast(Transform group)
        {
            Vector3[] sites =
            {
                new Vector3(-40f, -1.9f, 34f)
            };
            float[] yaws = { 70f };
            Material wet = AssetDatabase.LoadAssetAtPath<Material>(Root + "/CoastRocksWet.mat");
            Material source = AssetDatabase.LoadAssetAtPath<Material>(Root + "/coast_rocks_01/coast_rocks_01_1k.gltf");
            if (wet == null)
            {
                wet = new Material(source);
                AssetDatabase.CreateAsset(wet, Root + "/CoastRocksWet.mat");
            }

            wet.name = "CoastRocksWet";
            wet.SetColor("baseColorFactor", new Color(0.5f, 0.52f, 0.55f, 1f));
            EditorUtility.SetDirty(wet);
            AssetDatabase.SaveAssets();
            int placed = 0;
            for (int i = 0; i < sites.Length; i++)
            {
                if (SampleGround(sites[i].x, sites[i].z, out Vector3 ground, out _) && ground.y > -0.5f)
                {
                    continue;
                }

                GameObject copy = Spawn(group, "CoastRocks_" + i, "coast_rocks_01", -1);
                if (copy == null)
                {
                    continue;
                }

                copy.transform.rotation = Quaternion.Euler(0f, yaws[i], 0f);
                copy.transform.localScale = Vector3.one * 0.8f;
                if (!TryBounds(copy, out Bounds bounds))
                {
                    Object.DestroyImmediate(copy);
                    continue;
                }

                copy.transform.position += new Vector3(sites[i].x - bounds.center.x, sites[i].y - bounds.min.y, sites[i].z - bounds.center.z);
                Paint(group, copy.name, wet);
                placed++;
            }

            return placed;
        }

        static bool Place(
            Transform group,
            string name,
            string asset,
            int variant,
            float x,
            float z,
            float yaw,
            float height,
            float width,
            float radius,
            float minNormal,
            float sink)
        {
            if (!Clear(x, z, radius))
            {
                return false;
            }

            if (!SampleGround(x, z, out Vector3 ground, out Vector3 normal) || normal.y < minNormal)
            {
                return false;
            }

            if (ground.y < 0.4f || ground.y > 20.6f)
            {
                return false;
            }

            GameObject copy = Spawn(group, name, asset, variant);
            if (copy == null)
            {
                return false;
            }

            copy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (!TryBounds(copy, out Bounds bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            float scale = height > 0.01f
                ? height / Mathf.Max(0.001f, bounds.size.y)
                : width / Mathf.Max(0.001f, Mathf.Max(bounds.size.x, bounds.size.z));
            copy.transform.localScale = Vector3.one * scale;
            TryBounds(copy, out bounds);
            copy.transform.position += new Vector3(x - bounds.center.x, 0f, z - bounds.center.z);
            TryBounds(copy, out bounds);

            float lowest = float.PositiveInfinity;
            float highest = float.NegativeInfinity;
            Vector2[] corners =
            {
                new Vector2(bounds.min.x, bounds.min.z), new Vector2(bounds.max.x, bounds.min.z),
                new Vector2(bounds.min.x, bounds.max.z), new Vector2(bounds.max.x, bounds.max.z),
                new Vector2(x, z)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                if (!SampleGround(corners[i].x, corners[i].y, out Vector3 hit, out _))
                {
                    Object.DestroyImmediate(copy);
                    return false;
                }

                lowest = Mathf.Min(lowest, hit.y);
                highest = Mathf.Max(highest, hit.y);
            }

            if (highest - lowest > Mathf.Max(0.35f, bounds.size.y * 0.45f))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            copy.transform.position += new Vector3(0f, lowest - bounds.min.y - (bounds.size.y * sink), 0f);
            return true;
        }

        static GameObject Spawn(Transform group, string name, string asset, int variant)
        {
            string path = Root + "/" + asset + "/" + asset + "_1k.gltf";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                throw new System.InvalidOperationException("Wild model is missing: " + path);
            }

            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(source, group);
            copy.name = name;
            copy.transform.position = Vector3.zero;
            copy.transform.rotation = Quaternion.identity;
            copy.transform.localScale = Vector3.one;
            Collider[] colliders = copy.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>(true);
            if (variant >= 0 && renderers.Length > 1)
            {
                int keep = variant % renderers.Length;
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].enabled = i == keep;
                }
            }

            return copy;
        }

        static bool Clear(float x, float z, float radius)
        {
            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 3.4f + radius)
            {
                return false;
            }

            if (ForgottenShoreLayout.CombatBowlWeight(x, z) > 0.02f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z) < 6f + radius)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z) < 7f + radius)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < 5f + radius)
            {
                return false;
            }

            return Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) >= 4f + radius;
        }

        static float Cluster(float x, float z)
        {
            return Mathf.PerlinNoise((x * 0.09f) + 13.7f, (z * 0.09f) + 4.1f);
        }

        static MeshCollider BeginProbe()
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

            MeshCollider collider = visual.AddComponent<MeshCollider>();
            collider.sharedMesh = visual.GetComponent<MeshFilter>().sharedMesh;
            collider.convex = false;
            Physics.SyncTransforms();
            return collider;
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
                if (hits[i].collider == null || hits[i].collider.gameObject.name != "CliffVisual" || hits[i].point.y <= highest)
                {
                    continue;
                }

                highest = hits[i].point.y;
                point = hits[i].point;
                normal = hits[i].normal.y < 0f ? -hits[i].normal : hits[i].normal;
                found = true;
            }

            return found;
        }

        static bool TryBounds(GameObject copy, out Bounds bounds)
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

        static float Hash(int salt)
        {
            float value = Mathf.Sin(salt * 12.9898f) * 43758.5453f;
            return value - Mathf.Floor(value);
        }

        static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
