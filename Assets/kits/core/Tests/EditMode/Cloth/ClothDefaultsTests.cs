using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class ClothDefaultsTests
    {
        [Test]
        public void MotionDefaultsAreFixed()
        {
            Assert.That(ClothMotionSpec.DefaultStretchCompliance, Is.EqualTo(0f));
            Assert.That(ClothMotionSpec.DefaultBendCompliance, Is.EqualTo(0.0001f));
            Assert.That(ClothMotionSpec.DefaultShapeCompliance, Is.EqualTo(0.001f));
            Assert.That(ClothMotionSpec.DefaultDamping, Is.EqualTo(0.05f));
            Assert.That(ClothMotionSpec.DefaultGravityScale, Is.EqualTo(1f));
            Assert.That(ClothMotionSpec.DefaultWorldInertiaScale, Is.EqualTo(1f));
            Assert.That(ClothMotionSpec.DefaultLocalInertiaScale, Is.EqualTo(1f));
            Assert.That(ClothMotionSpec.DefaultMaxDistance, Is.EqualTo(0.2f));
            Assert.That(ClothMotionSpec.DefaultSubsteps, Is.EqualTo(4));
            Assert.That(ClothMotionSpec.DefaultIterations, Is.EqualTo(2));
            Assert.That(ClothMotionSpec.DefaultTargetFrequency, Is.EqualTo(60f));
        }

        [Test]
        public void ANewMotionSpecStartsAtTheDefaults()
        {
            var motion = new ClothMotionSpec();

            Assert.That(motion.StretchCompliance, Is.EqualTo(ClothMotionSpec.DefaultStretchCompliance));
            Assert.That(motion.BendCompliance, Is.EqualTo(ClothMotionSpec.DefaultBendCompliance));
            Assert.That(motion.ShapeCompliance, Is.EqualTo(ClothMotionSpec.DefaultShapeCompliance));
            Assert.That(motion.Damping, Is.EqualTo(ClothMotionSpec.DefaultDamping));
            Assert.That(motion.GravityScale, Is.EqualTo(ClothMotionSpec.DefaultGravityScale));
            Assert.That(motion.WorldInertiaScale, Is.EqualTo(ClothMotionSpec.DefaultWorldInertiaScale));
            Assert.That(motion.LocalInertiaScale, Is.EqualTo(ClothMotionSpec.DefaultLocalInertiaScale));
            Assert.That(motion.MaxDistance, Is.EqualTo(ClothMotionSpec.DefaultMaxDistance));
            Assert.That(motion.Substeps, Is.EqualTo(ClothMotionSpec.DefaultSubsteps));
            Assert.That(motion.Iterations, Is.EqualTo(ClothMotionSpec.DefaultIterations));
            Assert.That(motion.TargetFrequency, Is.EqualTo(ClothMotionSpec.DefaultTargetFrequency));
            Assert.DoesNotThrow(motion.Validate);
        }

        [Test]
        public void CollisionDefaultsAreFixed()
        {
            var collision = new ClothCollisionSpec();

            Assert.That(ClothCollisionSpec.DefaultThickness, Is.EqualTo(0.01f));
            Assert.That(ClothCollisionSpec.DefaultFriction, Is.EqualTo(0.1f));
            Assert.That(ClothCollisionSpec.DefaultSelfCollision, Is.False);
            Assert.That(collision.Thickness, Is.EqualTo(ClothCollisionSpec.DefaultThickness));
            Assert.That(collision.Friction, Is.EqualTo(ClothCollisionSpec.DefaultFriction));
            Assert.That(collision.SelfCollision, Is.EqualTo(ClothCollisionSpec.DefaultSelfCollision));
            Assert.That(collision.ColliderIds, Is.Empty);
        }

        [Test]
        public void PartDefaultsAreFixed()
        {
            var part = new ClothPart("skirt");

            Assert.That(ClothPart.DefaultLightweight, Is.False);
            Assert.That(ClothPart.DefaultReduction, Is.EqualTo(ClothReductionKind.None));
            Assert.That(ClothPart.DefaultReductionRatio, Is.EqualTo(0.7f));
            Assert.That(ClothReduction.DefaultBoundaryWeight, Is.EqualTo(1000f));
            Assert.That(ClothReduction.DefaultMinNormalDot, Is.EqualTo(0.2f));
            Assert.That(ClothReduction.Instance.BoundaryWeight, Is.EqualTo(ClothReduction.DefaultBoundaryWeight));
            Assert.That(ClothReduction.Instance.MinNormalDot, Is.EqualTo(ClothReduction.DefaultMinNormalDot));
            Assert.That(ClothPart.DefaultRemeshEdgeScale, Is.EqualTo(1.5f));
            Assert.That(ClothPart.DefaultRemeshIterations, Is.EqualTo(5));
            Assert.That(ClothRemesh.DefaultMinFreePin, Is.EqualTo(0.5f));
            Assert.That(ClothRemesh.DefaultBoundaryTolerance, Is.EqualTo(0.1f));
            Assert.That(ClothRemesh.DefaultMinNormalDot, Is.EqualTo(0.2f));
            Assert.That(ClothRemesh.DefaultFlipNormalDot, Is.EqualTo(0.9f));
            Assert.That(ClothRemesh.Instance.MinFreePin, Is.EqualTo(ClothRemesh.DefaultMinFreePin));
            Assert.That(ClothRemesh.Instance.BoundaryTolerance, Is.EqualTo(ClothRemesh.DefaultBoundaryTolerance));
            Assert.That(ClothRemesh.Instance.MinNormalDot, Is.EqualTo(ClothRemesh.DefaultMinNormalDot));
            Assert.That(ClothRemesh.Instance.FlipNormalDot, Is.EqualTo(ClothRemesh.DefaultFlipNormalDot));
            Assert.That(part.ReductionBoundaryWeight, Is.EqualTo(ClothReduction.DefaultBoundaryWeight));
            Assert.That(part.ReductionMinNormalDot, Is.EqualTo(ClothReduction.DefaultMinNormalDot));
            Assert.That(part.RemeshMinFreePin, Is.EqualTo(ClothRemesh.DefaultMinFreePin));
            Assert.That(part.RemeshBoundaryTolerance, Is.EqualTo(ClothRemesh.DefaultBoundaryTolerance));
            Assert.That(part.RemeshMinNormalDot, Is.EqualTo(ClothRemesh.DefaultMinNormalDot));
            Assert.That(part.RemeshFlipNormalDot, Is.EqualTo(ClothRemesh.DefaultFlipNormalDot));
            Assert.That(part.RemeshEdgeScale, Is.EqualTo(ClothPart.DefaultRemeshEdgeScale));
            Assert.That(part.RemeshIterations, Is.EqualTo(ClothPart.DefaultRemeshIterations));
            Assert.That(ClothPart.DefaultWeldDistance, Is.EqualTo(0.0001f));
            Assert.That(part.Id, Is.EqualTo("skirt"));
            Assert.That(part.WeldDistance, Is.EqualTo(ClothPart.DefaultWeldDistance));
            Assert.That(part.Lightweight, Is.EqualTo(ClothPart.DefaultLightweight));
            Assert.That(part.Reduction, Is.EqualTo(ClothPart.DefaultReduction));
            Assert.That(part.ReductionRatio, Is.EqualTo(ClothPart.DefaultReductionRatio));
            Assert.That(part.Motion.Substeps, Is.EqualTo(ClothMotionSpec.DefaultSubsteps));
            Assert.That(part.Collision.Thickness, Is.EqualTo(ClothCollisionSpec.DefaultThickness));
        }

        [Test]
        public void ColliderDefaultsAreFixed()
        {
            Assert.That(ClothCollider.DefaultKind, Is.EqualTo(ClothColliderKind.Sphere));
            Assert.That(ClothCollider.DefaultAxis, Is.EqualTo(ClothColliderAxis.Y));
            Assert.That(ClothCollider.DefaultRadius, Is.EqualTo(0.05f));
            Assert.That(ClothCollider.DefaultLength, Is.EqualTo(0.2f));
        }

        [Test]
        public void MotionValuesOutsideTheirRangeAreRefused()
        {
            var motion = new ClothMotionSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => motion.StretchCompliance = -1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Damping = 1.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.GravityScale = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Substeps = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.Iterations = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => motion.TargetFrequency = 0.5f);
            Assert.That(motion.Substeps, Is.EqualTo(ClothMotionSpec.DefaultSubsteps));
        }

        [Test]
        public void AnUnpaintedPartSimulatesEveryVertexAndPinsNone()
        {
            var part = new ClothPart("hair");

            Assert.That(part.SimulationWeightAt(10), Is.EqualTo(ClothPart.FreeWeight));
            Assert.That(part.PinWeightAt(10), Is.EqualTo(ClothPart.FreeWeight));
            Assert.DoesNotThrow(() => part.Validate(81));
        }

        [Test]
        public void PaintedWeightsMustMatchTheVertexCountAndStayBetweenZeroAndOne()
        {
            var part = new ClothPart("hair");
            part.SetPinWeights(new[] { 0f, 0.5f, 1f });

            Assert.That(part.PinWeightAt(1), Is.EqualTo(0.5f));
            Assert.Throws<ArgumentException>(() => part.Validate(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => part.SetSimulationWeights(new[] { 1.5f }));
        }

        [Test]
        public void AWeldDistanceBelowZeroOrInfiniteIsRefused()
        {
            var part = new ClothPart("hair");

            Assert.Throws<ArgumentOutOfRangeException>(() => part.WeldDistance = -0.001f);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.WeldDistance = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => part.WeldDistance = float.NaN);
            part.WeldDistance = 0f;
            Assert.That(part.WeldDistance, Is.EqualTo(0f));
        }

        [Test]
        public void ClothSettingCanBeMadeFromTheCreateMenu()
        {
            var menu = typeof(ClothSetting).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Is.EqualTo("Game Kit/Cloth Setting"));
        }

        [Test]
        public void ANewClothSettingHasNoParts()
        {
            var setting = ScriptableObject.CreateInstance<ClothSetting>();
            try
            {
                Assert.That(setting.Parts, Is.Empty);
                Assert.That(setting.Cooked, Is.Empty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }
    }
}
