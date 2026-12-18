using UnityEngine;

namespace TheLastBeacon.EditorTools
{
    /// <summary>
    /// Procedural greybox meshes. They are saved as assets. Nothing here runs at play.
    /// </summary>
    public static class ForgottenShoreMeshes
    {
        public static Mesh Heightfield(string name)
        {
            int nx = Mathf.RoundToInt((ForgottenShoreLayout.MaxX - ForgottenShoreLayout.MinX) / ForgottenShoreLayout.Step);
            int nz = Mathf.RoundToInt((ForgottenShoreLayout.MaxZ - ForgottenShoreLayout.MinZ) / ForgottenShoreLayout.Step);
            var vertices = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int z = 0; z <= nz; z++)
            {
                for (int x = 0; x <= nx; x++)
                {
                    float wx = ForgottenShoreLayout.MinX + (x * ForgottenShoreLayout.Step);
                    float wz = ForgottenShoreLayout.MinZ + (z * ForgottenShoreLayout.Step);
                    int index = (z * (nx + 1)) + x;
                    vertices[index] = new Vector3(wx, ForgottenShoreLayout.Height(wx, wz), wz);
                    uvs[index] = new Vector2(x / (float)nx, z / (float)nz);
                }
            }

            var triangles = new System.Collections.Generic.List<int>(nx * nz * 6);
            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    int i = (z * (nx + 1)) + x;
                    int i1 = i + 1;
                    int i2 = i + nx + 1;
                    int i3 = i + nx + 2;
                    if (!EntersAbyss(vertices, i, i1, i2))
                    {
                        triangles.Add(i);
                        triangles.Add(i1);
                        triangles.Add(i2);
                    }

