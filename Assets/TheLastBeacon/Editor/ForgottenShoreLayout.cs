using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Metres and the height of the Forgotten Shore greybox.
    /// The walkable core is a descending shore. Cliffs are the outer drops.
    /// </summary>
    public static class ForgottenShoreLayout
    {
        public const float MinX = -28f;
        public const float MaxX = 56f;
        public const float MinZ = -24f;
        public const float MaxZ = 78f;
        public const float Step = 1.25f;

        public static readonly Vector3[] Path =
        {
            new Vector3(0f, 22f, 2f),
            new Vector3(0f, 22f, 8f),
            new Vector3(7f, 17.5f, 14f),
            new Vector3(3f, 13f, 22f),
            new Vector3(12f, 8.5f, 30f),
            new Vector3(20f, 5f, 34f),
            new Vector3(28f, 3.2f, 30f)
        };

        public static Vector3 PlayerFlat
        {
            get { return new Vector3(0f, 0f, -1f); }
        }

        public static Vector3 EnemyFlat
        {
            get { return new Vector3(29f, 0f, 26f); }
        }

        public static Vector3 BonfireFlat
        {
            get { return new Vector3(3.2f, 0f, 4.2f); }
        }

        public static Vector3 LighthouseFlat
        {
            get { return new Vector3(3f, 0f, 58f); }
        }

        public static Vector3 CombatCenter
        {
            get { return new Vector3(30f, 3.2f, 22f); }
        }

        public static Vector3 Surface(float x, float z, float lift)
        {
            return new Vector3(x, Height(x, z) + lift, z);
        }

        public static float Height(float x, float z)
        {
            if (OnRim(x, z))
            {
                return RawHeight(x, z);
            }

            float center = RawHeight(x, z);
            float sum = center;
            sum += SampleAwayFromRim(x + 1.6f, z, center);
            sum += SampleAwayFromRim(x - 1.6f, z, center);
            sum += SampleAwayFromRim(x, z + 1.6f, center);
            sum += SampleAwayFromRim(x, z - 1.6f, center);
            return sum / 5f;
        }

        static float SampleAwayFromRim(float x, float z, float fallback)
        {
            if (OnRim(x, z))
            {
                return fallback;
            }

            return RawHeight(x, z);
        }

        static bool OnRim(float x, float z)
        {
            return x < -16.75f || x > 47f || z < -16.5f || z > 68.5f;
        }

        static float RawHeight(float x, float z)
        {
            float distance = DistanceToPath(x, z, out float pathHeight);
            float pathWeight = 0f;
            if (distance < 2.8f)
            {
                pathWeight = 1f;
            }
            else if (distance < 8f)
            {
                pathWeight = 1f - ((distance - 2.8f) / 5.2f);
            }

            float plateau = Ellipse(x, z, 0f, 1f, 13f, 15f);
            float combat = Ellipse(x, z, 30f, 22f, 11f, 11f);
            float along = Mathf.Clamp01((z + 4f) / 48f);
            float macro = Mathf.Lerp(20f, 4f, along);
            float noise = Fbm(x * 0.045f, z * 0.045f);
            float height = macro + ((noise - 0.5f) * 3.2f);
            height = Mathf.Lerp(height, pathHeight, pathWeight);
            height = Mathf.Lerp(height, 22f, plateau);
            height = Mathf.Lerp(height, 3.2f, combat);

            height = ApplyRim(height, Mathf.InverseLerp(-16.75f, -18f, x));
            height = ApplyRim(height, Mathf.InverseLerp(47f, 48.25f, x));
            height = ApplyRim(height, Mathf.InverseLerp(-16.5f, -17.75f, z));
            height = ApplyRim(height, Mathf.InverseLerp(68.5f, 69.75f, z));
            return height;
        }

        public static float DistanceToPath(float x, float z, out float pathHeight)
        {
            float best = float.MaxValue;
            pathHeight = Path[0].y;
            for (int i = 0; i < Path.Length - 1; i++)
            {
                Vector3 a = Path[i];
                Vector3 b = Path[i + 1];
                float abx = b.x - a.x;
                float abz = b.z - a.z;
                float lengthSquared = (abx * abx) + (abz * abz);
                float t = 0f;
                if (lengthSquared > 0.0001f)
                {
                    t = (((x - a.x) * abx) + ((z - a.z) * abz)) / lengthSquared;
                    if (t < 0f)
                    {
                        t = 0f;
                    }

                    if (t > 1f)
                    {
                        t = 1f;
                    }
                }

                float px = a.x + (abx * t);
                float pz = a.z + (abz * t);
                float dx = x - px;
                float dz = z - pz;
                float distance = Mathf.Sqrt((dx * dx) + (dz * dz));
                if (distance < best)
                {
                    best = distance;
                    pathHeight = Mathf.Lerp(a.y, b.y, t);
                }
            }

            return best;
        }

        static float ApplyRim(float height, float edge)
        {
            float shaped = edge * edge;
            return Mathf.Lerp(height, -6f, shaped);
        }

        public static float Ellipse(float x, float z, float cx, float cz, float rx, float rz)
        {
            float nx = (x - cx) / rx;
            float nz = (z - cz) / rz;
            float distance = Mathf.Sqrt((nx * nx) + (nz * nz));
            if (distance <= 0.72f)
            {
                return 1f;
            }

            if (distance >= 1f)
            {
                return 0f;
            }

            float t = (distance - 0.72f) / 0.28f;
            float smooth = t * t * (3f - (2f * t));
            return 1f - smooth;
        }

        public static float Fbm(float x, float z)
        {
            float sum = 0f;
            float amplitude = 0.5f;
            float frequency = 1f;
            for (int octave = 0; octave < 4; octave++)
            {
                sum += amplitude * ValueNoise(x * frequency, z * frequency);
                frequency *= 2.05f;
                amplitude *= 0.5f;
            }

            return sum;
        }

        static float ValueNoise(float x, float z)
        {
            int x0 = Mathf.FloorToInt(x);
            int z0 = Mathf.FloorToInt(z);
            float tx = x - x0;
            float tz = z - z0;
            tx = (tx * tx) * (3f - (2f * tx));
            tz = (tz * tz) * (3f - (2f * tz));
            float a = Hash(x0, z0);
            float b = Hash(x0 + 1, z0);
            float c = Hash(x0, z0 + 1);
            float d = Hash(x0 + 1, z0 + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
        }

        static float Hash(int x, int z)
        {
            int n = (x * 374761393) + (z * 668265263);
            n = (n ^ (n >> 13)) * 1274126177;
            return (n & 0x7fffffff) / (float)int.MaxValue;
        }
    }
}
