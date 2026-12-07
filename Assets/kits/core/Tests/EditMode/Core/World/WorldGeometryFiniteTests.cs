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
                Assert.That(PingAim.IsFinite(vector), Is.EqualTo(WorldGeometry.IsFinite(vector)), vector.ToString());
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

        private static IEnumerable<TestCaseData> TypesUsingTheSharedCheck()
        {
            return _typesUsingTheSharedCheck.Select(type => new TestCaseData(type));
        }
    }
}
