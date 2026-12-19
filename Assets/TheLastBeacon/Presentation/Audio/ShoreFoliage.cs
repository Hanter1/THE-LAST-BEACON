using System.Collections.Generic;
using UnityEngine;

namespace TheLastBeacon.Presentation.Audio
{
    public enum FoliageKind
    {
        None,
        Grass,
        Bush
    }

    /// <summary>
    /// Where a body brushes through plants on the island, read once from the dressed scene:
    /// the bushes under Thickets and the grass clumps under LowShore. Each plant is a flat
    /// circle around its renderers. It only answers questions and changes nothing in the scene.
    /// </summary>
    public sealed class ShoreFoliage
    {
        const float BushReach = 0.75f;
        const float GrassReach = 0.8f;
        const float HeightReach = 1.5f;

        readonly List<Plant> _plants = new List<Plant>();

        public int Count
        {
            get { return _plants.Count; }
        }

        /// <summary>Null when the scene has no plants to brush through.</summary>
        public static ShoreFoliage Collect()
        {
            var foliage = new ShoreFoliage();
            foliage.Add("Thickets", "Bush", FoliageKind.Bush, BushReach);
            foliage.Add("LowShore", "Meadow", FoliageKind.Grass, GrassReach);
            return foliage._plants.Count > 0 ? foliage : null;
        }

        /// <summary>The densest plant the point stands in: a bush over grass.</summary>
        public FoliageKind At(Vector3 point)
        {
            FoliageKind found = FoliageKind.None;
            for (int i = 0; i < _plants.Count; i++)
            {
                Plant plant = _plants[i];
                if (plant.Kind <= found || Mathf.Abs(point.y - plant.Center.y) > HeightReach)
                {
                    continue;
                }

                float x = point.x - plant.Center.x;
                float z = point.z - plant.Center.z;
                if ((x * x) + (z * z) <= plant.RadiusSquared)
                {
                    found = plant.Kind;
                    if (found == FoliageKind.Bush)
                    {
                        break;
                    }
                }
            }

            return found;
        }

        void Add(string rootName, string prefix, FoliageKind kind, float reach)
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
            {
                return;
            }

            foreach (Transform child in root.transform)
            {
                if (!child.name.StartsWith(prefix))
                {
                    continue;
                }

                Renderer[] renderers = child.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                {
                    continue;
                }

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                float radius = Mathf.Max(bounds.extents.x, bounds.extents.z) * reach;
                _plants.Add(new Plant(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z), radius * radius, kind));
            }
        }

        readonly struct Plant
        {
            public Plant(Vector3 center, float radiusSquared, FoliageKind kind)
            {
                Center = center;
                RadiusSquared = radiusSquared;
                Kind = kind;
            }

            public Vector3 Center { get; }

            public float RadiusSquared { get; }

            public FoliageKind Kind { get; }
        }
    }
}
