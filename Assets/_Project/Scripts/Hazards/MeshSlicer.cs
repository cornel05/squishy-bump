using System.Collections.Generic;
using UnityEngine;

namespace SquishyBump.Hazards
{
    /// <summary>Splits a mesh by a vertical cylinder (approximated by a 64-gon), so a floor can fall ring by ring.</summary>
    public static class MeshSlicer
    {
        private const int Sides = 64;

        private struct Vertex
        {
            public Vector3 Position, Normal;
            public Vector2 Uv;

            public static Vertex Lerp(in Vertex a, in Vertex b, float t) => new()
            {
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                Uv = Vector2.Lerp(a.Uv, b.Uv, t),
            };
        }

        private sealed class Builder
        {
            private readonly List<Vector3> positions = new(), normals = new();
            private readonly List<Vector2> uvs = new();
            private readonly List<int>[] triangles;

            public Builder(int subMeshes)
            {
                triangles = new List<int>[subMeshes];
                for (var i = 0; i < subMeshes; i++) triangles[i] = new List<int>();
            }

            public void Add(int subMesh, IReadOnlyList<Vertex> polygon)
            {
                if (polygon.Count < 3) return;
                var first = positions.Count;
                foreach (var v in polygon)
                {
                    positions.Add(v.Position);
                    normals.Add(v.Normal);
                    uvs.Add(v.Uv);
                }
                for (var i = 2; i < polygon.Count; i++)
                {
                    triangles[subMesh].Add(first);
                    triangles[subMesh].Add(first + i - 1);
                    triangles[subMesh].Add(first + i);
                }
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.subMeshCount = triangles.Length;
                for (var i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateBounds();
                if (positions.Count > 0) mesh.RecalculateTangents();
                return mesh;
            }
        }

        /// <summary>
        /// <paramref name="toWorld"/> places the source; both results are in world space. A positive height under the
        /// top of the source also closes each cut face with a wall, so a thick floor does not look hollow.
        /// </summary>
        public static void Split(Mesh source, Matrix4x4 toWorld, Vector3 center, float radius,
            out Mesh inner, out Mesh outer)
        {
            var positions = source.vertices;
            var normals = source.normals;
            var uvs = source.uv;
            var normalMatrix = toWorld.inverse.transpose;
            var flip = toWorld.determinant < 0f;
            var inside = new Builder(source.subMeshCount);
            var outside = new Builder(source.subMeshCount);
            var apothem = radius * Mathf.Cos(Mathf.PI / Sides);
            var min = float.MaxValue;
            var max = float.MinValue;
            foreach (var p in positions)
            {
                var y = toWorld.MultiplyPoint3x4(p).y;
                min = Mathf.Min(min, y);
                max = Mathf.Max(max, y);
            }

            for (var subMesh = 0; subMesh < source.subMeshCount; subMesh++)
            {
                var indices = source.GetTriangles(subMesh);
                for (var t = 0; t < indices.Length; t += 3)
                {
                    var polygon = new List<Vertex>(3);
                    for (var c = 0; c < 3; c++)
                    {
                        var i = indices[t + (flip ? 2 - c : c)];
                        polygon.Add(new Vertex
                        {
                            Position = toWorld.MultiplyPoint3x4(positions[i]),
                            Normal = normals.Length > i ? normalMatrix.MultiplyVector(normals[i]).normalized : Vector3.up,
                            Uv = uvs.Length > i ? uvs[i] : Vector2.zero,
                        });
                    }

                    for (var side = 0; side < Sides && polygon.Count > 0; side++)
                    {
                        Clip(polygon, center, Direction(side + 0.5f), apothem, out var kept, out var cut);
                        outside.Add(subMesh, cut);
                        polygon = kept;
                    }
                    inside.Add(subMesh, polygon);
                }
            }

            if (max - min > 0.05f) AddWalls(inside, outside, center, radius, min, max);
            inner = inside.Build(source.name + " inner");
            outer = outside.Build(source.name + " outer");
        }

        private static Vector3 Direction(float side)
        {
            var angle = side * Mathf.PI * 2f / Sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private static void Clip(List<Vertex> polygon, Vector3 center, Vector3 normal, float apothem,
            out List<Vertex> kept, out List<Vertex> cut)
        {
            kept = new List<Vertex>();
            cut = new List<Vertex>();
            for (var i = 0; i < polygon.Count; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Count];
                var da = Vector3.Dot(a.Position - center, normal) - apothem;
                var db = Vector3.Dot(b.Position - center, normal) - apothem;
                (da <= 0f ? kept : cut).Add(a);
                if (da <= 0f == db <= 0f) continue;
                var crossing = Vertex.Lerp(a, b, da / (da - db));
                kept.Add(crossing);
                cut.Add(crossing);
            }
        }

        private static void AddWalls(Builder inside, Builder outside, Vector3 center, float radius, float min, float max)
        {
            // Just under the top, so the wall never z-fights the floor surface.
            max -= 0.01f;
            for (var side = 0; side < Sides; side++)
            {
                var a = center + Direction(side) * radius;
                var b = center + Direction(side + 1) * radius;
                var normal = Direction(side + 0.5f);
                Vertex At(Vector3 p, float y, float u, Vector3 n) =>
                    new() { Position = new Vector3(p.x, y, p.z), Normal = n, Uv = new Vector2(u, y) };
                var u0 = side * radius * Mathf.PI * 2f / Sides;
                var u1 = (side + 1) * radius * Mathf.PI * 2f / Sides;
                inside.Add(0, new[] { At(a, min, u0, normal), At(a, max, u0, normal), At(b, max, u1, normal), At(b, min, u1, normal) });
                outside.Add(0, new[] { At(b, min, u1, -normal), At(b, max, u1, -normal), At(a, max, u0, -normal), At(a, min, u0, -normal) });
            }
        }
    }
}
