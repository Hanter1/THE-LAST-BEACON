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

        /// <summary>
        /// Outer edge of the combat bowl. The flat floor is 0.72 of this reach,
        /// so a 4.2 m camera behind a fighter on the approach stays above the cliff.
        /// </summary>
        public const float CombatReach = 20f;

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
            float smoothed = SeatEasternPlinth(x, z, sum / 5f);
            return LayPathTread(smoothed, x, z);
        }

        /// <summary>
        /// The gravel used to be a strip draped over the raw hill, so it twisted,
        /// crossed itself, and left holes. The tread is the authored path grade:
        /// flat across, then a short bank back into the hill. The combat bowl stays.
        /// </summary>
        public static float LayPathTread(float ground, float x, float z)
        {
            if (CombatBowlWeight(x, z) > 0.12f)
            {
                return ground;
            }

            float distance = DistanceToPath(x, z, out float pathHeight);
            const float flat = 2.2f;
            const float bank = 5.6f;
            if (distance >= bank)
            {
                return ground;
            }

            float influence = 1f;
            if (distance > flat)
            {
                influence = 1f - ((distance - flat) / (bank - flat));
            }

            return Mathf.Lerp(ground, pathHeight, influence);
        }

        /// <summary>
        /// The spire belly sits near y = 9.6. The skirt west of it was low enough
        /// for the 4.2 m camera to enter the slope, and high enough to hide a gap
        /// under the rock. The plinth meets the belly. The lip on the arena side
        /// stays at the bowl floor so the camera stops on open ground.
        /// </summary>
        public static float SeatEasternPlinth(float x, float z, float height)
        {
            if (x > 40.45f && x < 52f && z > 9.2f && z < 23.2f && height > 3.3f && height < 9.7f)
            {
                return 9.7f;
            }

            if (x >= 38.7f && x <= 40.5f && z >= 13f && z <= 26.2f && height > 3.45f && height < 8.8f)
            {
                return 3.22f;
            }

            return height;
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
            float along = Mathf.Clamp01((z + 4f) / 48f);
            float macro = Mathf.Lerp(20f, 4f, along);
            float noise = Fbm(x * 0.045f, z * 0.045f);
            float height = macro + ((noise - 0.5f) * 3.2f);
            height = Mathf.Lerp(height, pathHeight, pathWeight);
            height = Mathf.Lerp(height, 22f, EasePlateauExit(plateau, x, z));
            height = ApplyCombatBowl(height, x, z, pathWeight, pathHeight);
            // After the bowl restore. That restore follows whichever segment is nearest,
            // and the next segment was folding this exit back into a face near 40°.
            height = HoldExitGrade(height, x, z);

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

        public static float CombatBowlWeight(float x, float z)
        {
            float bowl = Ellipse(x, z, CombatCenter.x, CombatCenter.z, CombatReach, CombatReach);
            float spireKeep = Ellipse(x, z, 48f, 16f, 8f, 8f);
            bowl *= 1f - spireKeep;
            if (bowl < 0f)
            {
                return 0f;
            }

            return bowl;
        }

        /// <summary>
        /// The path leaves the y=22 top on a 26° grade. The plateau cap used to hold
        /// that grade at 22 and drop it inside the ellipse rim, and the last face
        /// was about 55°. A 45° controller cannot walk that. On the exit segment
        /// the grade wins; the flat top stays, because the segment still starts at 22.
        /// </summary>
        static float EasePlateauExit(float plateau, float x, float z)
        {
            if (plateau <= 0f || !OnExitApproach(x, z, out float distance, out _))
            {
                return plateau;
            }

            // The ribbon is 1.7 m wide and the heightfield smooths across 1.6 m.
            // Keep the path grade past both, then ease back to the plateau.
            float shoulder = 1f;
            if (distance > 4.5f)
            {
                shoulder = 1f - ((distance - 4.5f) / 7.5f);
            }

            return plateau * (1f - shoulder);
        }

        /// <summary>
        /// The next path segment passes the exit and is lower. A 1.6 m smooth sample
        /// was falling onto it and folding the last walkable metres into a 43° face.
        /// Inside the exit corridor the ground stays on the exit grade.
        /// </summary>
        static float HoldExitGrade(float height, float x, float z)
        {
            if (!OnExitApproach(x, z, out float distance, out float exitHeight))
            {
                return height;
            }

            float keep = 1f;
            if (distance > 4.2f)
            {
                keep = 1f - ((distance - 4.2f) / 3.3f);
            }

            return Mathf.Lerp(height, exitHeight, Mathf.Clamp01(keep));
        }

        static bool OnExitApproach(float x, float z, out float distance, out float exitHeight)
        {
            distance = 0f;
            exitHeight = 22f;
            if (z < 7.5f || CombatBowlWeight(x, z) > 0.02f)
            {
                return false;
            }

            distance = DistanceToSegment(Path[1], Path[2], x, z, out exitHeight);
            return distance <= 12f && exitHeight < 22f;
        }

        static float DistanceToSegment(Vector3 a, Vector3 b, float x, float z, out float pathHeight)
        {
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
            pathHeight = Mathf.Lerp(a.y, b.y, t);
            return Mathf.Sqrt((dx * dx) + (dz * dz));
        }

        /// <summary>
        /// Lowers the ground around the fight, then puts the descent ramp back.
        /// The east spire keeps its mound so the bowl does not run under that rock.
        /// </summary>
        static float ApplyCombatBowl(float height, float x, float z, float pathWeight, float pathHeight)
        {
            float bowl = CombatBowlWeight(x, z);
            height = Mathf.Lerp(height, CombatCenter.y, bowl);
            if (pathHeight > 3.45f && pathWeight > 0f)
            {
                float inner = Ellipse(x, z, CombatCenter.x, CombatCenter.z, 12f, 12f);
                float restore = pathWeight * (1f - inner);
                height = Mathf.Lerp(height, pathHeight, restore);
            }

            return height;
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
