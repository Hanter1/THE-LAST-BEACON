using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Visual rocks only. They sit beside the route and do not get colliders,
    /// so the walk mesh and the NavMesh stay the ones the player already uses.
    /// </summary>
    public static class ForgottenShoreRocks
    {
        const string Root = "Assets/_Project/Art/Environment/ForgottenShore/Rocks/Scanned";

        readonly struct Site
        {
            public readonly string Asset;
            public readonly string Name;
            public readonly float X;
            public readonly float Z;
            public readonly float Yaw;
            public readonly float Width;

            public readonly float FireGap;

            public Site(string asset, string name, float x, float z, float yaw, float width, float fireGap = 5.5f)
            {
                Asset = asset;
                Name = name;
                X = x;
                Z = z;
                Yaw = yaw;
                Width = width;
                FireGap = fireGap;
            }
        }

        static readonly Site[] Sites =
        {
            new Site("boulder_01", "LipWest", -9.2f, 13.5f, 25f, 2.4f),
            new Site("namaqualand_boulder_02", "RidgeWest", -12.4f, 26f, 35f, 3.4f),
            new Site("rock_09", "DropWest", -5.8f, 19.5f, 80f, 1.35f),
            new Site("stone_01", "PlateauEast", 11.2f, -6.5f, 50f, 0.95f),
            new Site("boulder_01", "LowerWest", -8.6f, 32f, 160f, 2.2f),
            new Site("rock_09", "BendEast", 10.2f, 9.2f, 120f, 1.45f),
            new Site("boulder_01", "EastShoulder", 13.4f, 5.5f, 40f, 2.0f),
            new Site("stone_01", "WestBend", -4.5f, 16.2f, 70f, 1.1f),
            new Site("rock_09", "FarWest", -13.2f, 9.5f, 15f, 1.6f),
            new Site("rock_09", "RimLeftA", -5.6f, 4.2f, 40f, 1.45f),
            new Site("stone_01", "RimLeftB", -6.6f, 4.8f, 130f, 1.15f),
            new Site("stone_01", "RimStoolA", 7.2f, 2.8f, 20f, 0.95f, 4f),
            new Site("rock_09", "RimStoolB", 7.6f, 4f, 140f, 0.8f, 4f)
        };

        public static int Dress()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            Transform environment = shore.transform.Find("Environment");
            MeshCollider probe = BeginProbe();
            try
            {
                HideSpheres(shore.transform);
                Transform group = ClearGroup(shore.transform, "ScannedRocks");
                if (environment != null && group.IsChildOf(environment))
                {
                    throw new System.InvalidOperationException("Scanned rocks must stay outside Environment.");
                }

                int placed = 0;
                for (int i = 0; i < Sites.Length; i++)
                {
                    if (Place(group, Sites[i]))
                    {
                        placed++;
                    }
                }

                placed += CoverBlockouts(group);
                return placed;
            }
            finally
            {
                if (probe != null)
                {
                    Object.DestroyImmediate(probe);
                }
            }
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

        static void HideSpheres(Transform shore)
        {
            Transform dressing = shore.Find("Dressing");
            if (dressing == null)
            {
                return;
            }

            for (int i = 0; i < dressing.childCount; i++)
            {
                Transform child = dressing.GetChild(i);
                if (!child.name.StartsWith("Boulder_"))
                {
                    continue;
                }

                Renderer renderer = child.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }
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

        static bool Place(Transform parent, Site site)
        {
            if (!Clear(site.X, site.Z, site.Width * 0.5f, site.FireGap))
            {
                return false;
            }

            if (!Sample(site.X, site.Z, out Vector3 ground, out Vector3 normal) || normal.y < 0.48f)
            {
                return false;
            }

            string path = Root + "/" + site.Asset + "/" + site.Asset + "_1k.gltf";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                throw new System.InvalidOperationException("Scanned rock is missing: " + path);
            }

            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            copy.name = site.Name;
            copy.transform.position = ground;
            copy.transform.rotation = Quaternion.Euler(0f, site.Yaw, 0f);
            copy.transform.localScale = Vector3.one;
            DropFlatCards(copy);
            Collider[] colliders = copy.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Object.DestroyImmediate(colliders[i]);
            }

            if (!TryBounds(copy, out Bounds bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            float span = Mathf.Max(bounds.size.x, bounds.size.z);
            if (span > 0.001f)
            {
                copy.transform.localScale = Vector3.one * (site.Width / span);
            }

            if (!TryBounds(copy, out bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            copy.transform.position += new Vector3(site.X - bounds.center.x, 0f, site.Z - bounds.center.z);
            if (!Sample(site.X, site.Z, out ground, out normal))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            if (!TryBounds(copy, out bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            float sink = bounds.size.y * 0.16f;
            copy.transform.position += new Vector3(0f, ground.y - bounds.min.y - sink, 0f);
            return true;
        }

        static void DropFlatCards(GameObject copy)
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Vector3 size = renderers[i].bounds.size;
                float wide = Mathf.Max(size.x, size.z);
                if (wide > 0.2f && size.y < wide * 0.08f)
                {
                    renderers[i].enabled = false;
                }
            }
        }

        static int CoverBlockouts(Transform group)
        {
            MeshCollider[] colliders = Object.FindObjectsByType<MeshCollider>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);
            int covered = 0;
            for (int i = 0; i < colliders.Length; i++)
            {
                string name = colliders[i].name;
                bool outcrop = name.StartsWith("Outcrop_");
                bool spire = name.StartsWith("Spire_");
                if (!outcrop && !spire)
                {
                    continue;
                }

                Renderer block = colliders[i].GetComponent<Renderer>();
                if (block != null)
                {
                    block.enabled = false;
                }

                Bounds box = colliders[i].bounds;
                float span = Mathf.Max(box.size.x, box.size.z);
                if (span < 0.4f)
                {
                    continue;
                }

                string asset = spire
                    ? "boulder_01"
                    : span >= 3f
                        ? (covered % 2 == 0 ? "boulder_01" : "rock_09")
                        : (covered % 2 == 0 ? "rock_09" : "stone_01");
                if (CoverOne(group, colliders[i].transform, "Cover_" + name, asset, box))
                {
                    covered++;
                }
            }

            return covered;
        }

        static bool CoverOne(Transform parent, Transform block, string name, string asset, Bounds box)
        {
            string path = Root + "/" + asset + "/" + asset + "_1k.gltf";
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                throw new System.InvalidOperationException("Scanned rock is missing: " + path);
            }

            GameObject copy = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            copy.name = name;
            copy.transform.position = box.center;
            copy.transform.rotation = Quaternion.Euler(0f, block.eulerAngles.y, 0f);
            copy.transform.localScale = Vector3.one;
            DropFlatCards(copy);
            Collider[] own = copy.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < own.Length; i++)
            {
                Object.DestroyImmediate(own[i]);
            }

            if (!TryBounds(copy, out Bounds bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            float modelSpan = Mathf.Max(bounds.size.x, bounds.size.z);
            float span = Mathf.Max(box.size.x, box.size.z);
            float uniform = span / Mathf.Max(0.001f, modelSpan);
            float vertical = box.size.y / Mathf.Max(0.001f, bounds.size.y * uniform);
            copy.transform.localScale = new Vector3(uniform, uniform * vertical, uniform);
            if (!TryBounds(copy, out bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            copy.transform.position += new Vector3(box.center.x - bounds.center.x, 0f, box.center.z - bounds.center.z);
            if (!TryBounds(copy, out bounds))
            {
                Object.DestroyImmediate(copy);
                return false;
            }

            copy.transform.position += new Vector3(0f, box.min.y - bounds.min.y, 0f);
            return true;
        }

        static bool Clear(float x, float z, float radius, float fireGap)
        {
            if (ForgottenShoreLayout.DistanceToPath(x, z, out _) < 3.6f + radius)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.CombatCenter.x, ForgottenShoreLayout.CombatCenter.z) < 17f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.BonfireFlat.x, ForgottenShoreLayout.BonfireFlat.z) < fireGap)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.PlayerFlat.x, ForgottenShoreLayout.PlayerFlat.z) < 4.5f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.EnemyFlat.x, ForgottenShoreLayout.EnemyFlat.z) < 6f)
            {
                return false;
            }

            if (Distance(x, z, ForgottenShoreLayout.LighthouseFlat.x, ForgottenShoreLayout.LighthouseFlat.z) < 10f)
            {
                return false;
            }

            if (x < -16f || x > 46f || z < -15f || z > 67f)
            {
                return false;
            }

            return true;
        }

        static bool Sample(float x, float z, out Vector3 point, out Vector3 normal)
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

        static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx;
            float dz = az - bz;
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }
    }
}
