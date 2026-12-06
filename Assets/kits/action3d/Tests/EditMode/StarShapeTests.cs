using Action3D.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Action3D.Tests
{
    public sealed class StarShapeTests
    {
        private Mesh _mesh;
        private GameObject _shape;

        [TearDown]
        public void TearDown()
        {
            if (_mesh != null)
            {
                Object.DestroyImmediate(_mesh);
            }

            if (_shape != null)
            {
                Object.DestroyImmediate(_shape);
            }
        }

        [Test]
        public void TheStarHasTenFacesOnEachSide()
        {
            _mesh = StarShape.Build(1f, StarShape.InnerRatio, StarShape.DepthRatio);

            Assert.That(_mesh.triangles.Length / 3, Is.EqualTo(StarShape.Points * 2 * 2));
            Assert.That(_mesh.vertexCount, Is.EqualTo(StarShape.Points * 2 * 2 * 3), "each face has its own corners for a sharp shading");
        }

        [Test]
        public void ItReachesItsRadiusAtTheTopPointAndItsDepthFrontAndBack()
        {
            _mesh = StarShape.Build(2f, 0.5f, 0.25f);
            var bounds = _mesh.bounds;

            Assert.That(bounds.max.y, Is.EqualTo(2f).Within(1e-4f), "the first point is straight up");
            Assert.That(bounds.max.z, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(bounds.min.z, Is.EqualTo(-0.25f).Within(1e-4f));
        }

        [Test]
        public void EveryFaceTurnsAwayFromTheMiddle()
        {
            _mesh = StarShape.Build(1f, StarShape.InnerRatio, StarShape.DepthRatio);
            var vertices = _mesh.vertices;
            var triangles = _mesh.triangles;

            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = vertices[triangles[i]];
                var b = vertices[triangles[i + 1]];
                var c = vertices[triangles[i + 2]];
                var normal = Vector3.Cross(b - a, c - a);
                Assert.That(Vector3.Dot(normal, (a + b + c) / 3f), Is.GreaterThan(0f), "face " + (i / 3));
            }
        }

        [Test]
        public void TheStandInIsTintedAndSizedByItsRadius()
        {
            _shape = StarShape.Create("Star", null, 0.5f, Color.yellow, null);

            Assert.That(_shape.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(StarShape.SharedMesh()));
            Assert.That(_shape.GetComponent<StandInTint>().Color, Is.EqualTo(Color.yellow));
            Assert.That(_shape.transform.localScale, Is.EqualTo(Vector3.one * 0.5f));
            Assert.That(_shape.GetComponent<Collider>(), Is.Null, "the game keeps the collisions");
        }
    }
}
