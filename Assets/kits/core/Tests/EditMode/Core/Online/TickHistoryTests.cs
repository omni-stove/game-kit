using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class TickHistoryTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsANonPositiveCapacity(int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TickHistory<float>(capacity));
        }

        [Test]
        public void RejectsAnUnknownSameTickRule()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TickHistory<float>(4, (SameTickRule)99));
        }

        [Test]
        public void OverwriteIsTheDefaultRule()
        {
            var history = new TickHistory<float>(4);

            Assert.That(history.SameTick, Is.EqualTo(SameTickRule.Overwrite));
            Assert.That(history.Capacity, Is.EqualTo(4));
            Assert.That(history.Count, Is.Zero);
        }

        [Test]
        public void OverwriteReplacesTheSameTickAndRejectsAnOlderOne()
        {
            var history = Linear(4, SameTickRule.Overwrite);
            Assert.That(history.Record(1, 1f), Is.True);
            Assert.That(history.Record(2, 2f), Is.True);
            Assert.That(history.Record(2, 5f), Is.True);

            Assert.Throws<ArgumentOutOfRangeException>(() => history.Record(1, 9f));
            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(history.ValueAt(1), Is.EqualTo(5f));
        }

        [Test]
        public void DropKeepsTheFirstOfTheSameTickAndIgnoresAnOlderOne()
        {
            var history = Linear(4, SameTickRule.Drop);
            Assert.That(history.Record(1, 1f), Is.True);
            Assert.That(history.Record(2, 2f), Is.True);

            Assert.That(history.Record(2, 5f), Is.False);
            Assert.That(history.Record(1, 9f), Is.False);
            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(history.ValueAt(0), Is.EqualTo(1f));
            Assert.That(history.ValueAt(1), Is.EqualTo(2f));
        }

        [Test]
        public void AFullHistoryForgetsItsOldestRecord()
        {
            var history = Linear(3);
            for (var tick = 0; tick < 5; tick++)
            {
                history.Record(tick, tick * 10f);
            }

            Assert.That(history.Count, Is.EqualTo(3));
            Assert.That(history.TryGetRange(out var oldest, out var newest), Is.True);
            Assert.That(oldest, Is.EqualTo(2));
            Assert.That(newest, Is.EqualTo(4));
            Assert.That(history.TickAt(0), Is.EqualTo(2));
            Assert.That(history.TickAt(2), Is.EqualTo(4));
            Assert.That(history.ValueAt(0), Is.EqualTo(20f));
        }

        [Test]
        public void SamplingBlendsBetweenRecordsWithTheGivenFunction()
        {
            var history = Linear(8);
            history.Record(10, 0f);
            history.Record(14, 8f);

            Assert.That(history.TrySample(11d, out var quarter), Is.True);
            Assert.That(quarter, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(history.TrySample(10d, out var first), Is.True);
            Assert.That(first, Is.Zero);
            Assert.That(history.TrySample(14d, out var last), Is.True);
            Assert.That(last, Is.EqualTo(8f));
        }

        [Test]
        public void WithoutABlendTheEarlierRecordIsHeld()
        {
            var history = new TickHistory<string>(4);
            history.Record(10, "standing");
            history.Record(12, "crouching");

            Assert.That(history.TrySample(11.9d, out var between), Is.True);
            Assert.That(between, Is.EqualTo("standing"));
            Assert.That(history.TrySample(12d, out var newest), Is.True);
            Assert.That(newest, Is.EqualTo("crouching"));
        }

        [Test]
        public void TheBlendCanTurnARotationAlongTheShortestArc()
        {
            var history = new TickHistory<Quaternion>(4, SameTickRule.Overwrite, Quaternion.Slerp);
            history.Record(0, Quaternion.Identity);
            history.Record(2, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f));

            Assert.That(history.TrySample(1d, out var half), Is.True);
            var expected = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4f);
            Assert.That(Math.Abs(Quaternion.Dot(half, expected)), Is.EqualTo(1f).Within(1e-5f));
        }

        [TestCase(9.5d)]
        [TestCase(12.5d)]
        [TestCase(double.NaN)]
        public void SamplingOutsideTheRangeFails(double tick)
        {
            var history = Linear(4);
            history.Record(10, 1f);
            history.Record(12, 3f);

            Assert.That(history.TrySample(tick, out var value), Is.False);
            Assert.That(value, Is.Zero);
        }

        [Test]
        public void ClampedSamplingHoldsTheEnds()
        {
            var history = Linear(4);
            history.Record(10, 1f);
            history.Record(12, 3f);

            Assert.That(history.TrySampleClamped(5d, out var early), Is.True);
            Assert.That(early, Is.EqualTo(1f));
            Assert.That(history.TrySampleClamped(double.PositiveInfinity, out var late), Is.True);
            Assert.That(late, Is.EqualTo(3f));
            Assert.That(history.TrySampleClamped(11d, out var middle), Is.True);
            Assert.That(middle, Is.EqualTo(2f).Within(1e-5f));
            Assert.That(history.TrySampleClamped(double.NaN, out _), Is.False);
        }

        [Test]
        public void AnEmptyHistoryHasNothingToSample()
        {
            var history = Linear(4);

            Assert.That(history.TrySample(0d, out _), Is.False);
            Assert.That(history.TrySampleClamped(0d, out _), Is.False);
            Assert.That(history.TryGetRange(out _, out _), Is.False);
            Assert.That(history.TryFind(0, out var index), Is.False);
            Assert.That(index, Is.EqualTo(-1));
        }

        [Test]
        public void SamplingFollowsTheRecordsAcrossTheRingWrap()
        {
            var history = Linear(4);
            for (var tick = 0; tick < 10; tick++)
            {
                history.Record(tick * 2, tick * 2f);
            }

            for (var tick = 12d; tick <= 18d; tick += 0.5d)
            {
                Assert.That(history.TrySample(tick, out var value), Is.True);
                Assert.That(value, Is.EqualTo((float)tick).Within(1e-5f));
            }

            Assert.That(history.TrySample(11.5d, out _), Is.False);
        }

        [Test]
        public void SamplingBlendsPastTheFloatRange()
        {
            var history = Linear(4);
            history.Record(_lateTick, 0f);
            history.Record(_lateTick + 1, 4f);

            Assert.That(history.TrySample(_lateTick + 0.25d, out var quarter), Is.True);
            Assert.That(quarter, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(history.TrySample(_lateTick + 0.75d, out var later), Is.True);
            Assert.That(later, Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void FindingLooksForTheExactTick()
        {
            var history = Linear(3);
            for (var tick = 0; tick < 5; tick++)
            {
                history.Record(tick * 2, tick);
            }

            Assert.That(history.TryFind(6, out var index), Is.True);
            Assert.That(index, Is.EqualTo(1));
            Assert.That(history.TryFind(5, out _), Is.False);
            Assert.That(history.TryFind(2, out _), Is.False, "the record at tick 2 is gone");
            Assert.That(history.TryFind(9, out _), Is.False);
        }

        [Test]
        public void DroppingTheOldestKeepsTheRest()
        {
            var history = Linear(4);
            for (var tick = 1; tick <= 4; tick++)
            {
                history.Record(tick, tick);
            }

            history.DropOldest(2);

            Assert.That(history.Count, Is.EqualTo(2));
            Assert.That(history.TickAt(0), Is.EqualTo(3));
            Assert.That(history.ValueAt(1), Is.EqualTo(4f));
            history.Record(5, 5f);
            history.Record(6, 6f);
            history.Record(7, 7f);
            Assert.That(history.Count, Is.EqualTo(4));
            Assert.That(history.TickAt(0), Is.EqualTo(4));
            Assert.That(history.TickAt(3), Is.EqualTo(7));
        }

        [TestCase(-1)]
        [TestCase(3)]
        public void DroppingMoreThanItHasOrBelowZeroIsRejected(int count)
        {
            var history = Linear(4);
            history.Record(1, 1f);
            history.Record(2, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => history.DropOldest(count));
            Assert.That(history.Count, Is.EqualTo(2));
        }

        [Test]
        public void ReplacingAValueKeepsItsTick()
        {
            var history = Linear(4);
            history.Record(1, 1f);
            history.Record(2, 2f);

            history.ReplaceAt(0, 7f);

            Assert.That(history.TickAt(0), Is.EqualTo(1));
            Assert.That(history.ValueAt(0), Is.EqualTo(7f));
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void AnIndexOutsideTheRecordsIsRejected(int index)
        {
            var history = Linear(4);
            history.Record(1, 1f);
            history.Record(2, 2f);

            Assert.Throws<ArgumentOutOfRangeException>(() => history.TickAt(index));
            Assert.Throws<ArgumentOutOfRangeException>(() => history.ValueAt(index));
            Assert.Throws<ArgumentOutOfRangeException>(() => history.ReplaceAt(index, 0f));
        }

        [Test]
        public void ClearingLetsAnyTickStartAgainAndReleasesTheValues()
        {
            var history = new TickHistory<object>(4);
            history.Record(10, new object());
            history.Record(11, new object());

            history.Clear();
            history.Clear();

            Assert.That(history.Count, Is.Zero);
            Assert.That(history.TrySample(10d, out _), Is.False);
            history.Record(3, "again");
            Assert.That(history.TrySample(3d, out var value), Is.True);
            Assert.That(value, Is.EqualTo("again"));
        }

        private static TickHistory<float> Linear(int capacity, SameTickRule sameTick = SameTickRule.Overwrite)
        {
            return new TickHistory<float>(capacity, sameTick, (before, after, t) => before + ((after - before) * t));
        }
    }
}
