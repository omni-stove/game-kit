using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class StandInShapesTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("StandInRoot");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void ABoxIsTheBuiltinCubeScaledToItsSizeUnderTheParent()
        {
            var box = StandInShapes.Box("Box", _root.transform, new Vector3(2f, 3f, 4f), Color.red, null);

            Assert.That(box.name, Is.EqualTo("Box"));
            Assert.That(box.transform.parent, Is.SameAs(_root.transform));
            Assert.That(box.transform.localScale, Is.EqualTo(new Vector3(2f, 3f, 4f)));
            Assert.That(box.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            Assert.That(box.GetComponent<StandInTint>().Color, Is.EqualTo(Color.red));
            Assert.That(box.GetComponent<Collider>(), Is.Null, "collisions are not the stand-in's job");
        }

        [Test]
        public void ACapsuleIsScaledFromTheBuiltinCapsuleToItsRadiusAndHeight()
        {
            var capsule = StandInShapes.Capsule("Capsule", _root.transform, 0.4f, 1.8f, Color.blue, null);

            Assert.That(capsule.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(capsule.transform.localScale, Is.EqualTo(new Vector3(0.4f / 0.5f, 1.8f / 2f, 0.4f / 0.5f)));
            Assert.That(StandInShapes.BuiltinCapsuleRadius, Is.EqualTo(0.5f));
            Assert.That(StandInShapes.BuiltinCapsuleHeight, Is.EqualTo(2f));
        }

        [Test]
        public void AGivenMaterialIsKeptAndTheColorGoesToThePropertyBlock()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var box = StandInShapes.Box("Box", _root.transform, Vector3.one, Color.green, material);
                var renderer = box.GetComponent<MeshRenderer>();
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);

                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.green));
                Assert.That(block.GetColor("_Color"), Is.EqualTo(Color.green));
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void ChangingTheTintRepaintsTheShape()
        {
            var box = StandInShapes.Box("Box", _root.transform, Vector3.one, Color.green, null);
            var tint = box.GetComponent<StandInTint>();
            var block = new MaterialPropertyBlock();

            tint.Color = Color.yellow;
            box.GetComponent<MeshRenderer>().GetPropertyBlock(block);

            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.yellow));
        }

        [Test]
        public void TheFlatShapesAreSharedDiameterOneMeshesFacingTheCamera()
        {
            AssertFlat(StandInShapes.Circle(), StandInShapes.CircleSegments + 1, StandInShapes.CircleSegments);
            AssertFlat(StandInShapes.Triangle(), 3, 1);
            AssertFlat(StandInShapes.Quad(), 4, 2);
            Assert.That(StandInShapes.Circle(), Is.SameAs(StandInShapes.Circle()));
            Assert.That(StandInShapes.Triangle().bounds.max.y, Is.EqualTo(0.5f).Within(1e-5f), "the tip points up");
            Assert.That(StandInShapes.Circle().name, Is.EqualTo(StandInShapes.CircleMeshName));
            Assert.That(StandInShapes.Triangle().name, Is.EqualTo(StandInShapes.TriangleMeshName));
            Assert.That(StandInShapes.Quad().name, Is.EqualTo(StandInShapes.QuadMeshName));
        }

        [Test]
        public void AFlatShapeIsTintedCastsNoShadowAndKeepsAGivenMaterial()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader"));
            try
            {
                var shape = StandInShapes.Flat("Flat", _root.transform, StandInShapes.Circle(), Color.cyan, material);
                var renderer = shape.GetComponent<MeshRenderer>();

                Assert.That(shape.transform.parent, Is.SameAs(_root.transform));
                Assert.That(shape.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(StandInShapes.Circle()));
                Assert.That(shape.GetComponent<StandInTint>().Color, Is.EqualTo(Color.cyan));
                Assert.That(renderer.sharedMaterial, Is.SameAs(material));
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
                Assert.That(renderer.receiveShadows, Is.False);
                Assert.That(shape.GetComponent<Collider>(), Is.Null, "collisions are not the stand-in's job");
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        [Test]
        public void WithoutAMaterialAFlatShapeTakesTheSharedUnlitOne()
        {
            var unlit = StandInShapes.UnlitMaterial(null);
            if (unlit == null)
            {
                Assert.Ignore("no stand-in shader is available in this editor");
            }

            var shape = StandInShapes.Flat("Flat", _root.transform, StandInShapes.Quad(), Color.white, null);

            Assert.That(shape.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(unlit));
            Assert.That(StandInShapes.UnlitMaterial(null), Is.SameAs(unlit));
            Assert.That(unlit.hideFlags & HideFlags.DontSave, Is.EqualTo(HideFlags.DontSave));
        }

        [Test]
        public void TheStarHasTenFacesOnEachSide()
        {
            var mesh = StandInShapes.BuildStar(1f, StandInShapes.StarInnerRatio, StandInShapes.StarDepthRatio);
            try
            {
                Assert.That(mesh.triangles.Length / 3, Is.EqualTo(StandInShapes.StarPoints * 2 * 2));
                Assert.That(mesh.vertexCount, Is.EqualTo(StandInShapes.StarPoints * 2 * 2 * 3), "each face has its own corners for a sharp shading");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheStarReachesItsRadiusAtTheTopPointAndItsDepthFrontAndBack()
        {
            var mesh = StandInShapes.BuildStar(2f, 0.5f, 0.25f);
            try
            {
                var bounds = mesh.bounds;

                Assert.That(bounds.max.y, Is.EqualTo(2f).Within(1e-4f), "the first point is straight up");
                Assert.That(bounds.max.z, Is.EqualTo(0.25f).Within(1e-4f));
                Assert.That(bounds.min.z, Is.EqualTo(-0.25f).Within(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void EveryFaceOfTheStarTurnsAwayFromTheMiddle()
        {
            var mesh = StandInShapes.BuildStar(1f, StandInShapes.StarInnerRatio, StandInShapes.StarDepthRatio);
            try
            {
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    var a = vertices[triangles[i]];
                    var b = vertices[triangles[i + 1]];
                    var c = vertices[triangles[i + 2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    Assert.That(Vector3.Dot(normal, (a + b + c) / 3f), Is.GreaterThan(0f), "face " + (i / 3));
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void TheStandInStarIsTintedAndSizedByItsRadius()
        {
            var star = StandInShapes.Star("Star", _root.transform, 0.5f, Color.yellow, null);

            Assert.That(star.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(StandInShapes.StarMesh()));
            Assert.That(StandInShapes.StarMesh().name, Is.EqualTo(StandInShapes.StarMeshName));
            Assert.That(star.GetComponent<StandInTint>().Color, Is.EqualTo(Color.yellow));
            Assert.That(star.transform.localScale, Is.EqualTo(Vector3.one * 0.5f));
            Assert.That(star.GetComponent<Collider>(), Is.Null, "the game keeps the collisions");
        }

        [Test]
        public void TheIdHashIsThe32BitFnv1aTheKitsUsedBefore()
        {
            Assert.That(StandInShapes.IdHash(string.Empty), Is.EqualTo(0x811c9dc5u));
            Assert.That(StandInShapes.IdHash(null), Is.EqualTo(0x811c9dc5u), "a missing id hashes like an empty one");
            Assert.That(StandInShapes.IdHash("a"), Is.EqualTo(0xe40c292cu));
            Assert.That(StandInShapes.IdHash("foobar"), Is.EqualTo(0xbf9cf968u));
        }

        [Test]
        public void AnIdAlwaysGetsTheSameHueFromItsHash()
        {
            Assert.That(StandInShapes.IdColor("a", 0.5f, 0.8f), Is.EqualTo(Color.HSVToRGB(340f / 360f, 0.5f, 0.8f)));
            Assert.That(StandInShapes.IdColor("foobar", 0.5f, 0.8f), Is.EqualTo(Color.HSVToRGB(160f / 360f, 0.5f, 0.8f)));
            Assert.That(StandInShapes.IdColor(string.Empty, 1f, 1f), Is.EqualTo(Color.HSVToRGB(61f / 360f, 1f, 1f)));
            Assert.That(StandInShapes.IdColor("cellar", 0.3f, 0.5f), Is.EqualTo(StandInShapes.IdColor("cellar", 0.3f, 0.5f)));
        }

        [Test]
        public void TheFallbackMaterialIsSharedAndNotSaved()
        {
            var first = StandInShapes.FallbackMaterial();
            if (first == null)
            {
                Assert.Ignore("no stand-in shader is available in this editor");
            }

            Assert.That(StandInShapes.FallbackMaterial(), Is.SameAs(first));
            Assert.That(first.name, Is.EqualTo(StandInShapes.FallbackMaterialName));
            Assert.That(first.hideFlags & HideFlags.DontSave, Is.EqualTo(HideFlags.DontSave));
        }

        private static void AssertFlat(Mesh mesh, int vertexCount, int triangleCount)
        {
            Assert.That(mesh.vertexCount, Is.EqualTo(vertexCount), mesh.name);
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(triangleCount), mesh.name);
            Assert.That(mesh.bounds.size.x, Is.EqualTo(1f).Within(1e-5f), mesh.name);
            Assert.That(mesh.bounds.size.y, Is.EqualTo(1f).Within(1e-5f), mesh.name);
            Assert.That(mesh.bounds.size.z, Is.EqualTo(0f).Within(1e-5f), mesh.name);
            Assert.That(mesh.hideFlags & HideFlags.DontSave, Is.EqualTo(HideFlags.DontSave), mesh.name);

            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            for (var i = 0; i < triangles.Length; i += 3)
            {
                var normal = Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]], vertices[triangles[i + 2]] - vertices[triangles[i]]);
                Assert.That(normal.z, Is.LessThan(0f), mesh.name + " face " + (i / 3) + " faces -Z, toward the camera");
            }
        }
    }
}
