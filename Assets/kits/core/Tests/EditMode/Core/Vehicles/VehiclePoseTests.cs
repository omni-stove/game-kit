using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VehiclePoseTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        private static readonly Quaternion _quarter = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f);

        [Test]
        public void ATickBetweenTwoRecordsIsInterpolatedWithSlerp()
        {
            var history = VehiclePose.History();
            history.Record(10, new VehiclePose(Vector3.Zero, Quaternion.Identity));
            history.Record(12, new VehiclePose(new Vector3(4f, 0f, 0f), _quarter));

            Assert.That(history.TrySample(11.5d, out var pose), Is.True);
            Assert.That(pose.Position.X, Is.EqualTo(3f).Within(1e-5f));
            var expected = Quaternion.Slerp(Quaternion.Identity, _quarter, 0.75f);
            Assert.That(Quaternion.Dot(pose.Rotation, expected), Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void ClampedSamplesOutsideTheRecordsUseTheNearestEnd()
        {
            var history = VehiclePose.History();
            history.Record(10, new VehiclePose(Vector3.Zero, Quaternion.Identity));
            history.Record(11, new VehiclePose(Vector3.UnitX, Quaternion.Identity));

            Assert.That(history.TrySampleClamped(3d, out var older), Is.True);
            Assert.That(history.TrySampleClamped(30d, out var newer), Is.True);

            Assert.That(older.Position, Is.EqualTo(Vector3.Zero));
            Assert.That(newer.Position, Is.EqualTo(Vector3.UnitX));
        }

        [Test]
        public void TheOldestRecordIsDroppedWhenFull()
        {
            var history = VehiclePose.History(2);
            history.Record(1, new VehiclePose(Vector3.Zero, Quaternion.Identity));
            history.Record(2, new VehiclePose(Vector3.UnitX, Quaternion.Identity));
            history.Record(3, new VehiclePose(Vector3.UnitY, Quaternion.Identity));

            history.TrySampleClamped(0d, out var oldest);

            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(oldest.Position, Is.EqualTo(Vector3.UnitX));
            Assert.That(history.TryGetRange(out _, out var newest), Is.True);
            Assert.That(newest, Is.EqualTo(3));
        }

        [Test]
        public void TheSameTickOverwritesAndAnOlderTickIsRefused()
        {
            var history = VehiclePose.History();
            history.Record(5, new VehiclePose(Vector3.Zero, Quaternion.Identity));
            history.Record(5, new VehiclePose(Vector3.UnitZ, Quaternion.Identity));

            history.TrySampleClamped(5d, out var pose);

            Assert.That(pose.Position, Is.EqualTo(Vector3.UnitZ));
            Assert.That(history.Count, Is.EqualTo(1));
            Assert.That(
                () => history.Record(4, new VehiclePose(Vector3.Zero, Quaternion.Identity)), Throws.InstanceOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void AClearedHistoryHasNoPose()
        {
            var history = VehiclePose.History();

            Assert.That(history.TrySampleClamped(1d, out _), Is.False);
            history.Record(1, new VehiclePose(Vector3.One, Quaternion.Identity));
            history.Clear();
            Assert.That(history.TrySampleClamped(1d, out _), Is.False);
        }

        [Test]
        public void ATickBetweenTwoRecordsIsInterpolatedPastTheFloatRange()
        {
            var history = VehiclePose.History();
            history.Record(_lateTick, new VehiclePose(Vector3.Zero, Quaternion.Identity));
            history.Record(_lateTick + 1, new VehiclePose(new Vector3(4f, 0f, 0f), _quarter));

            Assert.That(history.TrySampleClamped(_lateTick + 0.25d, out var pose), Is.True);
            Assert.That(pose.Position.X, Is.EqualTo(1f).Within(1e-5f));
            var expected = Quaternion.Slerp(Quaternion.Identity, _quarter, 0.25f);
            Assert.That(Quaternion.Dot(pose.Rotation, expected), Is.EqualTo(1f).Within(1e-5f));
        }
    }
}
