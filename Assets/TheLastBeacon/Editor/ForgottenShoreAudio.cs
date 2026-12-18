using TheLastBeacon.Presentation.World;
using UnityEditor;
using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Island ambience: a wind bed, surf beds around the cliffs, the bonfire crackle,
    /// and wave crashes picked near the listener. Sound only, under ForgottenShore/Ambience,
    /// outside Environment, with no colliders.
    /// </summary>
    public static class ForgottenShoreAudio
    {
        const string Root = "Assets/_Project/Audio/ForgottenShore";
        const float MinX = -18f;
        const float MaxX = 48f;
        const float MinZ = -17f;
        const float MaxZ = 69f;
        const float SeaOffset = 2.5f;
        const float SurfHeight = -0.8f;

        public static string Dress()
        {
            GameObject shore = GameObject.Find("ForgottenShore");
            if (shore == null)
            {
                throw new System.InvalidOperationException("ForgottenShore root is missing.");
            }

            PrepareImports();
            AudioClip wind = Load("WindBed.wav");
            AudioClip surf = Load("SurfBed.wav");
            AudioClip fire = Load("FireLoop.wav");
            AudioClip[] waves = { Load("WaveCrash_1.wav"), Load("WaveCrash_2.wav"), Load("WaveCrash_3.wav"), Load("WaveCrash_4.wav") };
            AudioClip[] gusts = { Load("Gust_1.ogg"), Load("Gust_2.ogg") };

            Transform group = shore.transform.Find("Ambience");
            if (group != null)
            {
                Object.DestroyImmediate(group.gameObject);
            }

            group = new GameObject("Ambience").transform;
            group.SetParent(shore.transform, false);
            Transform environment = shore.transform.Find("Environment");
            if (environment != null && group.IsChildOf(environment))
            {
                throw new System.InvalidOperationException("Ambience must stay outside Environment.");
            }

            AudioSource windBed = group.gameObject.AddComponent<AudioSource>();
            Loop(windBed, wind, 0.3f, 1f);
            windBed.spatialBlend = 0f;

            Vector3[] beds =
            {
                Edge(0.0f), Edge(0.125f), Edge(0.25f), Edge(0.375f),
                Edge(0.5f), Edge(0.625f), Edge(0.75f), Edge(0.875f)
            };
            for (int i = 0; i < beds.Length; i++)
            {
                AudioSource bed = new GameObject("SurfBed_" + i).AddComponent<AudioSource>();
                bed.transform.SetParent(group, false);
                bed.transform.position = beds[i];
                Loop(bed, surf, 0.55f, 0.92f + (i * 0.019f));
                Spatial(bed, 10f, 75f);
            }

            GameObject bonfire = GameObject.Find("Bonfire");
            if (bonfire == null)
            {
                throw new System.InvalidOperationException("Bonfire is missing.");
            }

            AudioSource crackle = new GameObject("FireCrackle").AddComponent<AudioSource>();
            crackle.transform.SetParent(group, false);
            crackle.transform.position = bonfire.transform.position + (Vector3.up * 0.4f);
            Loop(crackle, fire, 0.7f, 1f);
            Spatial(crackle, 1.8f, 16f);

            var points = new Transform[16];
            for (int i = 0; i < points.Length; i++)
            {
                Transform point = new GameObject("SurfPoint_" + i).transform;
                point.SetParent(group, false);
                point.position = Edge((i + 0.5f) / points.Length);
                points[i] = point;
            }

            ShoreAmbience ambience = group.gameObject.AddComponent<ShoreAmbience>();
            var serialized = new SerializedObject(ambience);
            SetArray(serialized.FindProperty("_waves"), waves);
            SetArray(serialized.FindProperty("_gusts"), gusts);
            SetArray(serialized.FindProperty("_surfPoints"), points);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            int colliders = group.GetComponentsInChildren<Collider>(true).Length;
            return "beds " + beds.Length + " points " + points.Length + " colliders " + colliders;
        }

        static Vector3 Edge(float t)
        {
            float width = MaxX - MinX;
            float depth = MaxZ - MinZ;
            float perimeter = 2f * (width + depth);
            float d = Mathf.Repeat(t, 1f) * perimeter;
            if (d < width)
            {
                return new Vector3(MinX + d, SurfHeight, MinZ - SeaOffset);
            }

            d -= width;
            if (d < depth)
            {
                return new Vector3(MaxX + SeaOffset, SurfHeight, MinZ + d);
            }

            d -= depth;
            if (d < width)
            {
                return new Vector3(MaxX - d, SurfHeight, MaxZ + SeaOffset);
            }

            d -= width;
            return new Vector3(MinX - SeaOffset, SurfHeight, MaxZ - d);
        }

        static void Loop(AudioSource source, AudioClip clip, float volume, float pitch)
        {
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.volume = volume;
            source.pitch = pitch;
            source.dopplerLevel = 0f;
        }

        static void Spatial(AudioSource source, float min, float max)
        {
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = min;
            source.maxDistance = max;
            source.spread = 60f;
        }

        static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        static AudioClip Load(string name)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/" + name);
            if (clip == null)
            {
                throw new System.InvalidOperationException("Audio clip is missing: " + name);
            }

            return clip;
        }

        static void PrepareImports()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { Root });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    continue;
                }

                bool bed = path.Contains("Bed") || path.Contains("Loop");
                importer.forceToMono = true;
                importer.loadInBackground = true;
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = bed ? 0.55f : 0.7f;
                settings.loadType = bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
        }
    }
}
