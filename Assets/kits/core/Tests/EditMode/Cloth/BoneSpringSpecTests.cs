using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public sealed class BoneSpringSpecTests
    {
        [Test]
        public void DefaultsAreFixed()
        {
            Assert.That(BoneSpringSpec.DefaultDamping, Is.EqualTo(0.1f));
            Assert.That(BoneSpringSpec.DefaultStiffness, Is.EqualTo(0.05f));
            Assert.That(BoneSpringSpec.DefaultGravityScale, Is.EqualTo(1f));
            Assert.That(BoneSpringSpec.DefaultWorldInertiaScale, Is.EqualTo(0.8f));
            Assert.That(BoneSpringSpec.DefaultKeepLength, Is.True);
            Assert.That(BoneSpringSpec.DefaultCollisionRadius, Is.EqualTo(0.02f));
            Assert.That(BoneSpringSpec.DefaultTargetFrequency, Is.EqualTo(60f));
            Assert.That(BoneSpringSpec.DefaultMaxSubsteps, Is.EqualTo(4));
            Assert.That(BoneSpringSpec.DefaultTeleportDistance, Is.EqualTo(1f));
        }

        [Test]
        public void ANewSpecStartsAtTheDefaults()
        {
            var spec = new BoneSpringSpec();

            Assert.That(spec.Damping, Is.EqualTo(BoneSpringSpec.DefaultDamping));
            Assert.That(spec.Stiffness, Is.EqualTo(BoneSpringSpec.DefaultStiffness));
            Assert.That(spec.GravityScale, Is.EqualTo(BoneSpringSpec.DefaultGravityScale));
            Assert.That(spec.WorldInertiaScale, Is.EqualTo(BoneSpringSpec.DefaultWorldInertiaScale));
            Assert.That(spec.KeepLength, Is.EqualTo(BoneSpringSpec.DefaultKeepLength));
            Assert.That(spec.CollisionRadius, Is.EqualTo(BoneSpringSpec.DefaultCollisionRadius));
            Assert.That(spec.TargetFrequency, Is.EqualTo(BoneSpringSpec.DefaultTargetFrequency));
            Assert.That(spec.MaxSubsteps, Is.EqualTo(BoneSpringSpec.DefaultMaxSubsteps));
            Assert.That(spec.TeleportDistance, Is.EqualTo(BoneSpringSpec.DefaultTeleportDistance));
            Assert.That(spec.StiffnessCurve.Evaluate(0f), Is.EqualTo(1f));
            Assert.That(spec.StiffnessCurve.Evaluate(1f), Is.EqualTo(1f));
            Assert.That(spec.DampingCurve.Evaluate(0.5f), Is.EqualTo(1f));
            Assert.DoesNotThrow(spec.Validate);
        }

        [Test]
        public void ValuesOutsideTheirRangeAreRefused()
        {
            var spec = new BoneSpringSpec();

            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Damping = 1.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Damping = -0.1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Stiffness = -0.1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.Stiffness = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.GravityScale = float.NaN);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.GravityScale = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.WorldInertiaScale = 2f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.CollisionRadius = -0.01f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.TargetFrequency = 0.5f);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.TargetFrequency = float.PositiveInfinity);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.MaxSubsteps = 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => spec.TeleportDistance = 0f);
            Assert.Throws<ArgumentNullException>(() => spec.StiffnessCurve = null);
            Assert.Throws<ArgumentNullException>(() => spec.DampingCurve = null);
            Assert.That(spec.Damping, Is.EqualTo(BoneSpringSpec.DefaultDamping));
            Assert.That(spec.MaxSubsteps, Is.EqualTo(BoneSpringSpec.DefaultMaxSubsteps));
        }

        [Test]
        public void ASerializedValueOutsideItsRangeFailsValidation()
        {
            var spec = new BoneSpringSpec();
            typeof(BoneSpringSpec).GetField("_stiffness", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(spec, 3f);

            Assert.Throws<ArgumentOutOfRangeException>(spec.Validate);
            Assert.Throws<ArgumentOutOfRangeException>(() => new BoneSpringSolver(spec));
        }

        [Test]
        public void ACloneDoesNotShareItsCurves()
        {
            var spec = new BoneSpringSpec { Stiffness = 0.3f };
            var copy = spec.Clone();

            copy.Stiffness = 0.9f;
            copy.StiffnessCurve.MoveKey(0, new Keyframe(0f, 0f));

            Assert.That(spec.Stiffness, Is.EqualTo(0.3f));
            Assert.That(spec.StiffnessCurve.Evaluate(0f), Is.EqualTo(1f));
            Assert.That(copy.StiffnessCurve.Evaluate(0f), Is.EqualTo(0f));
        }

        [Test]
        public void TheStiffnessCurveRunsFromRootToTip()
        {
            var spec = new BoneSpringSpec { Stiffness = 1f, Damping = 0f, KeepLength = false, StiffnessCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f) };
            var solver = new BoneSpringSolver(spec);
            var state = new BoneSpringState(3);
            solver.Reset(state, new[] { float3.zero, new float3(0.1f, 0f, 0f), new float3(0.2f, 0f, 0f) });

            var hanging = new[] { float3.zero, new float3(0f, -0.1f, 0f), new float3(0f, -0.2f, 0f) };
            solver.Simulate(state, hanging, 1, float3.zero, null);

            Assert.That(math.distance(state.Positions[1], new float3(0.05f, -0.05f, 0f)), Is.LessThan(1e-5f));
            Assert.That(math.distance(state.Positions[2], state.Positions[1] + new float3(0f, -0.1f, 0f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void SettingCanBeMadeFromTheCreateMenu()
        {
            var menu = typeof(BoneSpringSetting).GetCustomAttribute<CreateAssetMenuAttribute>();

            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.menuName, Is.EqualTo("Game Kit/Bone Spring Setting"));
        }

        [Test]
        public void SettingFindsCollidersByIdNotByName()
        {
            var setting = ScriptableObject.CreateInstance<BoneSpringSetting>();
            var named = new GameObject("head");
            var picked = new GameObject("collider");
            try
            {
                var namedCollider = named.AddComponent<ClothCollider>();
                namedCollider.Id = "skirt";
                var pickedCollider = picked.AddComponent<ClothCollider>();
                pickedCollider.Id = "head";
                picked.transform.position = new Vector3(1f, 2f, 3f);
                setting.SetColliderIds(new[] { "head" });

                var shapes = new List<ClothColliderShape>();
                setting.CollectShapes(new[] { namedCollider, pickedCollider }, shapes);

                Assert.That(shapes.Count, Is.EqualTo(1));
                Assert.That(shapes[0].Start, Is.EqualTo(new float3(1f, 2f, 3f)));
                Assert.That(setting.Uses("head"), Is.True);
                Assert.That(setting.Uses("skirt"), Is.False);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(named);
                UnityEngine.Object.DestroyImmediate(picked);
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }

        [Test]
        public void ANewSettingStartsAtTheDefaultsWithNoColliders()
        {
            var setting = ScriptableObject.CreateInstance<BoneSpringSetting>();
            try
            {
                Assert.That(setting.ColliderIds, Is.Empty);
                Assert.That(setting.Spec.Stiffness, Is.EqualTo(BoneSpringSpec.DefaultStiffness));
                Assert.DoesNotThrow(setting.Validate);
                Assert.Throws<ArgumentException>(() => setting.SetColliderIds(new[] { "head", "" }));
                Assert.Throws<ArgumentNullException>(() => setting.Spec = null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(setting);
            }
        }
    }
}
