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
    }
}
