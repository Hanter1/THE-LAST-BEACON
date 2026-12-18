using TheLastBeacon.Presentation.Audio;
using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Bakes what lies underfoot on the island for step sounds, read from the visible
    /// ground: the painted path, steep rock faces, and the lighthouse plinth. Also sets
    /// the import settings of the character clips. Nothing here touches colliders or the NavMesh.
    /// </summary>
    public static class ForgottenShoreFootsteps
    {
        const string MapPath = "Assets/_Project/Audio/ForgottenShore/ShoreSurfaceMap.asset";
        const string ClipRoot = "Assets/TheLastBeacon/Audio/Characters/Resources/CharacterAudio";
        const float Cell = 0.5f;
        const float MinX = -24f;
        const float MaxX = 54f;
        const float MinZ = -22f;
        const float MaxZ = 75f;
        const float PathThreshold = 0.55f;
        const float RockSlope = 0.72f;

        public static string Dress()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            PrepareImports();
            ShoreSurfaceMap map = Bake(out int paths, out int stones);

            Transform holder = shore.transform.Find("FootSurfaces");
            if (holder == null)
            {
                holder = new GameObject("FootSurfaces").transform;
                holder.SetParent(shore.transform, false);
            }

            ShoreSurface surface = holder.GetComponent<ShoreSurface>();
            if (surface == null)
            {
                surface = holder.gameObject.AddComponent<ShoreSurface>();
            }

            var serialized = new SerializedObject(surface);
            serialized.FindProperty("_map").objectReferenceValue = map;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return "path cells " + paths + " stone cells " + stones;
        }

        static ShoreSurfaceMap Bake(out int paths, out int stones)
        {
            GameObject visual = GameObject.Find("CliffVisual");
            if (visual == null)
            {
                throw new System.InvalidOperationException("CliffVisual is missing.");
            }

            Mesh mesh = visual.GetComponent<MeshFilter>().sharedMesh;
            Color[] colors = mesh.colors;
            int[] triangles = mesh.triangles;
            if (colors.Length != mesh.vertexCount)
            {
                throw new System.InvalidOperationException("CliffVisual has no vertex colours.");
            }

            var probe = new GameObject("FootSurfaceProbe");
            probe.hideFlags = HideFlags.HideAndDontSave;
            probe.transform.SetPositionAndRotation(visual.transform.position, visual.transform.rotation);
            probe.transform.localScale = visual.transform.lossyScale;
            MeshCollider collider = probe.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            Physics.SyncTransforms();

            Bounds plinth = new Bounds(Vector3.zero, Vector3.zero);
            GameObject plinthObject = GameObject.Find("Plinth");
            Collider plinthCollider = plinthObject != null ? plinthObject.GetComponent<Collider>() : null;
            if (plinthCollider != null)
            {
                plinth = plinthCollider.bounds;
                plinth.Expand(new Vector3(0.6f, 0f, 0.6f));
            }

            int width = Mathf.CeilToInt((MaxX - MinX) / Cell);
            int height = Mathf.CeilToInt((MaxZ - MinZ) / Cell);
            var cells = new byte[width * height];
            paths = 0;
            stones = 0;
            try
            {
                for (int z = 0; z < height; z++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        float wx = MinX + ((x + 0.5f) * Cell);
                        float wz = MinZ + ((z + 0.5f) * Cell);
                        FootSurface kind = FootSurface.Earth;
                        if (plinthCollider != null && wx > plinth.min.x && wx < plinth.max.x && wz > plinth.min.z && wz < plinth.max.z)
                        {
                            kind = FootSurface.Stone;
                        }
                        else if (collider.Raycast(new Ray(new Vector3(wx, 120f, wz), Vector3.down), out RaycastHit hit, 240f))
                        {
                            int t = hit.triangleIndex * 3;
                            Vector3 b = hit.barycentricCoordinate;
                            float red = (colors[triangles[t]].r * b.x) + (colors[triangles[t + 1]].r * b.y) + (colors[triangles[t + 2]].r * b.z);
                            if (Mathf.Abs(hit.normal.y) < RockSlope)
                            {
                                kind = FootSurface.Stone;
                            }
                            else if (1f - red > PathThreshold)
                            {
                                kind = FootSurface.Path;
                            }
                        }

                        if (kind == FootSurface.Path)
                        {
                            paths++;
                        }
                        else if (kind == FootSurface.Stone)
                        {
                            stones++;
                        }

                        cells[(z * width) + x] = (byte)kind;
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }

            ShoreSurfaceMap map = AssetDatabase.LoadAssetAtPath<ShoreSurfaceMap>(MapPath);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<ShoreSurfaceMap>();
                AssetDatabase.CreateAsset(map, MapPath);
            }

            map.Fill(new Vector2(MinX, MinZ), Cell, width, height, cells);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
            return map;
        }

        static void PrepareImports()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { ClipRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.forceToMono = true;
                importer.loadInBackground = false;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
