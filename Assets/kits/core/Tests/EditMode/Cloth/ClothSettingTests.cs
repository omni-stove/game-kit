using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothSettingTests
    {
        private ClothSetting _setting;
        private Mesh _mesh;

        [SetUp]
        public void SetUp()
        {
            _mesh = ClothTestMeshes.CreatePlane(1, 1);
            _setting = ScriptableObject.CreateInstance<ClothSetting>();
            _setting.Mesh = _mesh;
            _setting.SetParts(new[] { new ClothPart("front"), new ClothPart("back") });
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_setting);
            UnityEngine.Object.DestroyImmediate(_mesh);
        }

        [Test]
        public void PartsAreFoundByTheirId()
        {
            Assert.That(_setting.FindPart("back").Id, Is.EqualTo("back"));
            Assert.That(_setting.FindPart("side"), Is.Null);
        }

        [Test]
        public void TwoPartsCannotShareAnId()
        {
            Assert.Throws<ArgumentException>(() => _setting.SetParts(new[] { new ClothPart("front"), new ClothPart("front") }));
            Assert.That(_setting.Parts.Count, Is.EqualTo(2));
        }

        [Test]
        public void CookingAPartAgainReplacesOnlyItsOwnOutput()
        {
            _setting.SetCooked(Quad("front", 0.1f));
            _setting.SetCooked(Quad("back", 0.2f));
            _setting.SetCooked(Quad("front", 0.3f));

            Assert.That(_setting.Cooked.Count, Is.EqualTo(2));
            Assert.That(_setting.FindCooked("front").StretchConstraints[0].RestLength, Is.EqualTo(0.3f));
            Assert.That(_setting.FindCooked("back").StretchConstraints[0].RestLength, Is.EqualTo(0.2f));
        }

        [Test]
        public void CookedOutputForAnUnknownPartIsRefused()
        {
            Assert.Throws<ArgumentException>(() => _setting.SetCooked(Quad("side", 0.1f)));
        }

        [Test]
        public void ASettingWithoutAMeshDoesNotValidate()
        {
            _setting.Mesh = null;

            Assert.Throws<InvalidOperationException>(_setting.Validate);
        }

        [Test]
        public void ASettingWithAMeshAndUnpaintedPartsValidates()
        {
            Assert.DoesNotThrow(_setting.Validate);
        }

        [Test]
        public void CookedDataPointingPastItsParticlesIsRefused()
        {
            Assert.Throws<InvalidOperationException>(() => new ClothCookedData(
                "front",
                4,
                new Vector3[2],
                new BoneWeight[2],
                new[] { 1f, 1f },
                new[] { new ClothStretchConstraint(0, 2, 1f) },
                Array.Empty<ClothBendConstraint>(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>()));
        }

        [Test]
        public void CookedDataBindingAVertexPastTheMeshIsRefused()
        {
            Assert.Throws<InvalidOperationException>(() => new ClothCookedData(
                "front",
                4,
                new Vector3[3],
                new BoneWeight[3],
                new[] { 1f, 1f, 1f },
                Array.Empty<ClothStretchConstraint>(),
                Array.Empty<ClothBendConstraint>(),
                new[] { 4 },
                new[] { new ClothVertexBinding(0, 1, 2, new Vector3(1f, 0f, 0f), 0f) }));
        }

        [TestCase(new[] { 0, 1 })]
        [TestCase(new[] { 0, 1, 3 })]
        [TestCase(new[] { 0, 1, -1 })]
        public void CookedTrianglesThatAreNotWholeOrPointPastTheParticlesAreRefused(int[] triangles)
        {
            Assert.Throws<InvalidOperationException>(() => new ClothCookedData(
                "front",
                3,
                new Vector3[3],
                new BoneWeight[3],
                new[] { 1f, 1f, 1f },
                Array.Empty<ClothStretchConstraint>(),
                Array.Empty<ClothBendConstraint>(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>(),
                triangles));
        }

        [Test]
        public void CookedDataWithoutTrianglesHasNone()
        {
            var cooked = Quad("front", 0.1f);

            Assert.That(cooked.TriangleCount, Is.EqualTo(0));
            Assert.That(cooked.ParticleTriangles, Is.Empty);
        }

        [Test]
        public void CookedDataKnowsWhichMeshItWasCookedFor()
        {
            var cooked = Quad("front", 0.1f);

            Assert.That(cooked.IsCookedFor(_mesh.vertexCount), Is.True);
            Assert.That(cooked.IsCookedFor(_mesh.vertexCount + 1), Is.False);
        }

        private static ClothCookedData Quad(string partId, float restLength)
        {
            var positions = new[] { Vector3.zero, Vector3.right, Vector3.down, new Vector3(1f, -1f, 0f) };
            return new ClothCookedData(
                partId,
                positions.Length,
                positions,
                new BoneWeight[positions.Length],
                new[] { 0f, 0f, 1f, 1f },
                new[] { new ClothStretchConstraint(0, 1, restLength) },
                new[] { new ClothBendConstraint(1, 2, 0, 3, Mathf.PI) },
                new[] { 0, 1, 2, 3 },
                new[]
                {
                    new ClothVertexBinding(0, 1, 2, new Vector3(1f, 0f, 0f), 0f),
                    new ClothVertexBinding(0, 1, 2, new Vector3(0f, 1f, 0f), 0f),
                    new ClothVertexBinding(0, 1, 2, new Vector3(0f, 0f, 1f), 0f),
                    new ClothVertexBinding(1, 3, 2, new Vector3(0f, 1f, 0f), 0f),
                });
        }
    }
}
