using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AIIndustry.Editor
{
    /// <summary>Fabrique les formes 3D du jeu. Les UV sont en mètres, pour des textures à la bonne échelle.</summary>
    internal static class MeshFactory
    {
        public readonly struct Block
        {
            /// <param name="wallAt">Pour un morceau de mur, sa place dans le bâtiment : la texture reste droite et continue d'un morceau à l'autre.</param>
            public Block(Vector3 size, Vector3 center, Vector3? wallAt = null)
            {
                Size = size;
                Center = center;
                WallAt = wallAt;
            }

            public Vector3 Size { get; }
            public Vector3 Center { get; }
            public Vector3? WallAt { get; }
        }

        private sealed class Builder
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();

            public int Add(Vector3 position, Vector3 normal, Vector2 uv)
            {
                Positions.Add(position);
                Normals.Add(normal);
                Uvs.Add(uv);
                return Positions.Count - 1;
            }

            /// <summary>Ajoute un triangle tourné du côté de ses normales, quel que soit l'ordre reçu.</summary>
            public void Triangle(int a, int b, int c)
            {
                Vector3 face = Vector3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
                if (face.sqrMagnitude < 1e-16f) return;
                bool flipped = Vector3.Dot(face, Normals[a] + Normals[b] + Normals[c]) < 0f;
                Triangles.Add(a);
                Triangles.Add(flipped ? c : b);
                Triangles.Add(flipped ? b : c);
            }

            public void Quad(int a, int b, int c, int d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(Positions);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uvs);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        /// <summary>Un ou plusieurs pavés aux arêtes adoucies, réunis en un seul maillage.</summary>
        public static Mesh Blocks(string name, float bevel, params Block[] blocks)
        {
            var builder = new Builder();
            foreach (Block block in blocks) AddBlock(builder, block, bevel);
            return builder.ToMesh(name);
        }

        private static void AddBlock(Builder builder, Block block, float bevel)
        {
            Vector3 half = block.Size * 0.5f;
            float r = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.9f);
            var index = new int[8, 3];

            for (int corner = 0; corner < 8; corner++)
            {
                var sign = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                for (int axis = 0; axis < 3; axis++)
                {
                    Vector3 position = Vector3.Scale(sign, half - Vector3.one * r);
                    position[axis] = sign[axis] * half[axis];
                    Vector3 normal = Vector3.zero;
                    normal[axis] = sign[axis];

                    // La texture suit la plus grande dimension : le fil du bois court dans la longueur.
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    if (block.WallAt.HasValue ? u == 1 : block.Size[v] > block.Size[u]) (u, v) = (v, u);
                    Vector3 world = position + block.Center;
                    Vector3 image = world + block.WallAt.GetValueOrDefault();
                    index[corner, axis] = builder.Add(world, normal, new Vector2(image[u], image[v]));
                }
                builder.Triangle(index[corner, 0], index[corner, 1], index[corner, 2]);
            }

            for (int axis = 0; axis < 3; axis++)
            {
                int a = 1 << ((axis + 1) % 3), b = 1 << ((axis + 2) % 3), bit = 1 << axis;
                for (int side = 0; side < 2; side++)
                {
                    int origin = side * bit;
                    builder.Quad(index[origin, axis], index[origin | a, axis], index[origin | a | b, axis], index[origin | b, axis]);
                }

                int axisA = (axis + 1) % 3, axisB = (axis + 2) % 3;
                for (int edge = 0; edge < 4; edge++)
                {
                    int start = ((edge & 1) != 0 ? a : 0) | ((edge & 2) != 0 ? b : 0), end = start | bit;
                    builder.Quad(index[start, axisA], index[end, axisA], index[end, axisB], index[start, axisB]);
                }
            }
        }

        /// <summary>Volume rembourré (matelas, oreiller, souris). « puff » gonfle le dessus et le dessous.</summary>
        public static Mesh Soft(string name, Vector3 size, float radius, float puff = 0f)
        {
            const int arc = 5, middle = 8;
            Vector3 half = size * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)));

            float[] Samples(float h)
            {
                var list = new List<float>();
                for (int i = 0; i < arc; i++) list.Add(-h + r * i / arc);
                for (int i = 0; i <= middle; i++) list.Add(Mathf.Lerp(-h + r, h - r, i / (float)middle));
                for (int i = 1; i <= arc; i++) list.Add(h - r + r * i / arc);
                return list.ToArray();
            }

            var positions = new List<Vector3>();
            var lookup = new Dictionary<Vector3Int, int>();
            var triangles = new List<int>();

            int Vertex(Vector3 p)
            {
                Vector3 limit = half - Vector3.one * r;
                var inner = new Vector3(Mathf.Clamp(p.x, -limit.x, limit.x), Mathf.Clamp(p.y, -limit.y, limit.y), Mathf.Clamp(p.z, -limit.z, limit.z));
                Vector3 position = inner + (p - inner).normalized * r;
                float x = position.x / half.x, z = position.z / half.z;
                position.y += position.y / half.y * puff * (1f - x * x) * (1f - z * z);
                Vector3Int key = Vector3Int.RoundToInt(position * 100000f);
                if (lookup.TryGetValue(key, out int existing)) return existing;
                positions.Add(position);
                return lookup[key] = positions.Count - 1;
            }

            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                float[] us = Samples(half[u]), vs = Samples(half[v]);
                foreach (float side in new[] { -1f, 1f })
                {
                    int At(int i, int j)
                    {
                        Vector3 p = Vector3.zero;
                        p[axis] = side * half[axis];
                        p[u] = us[i];
                        p[v] = vs[j];
                        return Vertex(p);
                    }

                    for (int i = 0; i < us.Length - 1; i++)
                    for (int j = 0; j < vs.Length - 1; j++)
                    {
                        int a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1);
                        if (side < 0f) (b, d) = (d, b);
                        foreach ((int p, int q, int s) in new[] { (a, b, c), (a, c, d) })
                        {
                            if (p == q || q == s || p == s) continue;
                            triangles.Add(p);
                            triangles.Add(q);
                            triangles.Add(s);
                        }
                    }
                }
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, positions.Select(p => new Vector2(p.x + p.y, p.z + p.y)).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Forme tournée autour de l'axe Y à partir d'un profil (rayon, hauteur) : pied, abat-jour, pot.</summary>
        public static Mesh Lathe(string name, int sides, params Vector2[] profile)
        {
            var builder = new Builder();

            // Le profil peut être décrit de haut en bas ou de bas en haut : les flancs doivent regarder dehors.
            float outward = 0f;
            for (int i = 0; i < profile.Length - 1; i++)
                outward += (profile[i + 1].y - profile[i].y) * (profile[i].x + profile[i + 1].x);
            float orientation = outward < 0f ? -1f : 1f;

            Vector2 SegmentNormal(int i)
            {
                Vector2 d = (profile[i + 1] - profile[i]).normalized;
                return new Vector2(d.y, -d.x) * orientation;
            }

            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 own = SegmentNormal(i);
                Vector2 start = i > 0 ? Blend(own, SegmentNormal(i - 1)) : own;
                Vector2 end = i < profile.Length - 2 ? Blend(own, SegmentNormal(i + 1)) : own;
                int first = builder.Positions.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / sides;
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    foreach ((Vector2 p, Vector2 n) in new[] { (profile[i], start), (profile[i + 1], end) })
                        builder.Add(radial * p.x + Vector3.up * p.y, radial * n.x + Vector3.up * n.y, new Vector2(angle * 0.1f, p.y + p.x));
                }
                for (int s = 0; s < sides; s++)
                {
                    int k = first + s * 2;
                    builder.Quad(k, k + 1, k + 3, k + 2);
                }
            }
            return builder.ToMesh(name);

            // Au-delà de 40 degrés entre deux segments, on garde une arête franche.
            static Vector2 Blend(Vector2 own, Vector2 other) => Vector2.Angle(own, other) < 40f ? (own + other).normalized : own;
        }

        /// <summary>Câble souple passant par les points donnés.</summary>
        public static Mesh Cable(string name, float radius, params Vector3[] points)
        {
            const int sides = 8, steps = 10;
            var path = new List<Vector3>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 p0 = points[Math.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Math.Min(i + 2, points.Length - 1)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    path.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            path.Add(points[points.Length - 1]);

            var builder = new Builder();
            Vector3 up = Vector3.up;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 forward = (path[Math.Min(i + 1, path.Count - 1)] - path[Math.Max(i - 1, 0)]).normalized;
                Vector3 right = Vector3.Cross(up, forward);
                right = right.sqrMagnitude < 1e-4f ? Vector3.Cross(Vector3.forward, forward).normalized : right.normalized;
                up = Vector3.Cross(forward, right); // repère transporté le long du câble : pas de torsion brusque
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / sides;
                    Vector3 normal = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    builder.Add(path[i] + normal * radius, normal, new Vector2(s / (float)sides, i * 0.1f));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int k = i * (sides + 1) + s;
                builder.Quad(k, k + 1, k + sides + 2, k + sides + 1);
            }
            return builder.ToMesh(name);
        }

        /// <summary>Rectangle vertical tourné vers -Z, l'image entière dessus.</summary>
        public static Mesh Picture(string name, float width, float height)
        {
            var builder = new Builder();
            var corners = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            foreach (Vector2 c in corners)
                builder.Add(new Vector3((c.x - 0.5f) * width, (c.y - 0.5f) * height, 0f), Vector3.back, c);
            builder.Quad(0, 1, 2, 3);
            return builder.ToMesh(name);
        }

        /// <summary>Disque vertical tourné vers -Z, l'image entière dessus.</summary>
        public static Mesh Disc(string name, float radius, int sides)
        {
            var builder = new Builder();
            builder.Add(Vector3.zero, Vector3.back, Vector2.one * 0.5f);
            for (int i = 0; i <= sides; i++)
            {
                var at = new Vector2(Mathf.Cos(i * Mathf.PI * 2f / sides), Mathf.Sin(i * Mathf.PI * 2f / sides));
                builder.Add(at * radius, Vector3.back, at * 0.5f + Vector2.one * 0.5f);
            }
            for (int i = 1; i <= sides; i++) builder.Triangle(0, i, i + 1);
            return builder.ToMesh(name);
        }

        /// <summary>Rideau ondulé, suspendu sous l'origine.</summary>
        public static Mesh Curtain(string name, float width, float height, int folds, float depth)
        {
            var builder = new Builder();
            int columns = folds * 12;
            for (int i = 0; i <= columns; i++)
            {
                float t = i / (float)columns, phase = t * folds * 2f * Mathf.PI;
                float slope = Mathf.Cos(phase) * depth * folds * 2f * Mathf.PI / width;
                Vector3 normal = new Vector3(slope, 0f, -1f).normalized;
                foreach (float y in new[] { 0f, -height })
                    builder.Add(new Vector3((t - 0.5f) * width, y, Mathf.Sin(phase) * depth), normal, new Vector2(t * width * 1.6f, y));
            }
            for (int i = 0; i < columns; i++) builder.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2);
            return builder.ToMesh(name);
        }
    }
}
