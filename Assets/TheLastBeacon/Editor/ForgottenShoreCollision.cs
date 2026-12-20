using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    public static class ForgottenShoreCollision
    {
        public static void Apply()
        {
            var shore = GameObject.Find("ForgottenShore");
            var visual = GameObject.Find("CliffVisual");
            var terrain = GameObject.Find("CliffSurface");
            if (shore == null || visual == null || terrain == null)
                return;

            // CliffVisual has the finished path tread and arena floor. Use it for
            // physics too, including the runtime NavMesh built from colliders.
            terrain.GetComponent<MeshCollider>().sharedMesh = visual.GetComponent<MeshFilter>().sharedMesh;
            var fallZone = GameObject.Find("FallZone")?.GetComponent<BoxCollider>();
            if (fallZone != null)
                fallZone.size = new Vector3(360f, fallZone.size.y, 360f);
            foreach (var filter in shore.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.name.StartsWith("Cover_Outcrop_", System.StringComparison.Ordinal)
                    && filter.name != "Masonry backing" && filter.name != "Upper masonry")
                    continue;
                if (!filter.TryGetComponent<MeshCollider>(out var collider))
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }
        }
    }
}
