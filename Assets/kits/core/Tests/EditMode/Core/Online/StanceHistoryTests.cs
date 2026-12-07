using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class StanceHistoryTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        [Test]
        public void RejectsNonPositiveCapacity()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new StanceHistory<bool>(0));
            Assert.That(new StanceHistory<bool>().Capacity, Is.EqualTo(HitboxHistory.DefaultCapacity));
        }

        [Test]
        public void SamplesTheNewestRecordAtOrBeforeTheTick()
        {
            var history = new StanceHistory<bool>();
            history.Record(10, false);
            history.Record(12, true);
            history.Record(15, false);

            Assert.That(history.TrySample(10f, out var at10), Is.True);
            Assert.That(at10, Is.False);
            Assert.That(history.TrySample(11.9f, out var at11), Is.True);
            Assert.That(at11, Is.False);
            Assert.That(history.TrySample(12f, out var at12), Is.True);
            Assert.That(at12, Is.True);
            Assert.That(history.TrySample(14.5f, out var at14), Is.True);
            Assert.That(at14, Is.True);
            Assert.That(history.TrySample(15f, out var at15), Is.True);
            Assert.That(at15, Is.False);
        }

        [Test]
        public void KeepsAnyStanceTypeAsItWasRecorded()
        {
            var history = new StanceHistory<string>();
            history.Record(1, "stand");
            history.Record(3, "prone");

            Assert.That(history.TrySample(2d, out var at2), Is.True);
            Assert.That(at2, Is.EqualTo("stand"));
            Assert.That(history.TrySample(3d, out var at3), Is.True);
            Assert.That(at3, Is.EqualTo("prone"));
            Assert.That(history.TrySample(0d, out var before), Is.False);
            Assert.That(before, Is.Null);
        }

        [Test]
        public void OutOfRangeOrNaNIsNotSampled()
        {
            var history = new StanceHistory<bool>();
            Assert.That(history.TrySample(0f, out _), Is.False);

            history.Record(10, true);
            history.Record(11, true);

            Assert.That(history.TrySample(9.9f, out _), Is.False);
            Assert.That(history.TrySample(11.1f, out _), Is.False);
            Assert.That(history.TrySample(float.NaN, out _), Is.False);
        }

        [Test]
        public void SameTickOverwritesAndOlderTickThrows()
        {
            var history = new StanceHistory<bool>();
            history.Record(10, false);
            history.Record(10, true);

            Assert.That(history.Count, Is.EqualTo(1));
            Assert.That(history.TrySample(10f, out var crouched), Is.True);
            Assert.That(crouched, Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(() => history.Record(9, false));
        }

        [Test]
        public void OverwritesTheOldestWhenFull()
        {
            var history = new StanceHistory<bool>(3);
            for (var tick = 1; tick <= 5; tick++)
            {
                history.Record(tick, tick % 2 == 0);
            }

            Assert.That(history.Count, Is.EqualTo(3));
            Assert.That(history.TrySample(2f, out _), Is.False);
            Assert.That(history.TrySample(3f, out var at3), Is.True);
            Assert.That(at3, Is.False);
            Assert.That(history.TrySample(4.5f, out var at4), Is.True);
            Assert.That(at4, Is.True);
        }

        [Test]
        public void HoldsTheStanceOfTheTickBeforePastTheFloatRange()
        {
            var history = new StanceHistory<bool>();
            history.Record(_lateTick, false);
            history.Record(_lateTick + 1, true);

            Assert.That(history.TrySample(_lateTick + 0.5d, out var between), Is.True);
            Assert.That(between, Is.False);
            Assert.That(history.TrySample(_lateTick + 1d, out var at), Is.True);
            Assert.That(at, Is.True);
            Assert.That(history.TrySample(_lateTick - 0.5d, out _), Is.False);
        }

        [Test]
        public void TheCompensatorKeepsTheDefaultsOfTheCore()
        {
            var compensator = StanceHistory.NewCompensator<bool>();

            Assert.That(compensator.HistoryCapacity, Is.EqualTo(64));
            Assert.That(compensator.MaxRewindTicks, Is.EqualTo(12));
            Assert.That(StanceHistory.NewCompensator<bool>(8, 3).HistoryCapacity, Is.EqualTo(8));
            Assert.That(StanceHistory.NewCompensator<bool>(8, 3).MaxRewindTicks, Is.EqualTo(3));
        }

        [Test]
        public void TheCompensatorRewindsTheStanceWithoutInterpolating()
        {
            var compensator = StanceHistory.NewCompensator<bool>();
            compensator.Record(10, 1, Vector3.Zero, false);
            compensator.Record(11, 1, Vector3.UnitX, true);

            Assert.That(compensator.Rewind(10.5d)[1], Is.EqualTo(new Vector3(0.5f, 0f, 0f)));
            Assert.That(compensator.RewindStance(10.5d)[1], Is.False);
            Assert.That(compensator.RewindStance(11d)[1], Is.True);
        }

        [Test]
        public void TheCompensatorGivesEachEntityItsOwnStanceHistory()
        {
            var compensator = StanceHistory.NewCompensator<bool>(historyCapacity: 2);
            compensator.Record(1, 1, Vector3.Zero, true);
            compensator.Record(2, 2, Vector3.Zero, false);
            compensator.Record(3, 2, Vector3.Zero, true);

            Assert.That(compensator.RewindStance(1d)[1], Is.True);
            Assert.That(compensator.RewindStance(2d)[2], Is.False);
        }
    }
}
