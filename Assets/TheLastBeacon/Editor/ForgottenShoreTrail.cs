using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    public static class ForgottenShoreTrail
    {
        const string Art = "Assets/_Project/Art/Environment/ForgottenShore/";

        public static void Dress()
        {
            var shore = GameObject.Find("ForgottenShore");
            if (shore == null)
                return;
            var boulder = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Rocks/Boulder_CliffWest.asset");
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Art + "Wilds/CoastCliffStone.mat");
            var lantern = AssetDatabase.LoadAssetAtPath<GameObject>(
                Art + "Camp/wooden_lantern_01/wooden_lantern_01_1k.gltf");
            var glass = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/_Project/Art/ForgottenShore/Materials/Lantern.mat");
            if (boulder == null || stone == null || lantern == null || glass == null)
                throw new System.InvalidOperationException("Trail dressing assets are missing.");

            var previous = shore.transform.Find("DescentLandmarks");
            if (previous != null)
                Object.DestroyImmediate(previous.gameObject);
            var group = new GameObject("DescentLandmarks").transform;
            group.SetParent(shore.transform, false);

            var grit = shore.transform.Find("PathGrit");
            if (grit != null)
                grit.gameObject.SetActive(false);

            var path = ForgottenShoreLayout.Path;
            var random = new System.Random(124);
            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

            void Rock(Transform parent, Vector3 point, Vector3 scale, float yaw)
            {
                var item = new GameObject("Weathered stone");
                item.transform.SetParent(parent, false);
                item.transform.SetPositionAndRotation(point, Quaternion.Euler(0, yaw, 0));
                item.transform.localScale = scale;
                item.AddComponent<MeshFilter>().sharedMesh = boulder;
                item.AddComponent<MeshRenderer>().sharedMaterial = stone;
            }

            Vector3 Seat(Vector3 flat)
            {
                Vector3 p = ForgottenShoreLayout.Surface(flat.x, flat.z, 0f);
                if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
                    p.y = hit.point.y;
                return p;
            }

            // Uneven outcrops hug one shoulder at a time. Keep the worn center open.
            for (int i = 1; i < path.Length - 1; i++)
            {
                Vector3 tangent = Vector3.ProjectOnPlane(path[i + 1] - path[i], Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent);
                int side = i % 2 == 0 ? -1 : 1;
                for (int j = 0; j < 8; j++)
                {
                    Vector3 flat = Vector3.Lerp(path[i], path[i + 1], Range(.12f, .78f))
                        + right * (Range(2.55f, 3.95f) * side);
                    if (ForgottenShoreLayout.DistanceToPath(flat.x, flat.z, out _) < 2.4f)
                        continue;
                    float size = Range(.12f,.34f);
                    Rock(group, Seat(flat) - Vector3.up * (size * .40f),
                        new Vector3(size * Range(1.0f,1.6f), size * .58f, size), Range(0f,360f));
                }
            }

            for (int i = 1; i <= 5; i++)
            {
                Vector3 tangent = Vector3.ProjectOnPlane(path[i + 1] - path[i], Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, tangent);
                Vector3 basePoint = Seat(path[i] + tangent * 1.20f + right * (i % 2 == 0 ? 3.45f : -3.45f));
                if (ForgottenShoreLayout.DistanceToPath(basePoint.x, basePoint.z, out _) < 2.45f)
                    basePoint = Seat(path[i] - right * (i % 2 == 0 ? 3.75f : -3.75f));

                var marker = new GameObject("Waymarker " + (i - 1)).transform;
                marker.SetParent(group, false);
                marker.position = basePoint;
                Rock(marker, basePoint - Vector3.up * .20f, new Vector3(.58f,.33f,.53f), Range(0,360));
                Rock(marker, basePoint + Vector3.up * .32f, new Vector3(.45f,.23f,.39f), Range(0,360));
                Rock(marker, basePoint + Vector3.up * .69f, new Vector3(.32f,.16f,.27f), Range(0,360));

                // Set the lantern using its real mesh bounds, then seat it on the top stone.
                var lamp = (GameObject)PrefabUtility.InstantiatePrefab(lantern, marker);
                lamp.transform.localRotation = Quaternion.LookRotation(-tangent);
                var renderers = lamp.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                    bounds.Encapsulate(renderer.bounds);
                lamp.transform.localScale *= .43f / bounds.size.y;
                lamp.transform.position = basePoint + Vector3.up * .96f;
                bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    var mats = renderer.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                        if (mats[m] != null && mats[m].name.ToLowerInvariant().Contains("glass"))
                            mats[m] = glass;
                    renderer.sharedMaterials = mats;
                }
                lamp.transform.position += Vector3.up * (basePoint.y + .96f - bounds.min.y);
                var glow = new GameObject("Sheltered wick");
                glow.transform.SetParent(marker, false);
                glow.transform.position = basePoint + Vector3.up * 1.16f;
                var light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f,.62f,.33f);
                light.intensity = 1.25f;
                light.range = 3.6f;
            }
        }
    }
}
