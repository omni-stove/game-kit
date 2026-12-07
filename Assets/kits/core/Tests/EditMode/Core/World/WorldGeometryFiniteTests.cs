using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using GameKit.Navigation;
using GameKit.Net;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class WorldGeometryFiniteTests
    {
        private static readonly Type[] _typesUsingTheSharedCheck =
        {
            typeof(HostileSelector),
            typeof(BarkSelector),
            typeof(FanArc),
            typeof(MinimapContact),
            typeof(SharedPingMarkers),
            typeof(SpawnPoint),
            typeof(HitboxHistory),
            typeof(PhotoModeSpec),
            typeof(CameraFeelModel),
            typeof(CameraFollowModel),
            typeof(ChainIk),
            typeof(DamageNumberSettings),
            typeof(FaceViewAngles),
            typeof(FootGroundHit),
            typeof(TwoBoneIk),
            typeof(CapsuleMover),
            typeof(PlatformRide),
            typeof(PlatformRoute),
            typeof(WorldCollider),
            typeof(Aabb2),
            typeof(Aabb3),
            typeof(BodyCapsule),
            typeof(NavMeshFile),
            typeof(MessageReader),
        };

        private static readonly string[] _sharedGuardNames =
        {
            "IsFinite", "Finite", "RequireFinite", "RequirePositive", "RequireNonNegative",
        };

        private static readonly Type[] _typesUsingTheSharedGuard =
        {
            typeof(PlatformMotion),
            typeof(CapsuleMover),
            typeof(WorldCollider),
            typeof(JumpGrace),
            typeof(JumpBuffer),
            typeof(LadderSpec),
            typeof(StaminaSpec),
            typeof(LookAngles),
            typeof(PingBoard),
            typeof(TeamPingRelay),
            typeof(MapRevealSpec),
            typeof(PingAim),
            typeof(TouchArea),
            typeof(CrowdSpec),
            typeof(SquadOrderSpec),
            typeof(ProgressionSpec),
            typeof(PlayerProfile),
        };

        [TestCase(0f)]
        [TestCase(-1.5f)]
        [TestCase(float.MaxValue)]
        [TestCase(float.Epsilon)]
        public void AFiniteNumberIsFinite(float value)
        {
            Assert.That(WorldGeometry.IsFinite(value), Is.True);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void NaNAndInfinityAreNotFinite(float value)
        {
            Assert.That(WorldGeometry.IsFinite(value), Is.False);
        }

        [TestCase(float.NaN, 0f, 0f)]
        [TestCase(0f, float.PositiveInfinity, 0f)]
        [TestCase(0f, 0f, float.NegativeInfinity)]
        public void AVectorWithOneNonFiniteComponentIsNotFinite(float x, float y, float z)
        {
            Assert.That(WorldGeometry.IsFinite(new Vector3(x, y, z)), Is.False);
        }

        [Test]
        public void AVectorOfFiniteComponentsIsFinite()
        {
            Assert.That(WorldGeometry.IsFinite(new Vector3(1f, -2f, float.MaxValue)), Is.True);
        }

        [Test]
        public void ThePublicFiniteChecksAgreeWithWorldGeometry()
        {
            var vectors = new[]
            {
                new Vector3(1f, 2f, 3f),
                new Vector3(float.NaN, 0f, 0f),
                new Vector3(0f, float.PositiveInfinity, 0f),
                new Vector3(0f, 0f, float.NegativeInfinity),
            };

            foreach (var vector in vectors)
            {
                Assert.That(SpecGuard.IsFinite(vector), Is.EqualTo(WorldGeometry.IsFinite(vector)), vector.ToString());
            }
        }

        // 型ごとに有限の確かめ方を写すと、NaN と無限大の扱いが型ごとにずれていくので、WorldGeometry の 1 つにそろえる。
        [TestCaseSource(nameof(TypesUsingTheSharedCheck))]
        public void TheTypeKeepsNoFiniteCheckOfItsOwn(Type type)
        {
            var own = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => method.Name == "IsFinite")
                .ToArray();

            Assert.That(own, Is.Empty, type.Name);
        }

        [Test]
        public void RequireFiniteReturnsAFiniteValue()
        {
            var vector = new Vector3(1f, -2f, 3f);

            Assert.That(WorldGeometry.RequireFinite(vector, "v"), Is.EqualTo(vector));
            Assert.That(WorldGeometry.RequireFinite(-1.5f, "f"), Is.EqualTo(-1.5f));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void RequireFiniteRejectsNaNAndInfinityWithTheParamName(float value)
        {
            var single = Assert.Throws<ArgumentOutOfRangeException>(() => WorldGeometry.RequireFinite(value, "f"));
            var vector = Assert.Throws<ArgumentOutOfRangeException>(() => WorldGeometry.RequireFinite(new Vector3(0f, value, 0f), "v"));

            Assert.That(single.ParamName, Is.EqualTo("f"));
            Assert.That(vector.ParamName, Is.EqualTo("v"));
        }

        [TestCase(float.Epsilon)]
        [TestCase(1f)]
        [TestCase(float.MaxValue)]
        public void RequirePositiveReturnsAPositiveFiniteValue(float value)
        {
            Assert.That(WorldGeometry.RequirePositive(value, "p"), Is.EqualTo(value));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RequirePositiveRejectsZeroNegativeAndNonFinite(float value)
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => WorldGeometry.RequirePositive(value, "p"));

            Assert.That(e.ParamName, Is.EqualTo("p"));
        }

        [TestCase(0f)]
        [TestCase(2.5f)]
        public void RequireNonNegativeReturnsAZeroOrPositiveFiniteValue(float value)
        {
            Assert.That(WorldGeometry.RequireNonNegative(value, "n"), Is.EqualTo(value));
        }

        [TestCase(-float.Epsilon)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RequireNonNegativeRejectsNegativeAndNonFinite(float value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldGeometry.RequireNonNegative(value, "n"));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(-1f)]
        [TestCase(0f)]
        [TestCase(3f)]
        public void SpecGuardAgreesWithWorldGeometry(float value)
        {
            Assert.That(Throws(() => SpecGuard.Finite(value, "x")), Is.EqualTo(Throws(() => WorldGeometry.RequireFinite(value, "x"))));
            Assert.That(Throws(() => SpecGuard.PositiveFinite(value, "x")), Is.EqualTo(Throws(() => WorldGeometry.RequirePositive(value, "x"))));
            Assert.That(
                Throws(() => SpecGuard.NonNegativeFinite(value, "x")), Is.EqualTo(Throws(() => WorldGeometry.RequireNonNegative(value, "x"))));
            Assert.That(SpecGuard.IsNonNegativeFinite(value), Is.EqualTo(!Throws(() => WorldGeometry.RequireNonNegative(value, "x"))));
            Assert.That(SpecGuard.IsFinite(value), Is.EqualTo(WorldGeometry.IsFinite(value)));
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(0f, float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity, 1f)]
        public void SpecGuardRejectsAVector2WithANonFiniteComponent(float x, float y)
        {
            var value = new Vector2(x, y);

            Assert.That(SpecGuard.IsFinite(value), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "v"));
        }

        [Test]
        public void SpecGuardReturnsAFiniteVector2()
        {
            var value = new Vector2(-1f, 2f);

            Assert.That(SpecGuard.IsFinite(value), Is.True);
            Assert.That(SpecGuard.Finite(value, "v"), Is.EqualTo(value));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void SpecGuardRejectsANonFiniteDouble(double value)
        {
            Assert.That(SpecGuard.IsFinite(value), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => SpecGuard.Finite(value, "now"));
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(float.NegativeInfinity, 0f)]
        [TestCase(-12.5f, -12.5f)]
        public void FiniteOrZeroDropsOnlyANonFiniteValue(float value, float expected)
        {
            Assert.That(SpecGuard.FiniteOrZero(value), Is.EqualTo(expected));
        }

        // 型ごとに範囲の確かめ方を写すと、NaN と無限大を通すかが型ごとにずれていくので、SpecGuard と WorldGeometry にそろえる。
        [TestCaseSource(nameof(TypesUsingTheSharedGuard))]
        public void TheTypeKeepsNoRangeCheckOfItsOwn(Type type)
        {
            var own = type.GetMethods(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method => _sharedGuardNames.Contains(method.Name))
                .Select(method => method.Name)
                .ToArray();

            Assert.That(own, Is.Empty, type.Name);
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentOutOfRangeException)
            {
                return true;
            }
        }

        private static IEnumerable<TestCaseData> TypesUsingTheSharedCheck()
        {
            return _typesUsingTheSharedCheck.Select(type => new TestCaseData(type));
        }

        private static IEnumerable<TestCaseData> TypesUsingTheSharedGuard()
        {
            return _typesUsingTheSharedGuard.Select(type => new TestCaseData(type));
        }
    }
}
