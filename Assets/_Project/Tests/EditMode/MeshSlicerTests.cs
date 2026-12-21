using System.Linq;
using NUnit.Framework;
using SquishyBump.Hazards;
using UnityEngine;

namespace SquishyBump.Tests.EditMode
{
    public sealed class MeshSlicerTests
    {
        [Test]
        public void Disc_SplitsIntoInnerAndOuterWithoutLosingArea()
        {
            var disc = AnnulusMesh.Build(0f, 8f, 64);

            MeshSlicer.Split(disc, Matrix4x4.identity, Vector3.zero, 4f, out var inner, out var outer);

            Assert.That(inner.vertices.Max(v => new Vector2(v.x, v.z).magnitude), Is.LessThanOrEqualTo(4.001f));
            Assert.That(outer.vertices.Min(v => new Vector2(v.x, v.z).magnitude), Is.GreaterThanOrEqualTo(3.99f));
            Assert.That(Area(inner) + Area(outer), Is.EqualTo(Area(disc)).Within(0.01f));
            Object.DestroyImmediate(disc);
            Object.DestroyImmediate(inner);
            Object.DestroyImmediate(outer);
        }

        private static float Area(Mesh mesh)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            var area = 0f;
            for (var i = 0; i < t.Length; i += 3)
                area += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude * 0.5f;
            return area;
        }
    }
}