                    if (!EntersAbyss(vertices, i1, i3, i2))
                    {
                        triangles.Add(i1);
                        triangles.Add(i3);
                        triangles.Add(i2);
                    }
                }
            }

            return FinishGround(name, vertices, triangles.ToArray(), uvs);
        }

        /// <summary>
        /// A finer copy of <see cref="Heightfield"/> for drawing only.
        /// Vertex color red stores one minus the path weight, so a mesh
        /// without colors (white) does not pick up the path tint.
        /// </summary>
        public static Mesh VisualGround(string name, float step)
        {
            float spanX = ForgottenShoreLayout.MaxX - ForgottenShoreLayout.MinX;
            float spanZ = ForgottenShoreLayout.MaxZ - ForgottenShoreLayout.MinZ;
            int nx = Mathf.Max(1, Mathf.RoundToInt(spanX / step));
            int nz = Mathf.Max(1, Mathf.RoundToInt(spanZ / step));
            var vertices = new Vector3[(nx + 1) * (nz + 1)];
            var uvs = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            for (int z = 0; z <= nz; z++)
            {
                for (int x = 0; x <= nx; x++)
                {
                    float wx = ForgottenShoreLayout.MinX + (x * (spanX / nx));
                    float wz = ForgottenShoreLayout.MinZ + (z * (spanZ / nz));
                    int index = (z * (nx + 1)) + x;
                    vertices[index] = new Vector3(wx, ForgottenShoreLayout.Height(wx, wz), wz);
                    uvs[index] = new Vector2(x / (float)nx, z / (float)nz);
                    float distance = ForgottenShoreLayout.DistanceToPath(wx, wz, out _);
                    float weight = 1f - PathFade(1.2f, 4.4f, distance);
                    colors[index] = new Color(1f - weight, 1f, 1f, 1f);
                }
            }

            var triangles = new System.Collections.Generic.List<int>(nx * nz * 6);
            for (int z = 0; z < nz; z++)
            {
                for (int x = 0; x < nx; x++)
                {
                    int i = (z * (nx + 1)) + x;
                    int i1 = i + 1;
                    int i2 = i + nx + 1;
                    int i3 = i + nx + 2;
                    if (!EntersAbyss(vertices, i, i1, i2))
                    {
                        triangles.Add(i);
                        triangles.Add(i1);
                        triangles.Add(i2);
                    }

                    if (!EntersAbyss(vertices, i1, i3, i2))
                    {
                        triangles.Add(i1);
                        triangles.Add(i3);
                        triangles.Add(i2);
                    }
                }
            }

            Mesh mesh = FinishGround(name, vertices, triangles.ToArray(), uvs);
            mesh.colors = colors;
            if (vertices.Length > 65000)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }

            return mesh;
        }

        static bool EntersAbyss(Vector3[] vertices, int a, int b, int c)
        {
            return vertices[a].y < 0.5f || vertices[b].y < 0.5f || vertices[c].y < 0.5f;
        }

        public static Mesh PathRibbon(string name, float halfWidth, float lift)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            const int steps = 16;
            int previousLeft = -1;
            int previousRight = -1;
            Vector3 previousTangent = Vector3.forward;
            for (int segment = 0; segment < ForgottenShoreLayout.Path.Length - 1; segment++)
            {
                Vector3 a = ForgottenShoreLayout.Path[segment];
                Vector3 b = ForgottenShoreLayout.Path[segment + 1];
                Vector3 tangent = b - a;
                tangent.y = 0f;
                if (tangent.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                tangent.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, tangent) * halfWidth;
                int firstLeft = -1;
                int firstRight = -1;
                for (int step = 0; step <= steps; step++)
                {
                    float t = step / (float)steps;
                    Vector3 center = Vector3.Lerp(a, b, t);
                    float y = ForgottenShoreLayout.Height(center.x, center.z) + lift;
                    int left = vertices.Count;
                    vertices.Add(new Vector3(center.x - side.x, y, center.z - side.z));
                    int right = vertices.Count;
                    vertices.Add(new Vector3(center.x + side.x, y, center.z + side.z));
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                    if (step == 0)
                    {
                        firstLeft = left;
                        firstRight = right;
                    }

                    if (step > 0)
                    {
                        int v = left - 2;
                        AddUpwardTriangle(vertices, triangles, v, v + 2, v + 1);
                        AddUpwardTriangle(vertices, triangles, v + 1, v + 2, v + 3);
                    }
                }

                int endLeft = vertices.Count - 2;
                int endRight = vertices.Count - 1;
                if (previousLeft >= 0)
                {
                    AppendRoundCorner(
                        vertices,
                        uvs,
                        triangles,
                        previousTangent,
                        tangent,
                        a,
                        halfWidth,
                        lift,
                        previousLeft,
                        previousRight,
                        firstLeft,
                        firstRight);
                }

                previousLeft = endLeft;
                previousRight = endRight;
                previousTangent = tangent;
            }

            return FinishGround(name, vertices.ToArray(), triangles.ToArray(), uvs.ToArray());
        }

        /// <summary>
        /// Fills a bend with a short arc. One triangle across the turn becomes a
        /// sharp shelf sticking out of the hill.
        /// </summary>
        static void AppendRoundCorner(
            System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> triangles,
            Vector3 fromTangent,
            Vector3 toTangent,
            Vector3 joint,
            float halfWidth,
            float lift,
            int fromLeft,
            int fromRight,
            int toLeft,
            int toRight)
        {
            float signed = Mathf.Atan2(
                Vector3.Dot(Vector3.up, Vector3.Cross(fromTangent, toTangent)),
                Vector3.Dot(fromTangent, toTangent));
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(signed) / (15f * Mathf.Deg2Rad)), 2, 10);
            joint.y = ForgottenShoreLayout.Height(joint.x, joint.z) + lift;
            int previousLeft = fromLeft;
            int previousRight = fromRight;
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)(steps + 1);
                Vector3 direction = Quaternion.AngleAxis(signed * Mathf.Rad2Deg * u, Vector3.up) * fromTangent;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                {
                    continue;
                }

                direction.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, direction) * halfWidth;
                int left = vertices.Count;
                vertices.Add(new Vector3(joint.x - side.x, joint.y, joint.z - side.z));
                int right = vertices.Count;
                vertices.Add(new Vector3(joint.x + side.x, joint.y, joint.z + side.z));
                uvs.Add(new Vector2(0f, u));
                uvs.Add(new Vector2(1f, u));
                AddUpwardTriangle(vertices, triangles, previousLeft, left, previousRight);
                AddUpwardTriangle(vertices, triangles, previousRight, left, right);
                previousLeft = left;
                previousRight = right;
            }

            AddUpwardTriangle(vertices, triangles, previousLeft, toLeft, previousRight);
            AddUpwardTriangle(vertices, triangles, previousRight, toLeft, toRight);
        }

        static void AddUpwardTriangle(System.Collections.Generic.List<Vector3> vertices, System.Collections.Generic.List<int> triangles, int a, int b, int c)
        {
            Vector3 edge = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (edge.magnitude < 0.05f)
            {
                return;
            }

            if (edge.y < 0f)
            {
                int swap = b;
                b = c;
                c = swap;
            }

            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        public static Mesh Cylinder(string name, float radiusBottom, float radiusTop, float height, int sides)
        {
            int rings = 2;
            int vertCount = (sides * rings) + 2;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            for (int side = 0; side < sides; side++)
            {
                float angle = (side / (float)sides) * Mathf.PI * 2f;
                float c = Mathf.Cos(angle);
                float s = Mathf.Sin(angle);
                vertices[side] = new Vector3(c * radiusBottom, 0f, s * radiusBottom);
                vertices[sides + side] = new Vector3(c * radiusTop, height, s * radiusTop);
                uvs[side] = new Vector2(side / (float)sides, 0f);
                uvs[sides + side] = new Vector2(side / (float)sides, 1f);
            }

            int bottomCenter = vertCount - 2;
            int topCenter = vertCount - 1;
            vertices[bottomCenter] = Vector3.zero;
            vertices[topCenter] = new Vector3(0f, height, 0f);
            var triangles = new int[sides * 12];
            int t = 0;
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                triangles[t++] = side;
                triangles[t++] = sides + side;
                triangles[t++] = next;
                triangles[t++] = next;
                triangles[t++] = sides + side;
                triangles[t++] = sides + next;
                triangles[t++] = bottomCenter;
                triangles[t++] = next;
                triangles[t++] = side;
                triangles[t++] = topCenter;
                triangles[t++] = sides + side;
                triangles[t++] = sides + next;
            }

            return Finish(name, vertices, triangles, uvs);
        }

        public static Mesh Rock(string name, float radius, int seed)
        {
            const int lat = 8;
            const int lon = 10;
            int vertCount = (lat + 1) * lon;
            var vertices = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            int index = 0;
            for (int y = 0; y <= lat; y++)
            {
                float v = y / (float)lat;
                float phi = v * Mathf.PI;
                for (int x = 0; x < lon; x++)
                {
                    float u = x / (float)lon;
                    float theta = u * Mathf.PI * 2f;
                    float noise = 0.72f + (0.38f * ForgottenShoreLayout.Fbm((x + seed) * 0.37f, (y + seed) * 0.41f));
                    float rx = Mathf.Sin(phi) * Mathf.Cos(theta) * radius * noise;
                    float ry = Mathf.Cos(phi) * radius * (0.7f + (0.2f * noise));
                    float rz = Mathf.Sin(phi) * Mathf.Sin(theta) * radius * noise;
                    vertices[index] = new Vector3(rx, ry + radius, rz);
                    uvs[index] = new Vector2(u, v);
                    index++;
                }
            }

            var triangles = new int[lat * lon * 6];
            int t = 0;
            for (int y = 0; y < lat; y++)
            {
                for (int x = 0; x < lon; x++)
                {
                    int i = (y * lon) + x;
                    int next = (y * lon) + ((x + 1) % lon);
                    int above = i + lon;
                    int aboveNext = next + lon;
                    triangles[t++] = i;
                    triangles[t++] = above;
                    triangles[t++] = next;
                    triangles[t++] = next;
                    triangles[t++] = above;
                    triangles[t++] = aboveNext;
                }
            }

            return Finish(name, vertices, triangles, uvs);
        }

        /// <summary>
        /// A block with flat faces and a broken top. Bottom stays on y = 0
        /// so the mass can be sunk into the hill. It is not a fin.
        /// </summary>
        public static Mesh Mass(string name, int seed, Vector3 size)
        {
            float hx = Mathf.Max(size.x, 0.4f) * 0.5f;
            float hy = Mathf.Max(size.y, 0.4f);
            float hz = Mathf.Max(size.z, 0.4f) * 0.5f;
            var corner = new Vector3[8];
            for (int i = 0; i < 4; i++)
            {
                float xSign = (i == 0 || i == 3) ? -1f : 1f;
                float zSign = i < 2 ? -1f : 1f;
                float nx = ForgottenShoreLayout.Fbm(seed + i, 1.4f) - 0.5f;
                float nz = ForgottenShoreLayout.Fbm(i * 0.8f, seed + 2) - 0.5f;
                float ny = ForgottenShoreLayout.Fbm(seed * 0.2f, i + 6) - 0.5f;
                float x = (xSign * hx) + (nx * hx * 0.38f);
                float z = (zSign * hz) + (nz * hz * 0.38f);
                corner[i] = new Vector3(x, 0f, z);
                corner[i + 4] = new Vector3(x * 0.78f, hy + (ny * hy * 0.55f), z * 0.78f);
            }

            Vector3[] vertices =
            {
                corner[0], corner[1], corner[5], corner[4],
                corner[2], corner[3], corner[7], corner[6],
                corner[4], corner[5], corner[6], corner[7],
                corner[3], corner[2], corner[1], corner[0],
                corner[3], corner[0], corner[4], corner[7],
                corner[1], corner[2], corner[6], corner[5]
            };
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int v = face * 4;
                int t = face * 6;
                uvs[v] = new Vector2(0f, 0f);
                uvs[v + 1] = new Vector2(1f, 0f);
                uvs[v + 2] = new Vector2(1f, 1f);
                uvs[v + 3] = new Vector2(0f, 1f);
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }

            return Finish(name, vertices, triangles, uvs);
        }

        public static Mesh Box(string name, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            var vertices = new Vector3[]
            {
                new Vector3(-h.x, 0f, -h.z), new Vector3(h.x, 0f, -h.z), new Vector3(h.x, size.y, -h.z), new Vector3(-h.x, size.y, -h.z),
                new Vector3(h.x, 0f, h.z), new Vector3(-h.x, 0f, h.z), new Vector3(-h.x, size.y, h.z), new Vector3(h.x, size.y, h.z),
                new Vector3(-h.x, size.y, -h.z), new Vector3(h.x, size.y, -h.z), new Vector3(h.x, size.y, h.z), new Vector3(-h.x, size.y, h.z),
                new Vector3(-h.x, 0f, h.z), new Vector3(h.x, 0f, h.z), new Vector3(h.x, 0f, -h.z), new Vector3(-h.x, 0f, -h.z),
                new Vector3(-h.x, 0f, h.z), new Vector3(-h.x, 0f, -h.z), new Vector3(-h.x, size.y, -h.z), new Vector3(-h.x, size.y, h.z),
                new Vector3(h.x, 0f, -h.z), new Vector3(h.x, 0f, h.z), new Vector3(h.x, size.y, h.z), new Vector3(h.x, size.y, -h.z)
            };
            var triangles = new int[36];
            for (int face = 0; face < 6; face++)
            {
                int v = face * 4;
                int t = face * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }

            var uvs = new Vector2[vertices.Length];
            return Finish(name, vertices, triangles, uvs);
        }

        public static Mesh Quad(string name, float width, float depth, float y)
        {
            var vertices = new Vector3[]
            {
                new Vector3(-width, y, -depth),
                new Vector3(width, y, -depth),
                new Vector3(-width, y, depth),
                new Vector3(width, y, depth)
            };
            var triangles = new int[] { 0, 2, 1, 1, 2, 3 };
            var uvs = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            return FinishGround(name, vertices, triangles, uvs);
        }

        static void SamplePath(float u, out Vector3 position, out Vector3 tangent)
        {
            float total = 0f;
            for (int i = 0; i < ForgottenShoreLayout.Path.Length - 1; i++)
            {
                total += Vector3.Distance(ForgottenShoreLayout.Path[i], ForgottenShoreLayout.Path[i + 1]);
            }

            float target = total * Mathf.Clamp01(u);
            float walked = 0f;
            for (int i = 0; i < ForgottenShoreLayout.Path.Length - 1; i++)
            {
                Vector3 a = ForgottenShoreLayout.Path[i];
                Vector3 b = ForgottenShoreLayout.Path[i + 1];
                float length = Vector3.Distance(a, b);
                if (walked + length >= target || i == ForgottenShoreLayout.Path.Length - 2)
                {
                    float t = length < 0.001f ? 0f : (target - walked) / length;
                    if (t < 0f)
                    {
                        t = 0f;
                    }

                    if (t > 1f)
                    {
                        t = 1f;
                    }

                    position = Vector3.Lerp(a, b, t);
                    tangent = (b - a).normalized;
                    return;
                }

                walked += length;
            }

            position = ForgottenShoreLayout.Path[0];
            tangent = Vector3.forward;
        }

        /// <summary>
        /// Stone skin for the existing lighthouse: drum courses, a door,
        /// arched openings, a gallery rail and a lantern roof. Local origin
        /// matches the Lighthouse object, whose base sits on the ground.
        /// </summary>
        public static Mesh BeaconMasonry(string name)
        {
            var draft = new MeshDraft();
            draft.Band(0.05f, 0.62f, 5.55f, 5.35f);
            draft.Band(0.62f, 1.15f, 4.65f, 4.45f);
            draft.Band(1.15f, 1.55f, 3.85f, 3.55f);
            float y = 1.55f;
            while (y < 29.05f)
            {
                float next = Mathf.Min(29.05f, y + 2.5f);
                float lip = BeaconRadius(y) + 0.07f;
                draft.Band(y, y + 0.08f, lip, BeaconRadius(y + 0.08f));
                draft.Band(y + 0.08f, next, BeaconRadius(y + 0.08f), BeaconRadius(next));
                y = next;
            }

            draft.Band(7.55f, 7.82f, BeaconRadius(7.55f) + 0.22f, BeaconRadius(7.82f) + 0.16f);
            draft.Band(15.05f, 15.32f, BeaconRadius(15.05f) + 0.2f, BeaconRadius(15.32f) + 0.14f);
            draft.Band(22.55f, 22.82f, BeaconRadius(22.55f) + 0.18f, BeaconRadius(22.82f) + 0.12f);
            for (int side = 0; side < 4; side++)
            {
                draft.Arch(side * 90f, 6f, 1.35f, 8.5f, 0.16f);
                draft.Arch(side * 90f, 13.5f, 1.35f, 8f, 0.16f);
                draft.Arch(side * 90f, 21f, 1.28f, 7.5f, 0.14f);
            }

            draft.Arch(180f, 1.7f, 2.15f, 10f, 0.2f);
            draft.Disk(29.05f, 29.42f, BeaconRadius(29.05f) - 0.2f, 3.62f);
            for (int post = 0; post < 12; post++)
            {
                draft.Post(post * 30f, 29.42f, 30.85f, 3.28f, 0.1f, 0.1f);
            }

            draft.Rail(30.85f, 31.08f, 3.22f, 3.4f);
            for (int mullion = 0; mullion < 8; mullion++)
            {
                draft.Post(mullion * 45f, 30.15f, 33.15f, 1.48f, 0.08f, 0.08f);
            }

            draft.Band(33.05f, 33.28f, 1.95f, 1.82f);
            draft.Band(33.28f, 35.05f, 1.72f, 0.06f);
            draft.Band(35.05f, 35.7f, 0.14f, 0.05f);
            return draft.Build(name);
        }

        /// <summary>Glowing arched panes and the lantern glass, in the same space.</summary>
        public static Mesh BeaconGlass(string name)
        {
            var draft = new MeshDraft();
            for (int side = 0; side < 4; side++)
            {
                draft.Pane(side * 90f, 6.08f, 1.2f, 6.2f);
                draft.Pane(side * 90f, 13.58f, 1.2f, 5.8f);
                draft.Pane(side * 90f, 21.08f, 1.12f, 5.4f);
            }

            for (int pane = 0; pane < 8; pane++)
            {
                float a0 = pane * 45f;
                float a1 = a0 + 45f;
                const float radius = 1.32f;
                draft.Quad(
                    BeaconPoint(30.35f, radius, a0),
                    BeaconPoint(30.35f, radius, a1),
                    BeaconPoint(33.0f, radius, a1),
                    BeaconPoint(33.0f, radius, a0));
            }

            return draft.Build(name);
        }

        static float BeaconRadius(float y)
        {
            float t = Mathf.Clamp01((y - 1.55f) / 27.5f);
            return Mathf.Lerp(3.42f, 2.5f, t);
        }

        static Vector3 BeaconPoint(float y, float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, y, Mathf.Cos(radians) * radius);
        }

        sealed class MeshDraft
        {
            readonly System.Collections.Generic.List<Vector3> _vertices = new System.Collections.Generic.List<Vector3>();
            readonly System.Collections.Generic.List<Vector2> _uvs = new System.Collections.Generic.List<Vector2>();
            readonly System.Collections.Generic.List<int> _triangles = new System.Collections.Generic.List<int>();

            public void Band(float y0, float y1, float radius0, float radius1)
            {
                const int sides = 16;
                for (int side = 0; side < sides; side++)
                {
                    float a0 = side * (360f / sides);
                    float a1 = (side + 1) * (360f / sides);
                    Quad(
                        BeaconPoint(y0, radius0, a1),
                        BeaconPoint(y0, radius0, a0),
                        BeaconPoint(y1, radius1, a0),
                        BeaconPoint(y1, radius1, a1));
                }
            }

            public void Disk(float y0, float y1, float inner, float outer)
            {
                const int sides = 16;
                for (int side = 0; side < sides; side++)
                {
                    float a0 = side * (360f / sides);
                    float a1 = (side + 1) * (360f / sides);
                    Quad(
                        BeaconPoint(y0, inner, a0),
                        BeaconPoint(y0, outer, a0),
                        BeaconPoint(y0, outer, a1),
                        BeaconPoint(y0, inner, a1));
                    Quad(
                        BeaconPoint(y1, inner, a1),
                        BeaconPoint(y1, outer, a1),
                        BeaconPoint(y1, outer, a0),
                        BeaconPoint(y1, inner, a0));
                    Quad(
                        BeaconPoint(y0, outer, a1),
                        BeaconPoint(y0, outer, a0),
                        BeaconPoint(y1, outer, a0),
                        BeaconPoint(y1, outer, a1));
                }
            }

            public void Arch(float facing, float y, float height, float halfAngle, float depth)
            {
                float radius = BeaconRadius(y + (height * 0.5f)) + depth;
                float inner = radius - 0.28f;
                const float rise = 0.42f;
                const float bar = 0.1f;
                Quad(
                    BeaconPoint(y, radius, facing + halfAngle),
                    BeaconPoint(y, radius, facing - halfAngle),
                    BeaconPoint(y + bar, radius, facing - halfAngle),
                    BeaconPoint(y + bar, radius, facing + halfAngle));
                Quad(
                    BeaconPoint(y + height - bar, radius, facing - halfAngle),
                    BeaconPoint(y + height - bar, radius, facing + halfAngle),
                    BeaconPoint(y + height, radius, facing + halfAngle),
                    BeaconPoint(y + height, radius, facing - halfAngle));
                Quad(
                    BeaconPoint(y, inner, facing - halfAngle),
                    BeaconPoint(y, radius, facing - halfAngle),
                    BeaconPoint(y + height, radius, facing - halfAngle),
                    BeaconPoint(y + height, inner, facing - halfAngle));
                Quad(
                    BeaconPoint(y, radius, facing + halfAngle),
                    BeaconPoint(y, inner, facing + halfAngle),
                    BeaconPoint(y + height, inner, facing + halfAngle),
                    BeaconPoint(y + height, radius, facing + halfAngle));
                const int steps = 6;
                for (int step = 0; step < steps; step++)
                {
                    float u0 = step / (float)steps;
                    float u1 = (step + 1) / (float)steps;
                    float yaw0 = Mathf.Lerp(facing - halfAngle, facing + halfAngle, u0);
                    float yaw1 = Mathf.Lerp(facing - halfAngle, facing + halfAngle, u1);
                    float crown0 = Mathf.Sin(u0 * Mathf.PI) * rise;
                    float crown1 = Mathf.Sin(u1 * Mathf.PI) * rise;
                    Quad(
                        BeaconPoint(y + height + crown0, radius, yaw0),
                        BeaconPoint(y + height + crown1, radius, yaw1),
                        BeaconPoint(y + height + crown1, radius + 0.12f, yaw1),
                        BeaconPoint(y + height + crown0, radius + 0.12f, yaw0));
                }
            }

            public void Pane(float facing, float y, float height, float halfAngle)
            {
                float radius = BeaconRadius(y + (height * 0.5f)) + 0.05f;
                const float rise = 0.36f;
                const int steps = 6;
                for (int step = 0; step < steps; step++)
                {
                    float u0 = step / (float)steps;
                    float u1 = (step + 1) / (float)steps;
                    float yaw0 = Mathf.Lerp(facing - halfAngle, facing + halfAngle, u0);
                    float yaw1 = Mathf.Lerp(facing - halfAngle, facing + halfAngle, u1);
                    Quad(
                        BeaconPoint(y, radius, yaw1),
                        BeaconPoint(y, radius, yaw0),
                        BeaconPoint(y + height + (Mathf.Sin(u0 * Mathf.PI) * rise), radius, yaw0),
                        BeaconPoint(y + height + (Mathf.Sin(u1 * Mathf.PI) * rise), radius, yaw1));
                }
            }

            public void Post(float facing, float y0, float y1, float radius, float width, float depth)
            {
                Vector3 center0 = BeaconPoint(y0, radius, facing);
                Vector3 center1 = BeaconPoint(y1, radius, facing);
                Vector3 side = Vector3.Cross(Vector3.up, (center0 + center1).normalized);
                if (side.sqrMagnitude < 0.0001f)
                {
                    side = Vector3.right;
                }

                side.Normalize();
                Vector3 outDir = new Vector3(center0.x, 0f, center0.z).normalized;
                Vector3 lateral = side * width;
                Vector3 proud = outDir * depth;
                Quad(center0 - lateral - proud, center0 + lateral - proud, center1 + lateral - proud, center1 - lateral - proud);
                Quad(center0 + lateral - proud, center0 + lateral + proud, center1 + lateral + proud, center1 + lateral - proud);
                Quad(center0 + lateral + proud, center0 - lateral + proud, center1 - lateral + proud, center1 + lateral + proud);
                Quad(center0 - lateral + proud, center0 - lateral - proud, center1 - lateral - proud, center1 - lateral + proud);
            }

            public void Blade(float yaw, float height, float width, float bend)
            {
                Vector3 radial = BeaconPoint(0f, 1f, yaw);
                radial.y = 0f;
                radial.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, radial) * width;
                Vector3 root = radial * 0.04f;
                Vector3 tip = (radial * bend) + (Vector3.up * height);
                Quad(root - side, root + side, tip + (side * 0.25f), tip - (side * 0.25f));
                Quad(root + side, root - side, tip - (side * 0.25f), tip + (side * 0.25f));
            }

            public void Rail(float y0, float y1, float inner, float outer)
            {
                Disk(y0, y1, inner, outer);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int index = _vertices.Count;
                _vertices.Add(a);
                _vertices.Add(b);
                _vertices.Add(c);
                _vertices.Add(d);
                _uvs.Add(new Vector2(0f, 0f));
                _uvs.Add(new Vector2(1f, 0f));
                _uvs.Add(new Vector2(1f, 1f));
                _uvs.Add(new Vector2(0f, 1f));
                _triangles.Add(index);
                _triangles.Add(index + 2);
                _triangles.Add(index + 1);
                _triangles.Add(index);
                _triangles.Add(index + 3);
                _triangles.Add(index + 2);
            }

            public Mesh Build(string meshName)
            {
                return Finish(meshName, _vertices.ToArray(), _triangles.ToArray(), _uvs.ToArray());
            }
        }

        /// <summary>One distant peak. Base sits on y = 0 and the summit leans off center.</summary>
        public static Mesh Peak(string name, int seed, float height, float radius)
        {
            var draft = new MeshDraft();
            const int ridges = 6;
            const int steps = 5;
            float leanX = (Hash01(seed, 1) - 0.5f) * radius * 0.45f;
            float leanZ = (Hash01(seed, 2) - 0.5f) * radius * 0.45f;
            AddSummit(draft, seed, height, radius, leanX, leanZ, ridges, steps);
            AddSummit(draft, seed + 17, height * 0.62f, radius * 0.55f, leanX + (radius * 0.42f), leanZ - (radius * 0.12f), ridges, steps);
            AddSummit(draft, seed + 29, height * 0.48f, radius * 0.48f, leanX - (radius * 0.38f), leanZ + (radius * 0.16f), ridges, steps);

            return draft.Build(name);
        }

        /// <summary>A low fan of coastal blades, about a metre across.</summary>
        public static Mesh Scrub(string name)
        {
            var draft = new MeshDraft();
            for (int blade = 0; blade < 7; blade++)
            {
                draft.Blade(blade * (360f / 7f), 0.9f, 0.16f, 0.42f);
            }

            return draft.Build(name);
        }

        /// <summary>A short wind-bitten pine. The trunk is straight and the crown is three cones.</summary>
        public static Mesh ShorePine(string name)
        {
            var draft = new MeshDraft();
            draft.Band(0f, 2.6f, 0.14f, 0.07f);
            draft.Band(1.35f, 2.55f, 1.05f, 0.18f);
            draft.Band(2.15f, 3.35f, 0.78f, 0.1f);
            draft.Band(2.9f, 4.05f, 0.48f, 0.04f);
            return draft.Build(name);
        }

        static void AddSummit(MeshDraft draft, int seed, float height, float radius, float leanX, float leanZ, int ridges, int steps)
        {
            for (int step = 0; step < steps; step++)
            {
                float t0 = step / (float)steps;
                float t1 = (step + 1) / (float)steps;
                float y0 = height * Mathf.Pow(t0, 0.72f);
                float y1 = height * Mathf.Pow(t1, 0.72f);
                float reach0 = radius * Mathf.Pow(1f - t0, 0.8f);
                float reach1 = radius * Mathf.Pow(1f - t1, 0.8f);
                for (int ridge = 0; ridge < ridges; ridge++)
                {
                    float a0 = ridge * (360f / ridges);
                    float a1 = (ridge + 1) * (360f / ridges);
                    float j0 = 0.7f + (Hash01(seed, 10 + ridge) * 0.6f);
                    float j1 = 0.7f + (Hash01(seed, 11 + ridge) * 0.6f);
                    draft.Quad(
                        PeakPoint(y0, reach0 * j1, a1, leanX * t0, leanZ * t0),
                        PeakPoint(y0, reach0 * j0, a0, leanX * t0, leanZ * t0),
                        PeakPoint(y1, reach1 * j0, a0, leanX * t1, leanZ * t1),
                        PeakPoint(y1, reach1 * j1, a1, leanX * t1, leanZ * t1));
                }
            }
        }

        static Vector3 PeakPoint(float y, float radius, float degrees, float leanX, float leanZ)
        {
            Vector3 point = BeaconPoint(y, radius, degrees);
            point.x += leanX;
            point.z += leanZ;
            return point;
        }

        static float Hash01(int seed, int salt)
        {
            int n = (seed * 374761) + (salt * 668265263);
            n = (n << 13) ^ n;
            int positive = (n * ((n * n * 15731) + 789221) + 1376312589) & 0x7fffffff;
            return positive / 2147483648f;
        }

        /// <summary>
        /// A-frame canvas tent. The front is open. Dimensions are full width, length, and ridge height.
        /// </summary>
        public static Mesh RidgeTent(string name, float length, float width, float height)
        {
            float hx = width * 0.5f;
            float hz = length * 0.5f;
            float door = hx * 0.46f;
            float doorTop = height * (1f - (door / hx));
            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();

            AddQuad(vertices, uvs, triangles, new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz));
            AddQuad(vertices, uvs, triangles, new Vector3(-hx, 0f, hz), new Vector3(-hx, 0f, -hz), new Vector3(0f, height, -hz), new Vector3(0f, height, hz));
            AddQuad(vertices, uvs, triangles, new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(0f, height, hz), new Vector3(0f, height, -hz));
            AddTri(vertices, uvs, triangles, new Vector3(-hx, 0f, -hz), new Vector3(0f, height, -hz), new Vector3(hx, 0f, -hz));
            AddQuad(
                vertices,
                uvs,
                triangles,
                new Vector3(-hx, 0f, hz),
                new Vector3(-door, 0f, hz),
                new Vector3(-door, doorTop, hz),
                new Vector3(0f, height, hz));
            AddQuad(
                vertices,
                uvs,
                triangles,
                new Vector3(door, 0f, hz),
                new Vector3(hx, 0f, hz),
                new Vector3(0f, height, hz),
                new Vector3(door, doorTop, hz));

            return Finish(name, vertices.ToArray(), triangles.ToArray(), uvs.ToArray());
        }

        /// <summary>
        /// Three crossed cards. The campfire shader scrolls them. No collider.
        /// </summary>
        public static Mesh FlameCross(string name)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var triangles = new System.Collections.Generic.List<int>();
            const float half = 0.28f;
            const float height = 0.95f;
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 60f, 0f);
                Vector3 left = turn * new Vector3(-half, 0f, 0f);
                Vector3 right = turn * new Vector3(half, 0f, 0f);
                AddQuad(
                    vertices,
                    uvs,
                    triangles,
                    left,
                    right,
                    right + (Vector3.up * height),
                    left + (Vector3.up * height));
            }

            return Finish(name, vertices.ToArray(), triangles.ToArray(), uvs.ToArray());
        }

        static void AddQuad(
            System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> triangles,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d)
        {
            int index = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            uvs.Add(new Vector2(a.x + a.z, a.y + a.z) * 0.65f);
            uvs.Add(new Vector2(b.x + b.z, b.y + b.z) * 0.65f);
            uvs.Add(new Vector2(c.x + c.z, c.y + c.z) * 0.65f);
            uvs.Add(new Vector2(d.x + d.z, d.y + d.z) * 0.65f);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
            triangles.Add(index);
            triangles.Add(index + 2);
            triangles.Add(index + 3);
        }

        static void AddTri(
            System.Collections.Generic.List<Vector3> vertices,
            System.Collections.Generic.List<Vector2> uvs,
            System.Collections.Generic.List<int> triangles,
            Vector3 a,
            Vector3 b,
            Vector3 c)
        {
            int index = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            uvs.Add(new Vector2(a.x + a.z, a.y) * 0.65f);
            uvs.Add(new Vector2(b.x + b.z, b.y) * 0.65f);
            uvs.Add(new Vector2(c.x + c.z, c.y) * 0.65f);
            triangles.Add(index);
            triangles.Add(index + 1);
            triangles.Add(index + 2);
        }

        static Mesh Finish(string name, Vector3[] vertices, int[] triangles, Vector2[] uvs)
        {
            var mesh = new Mesh();
            mesh.name = name;
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static float PathFade(float edge0, float edge1, float value)
        {
            float span = edge1 - edge0;
            float t = span <= 0.0001f ? 1f : Mathf.Clamp01((value - edge0) / span);
            return t * t * (3f - (2f * t));
        }

        static Mesh FinishGround(string name, Vector3[] vertices, int[] triangles, Vector2[] uvs)
        {
            Mesh mesh = Finish(name, vertices, triangles, uvs);
            Vector3[] normals = mesh.normals;
            float up = 0f;
            for (int i = 0; i < normals.Length; i++)
            {
                up += normals[i].y;
            }

            if (up < 0f)
            {
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int swap = triangles[i];
                    triangles[i] = triangles[i + 1];
                    triangles[i + 1] = swap;
                }

                mesh.triangles = triangles;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }

            return mesh;
        }
    }
}
