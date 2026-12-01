using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothColliderTests
    {
        private const float _tolerance = 1e-4f;

        private ClothTestRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = ClothTestMeshes.CreateRig(ClothTestMeshes.CreatePlane());
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
        }

        [Test]
        public void ASphereFollowsItsBone()
        {
            var collider = Attach(_rig.Bones[1]);
            collider.Center = new Vector3(0f, 0f, 0.1f);

            AssertPoint(collider.GetWorldShape().Start, new float3(0f, -1f, 0.1f));

            _rig.Bones[1].position = new Vector3(2f, -1f, 0f);
            var shape = collider.GetWorldShape();

            Assert.That(shape.Kind, Is.EqualTo(ClothColliderKind.Sphere));
            AssertPoint(shape.Start, new float3(2f, -1f, 0.1f));
            AssertPoint(shape.End, shape.Start);
            Assert.That(shape.Radius, Is.EqualTo(ClothCollider.DefaultRadius).Within(_tolerance));
        }

        [Test]
        public void ASphereOnAChildBoneMovesWithTheParentBone()
        {
            var collider = Attach(_rig.Bones[1]);

            _rig.Bones[0].position = new Vector3(0f, 3f, 0f);

            AssertPoint(collider.GetWorldShape().Start, new float3(0f, 2f, 0f));
        }

        [Test]
        public void ACapsuleTurnsWithItsBone()
        {
            var collider = Attach(_rig.Bones[0]);
            collider.Kind = ClothColliderKind.Capsule;
            collider.Length = 0.4f;
            collider.Radius = 0.1f;

            var upright = collider.GetWorldShape();
            AssertPoint(upright.Start, new float3(0f, -0.2f, 0f));
            AssertPoint(upright.End, new float3(0f, 0.2f, 0f));

            _rig.Bones[0].rotation = Quaternion.Euler(0f, 0f, -90f);
            var turned = collider.GetWorldShape();

            Assert.That(turned.Kind, Is.EqualTo(ClothColliderKind.Capsule));
            AssertPoint(turned.Start, new float3(-0.2f, 0f, 0f));
            AssertPoint(turned.End, new float3(0.2f, 0f, 0f));
            Assert.That(turned.Radius, Is.EqualTo(0.1f).Within(_tolerance));
        }

        [Test]
        public void TheRadiusGrowsWithTheLargestBoneScale()
        {
            var collider = Attach(_rig.Bones[0]);
            _rig.Bones[0].localScale = new Vector3(1f, 3f, -2f);

            Assert.That(collider.GetWorldShape().Radius, Is.EqualTo(ClothCollider.DefaultRadius * 3f).Within(_tolerance));
        }

        [Test]
        public void TheClosestPointOnACapsuleAxisStaysBetweenItsEnds()
        {
            var shape = ClothColliderShape.Capsule(new float3(0f, 0f, 0f), new float3(0f, 1f, 0f), 0.1f);

            AssertPoint(shape.ClosestPointOnAxis(new float3(1f, 0.5f, 0f)), new float3(0f, 0.5f, 0f));
            AssertPoint(shape.ClosestPointOnAxis(new float3(0f, 3f, 0f)), new float3(0f, 1f, 0f));
            AssertPoint(shape.ClosestPointOnAxis(new float3(0f, -3f, 0f)), new float3(0f, 0f, 0f));
            AssertPoint(ClothColliderShape.Sphere(new float3(1f, 2f, 3f), 0.1f).ClosestPointOnAxis(float3.zero), new float3(1f, 2f, 3f));
        }

        [Test]
        public void NegativeSizesAreRefused()
        {
            var collider = Attach(_rig.Bones[0]);

            Assert.Throws<System.ArgumentOutOfRangeException>(() => collider.Radius = -0.1f);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => collider.Length = -0.1f);
        }

        private static ClothCollider Attach(Transform bone)
        {
            var collider = bone.gameObject.AddComponent<ClothCollider>();
            collider.Id = bone.name;
            return collider;
        }

        private static void AssertPoint(float3 actual, float3 expected)
        {
            Assert.That(math.distance(actual, expected), Is.LessThan(_tolerance), $"{actual} is not {expected}");
        }
    }
}
