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
