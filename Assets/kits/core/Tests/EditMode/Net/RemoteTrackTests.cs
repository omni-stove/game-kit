using System;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class RemoteTrackTests
    {
        // float は 2^24 より上の奇数も小数部も表せないので、そこを越えた奇数の tick で確かめる。
        private const int _lateTick = (1 << 24) + 1;

        [Test]
        public void ATrackInterpolatesBetweenTicksWithTheGivenFunctionAndHoldsAtItsEnds()
        {
            var track = Track();
            track.Record(10, 0f);
            track.Record(12, 2f);

            Assert.That(track.TrySample(11d, out var middle), Is.True);
            Assert.That(middle, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(track.TrySample(5d, out var early), Is.True);
            Assert.That(early, Is.Zero);
            Assert.That(track.TrySample(20d, out var late), Is.True);
            Assert.That(late, Is.EqualTo(2f));
            Assert.That(track.TrySample(12d, out var newest), Is.True);
            Assert.That(newest, Is.EqualTo(2f));
        }

        [Test]
        public void TheBlendIsTheCallersSoAValueCanBeHeldFromTheEarlierRecord()
        {
            var track = new RemoteTrack<string>((earlier, later, t) => earlier);
            track.Record(10, "standing");
            track.Record(12, "crouching");

            Assert.That(track.TrySample(11.5d, out var between), Is.True);
            Assert.That(between, Is.EqualTo("standing"));
            Assert.That(track.TrySample(12d, out var newest), Is.True);
            Assert.That(newest, Is.EqualTo("crouching"));
        }

        [Test]
        public void AnOlderOrTheSameTickArrivingLateIsDropped()
        {
            var track = Track();
            track.Record(10, 0f);
            track.Record(12, 2f);
            track.Record(11, 9f);
            track.Record(12, 9f);

            Assert.That(track.Count, Is.EqualTo(2));
            Assert.That(track.NewestTick, Is.EqualTo(12));
            Assert.That(track.TrySample(11d, out var middle), Is.True);
            Assert.That(middle, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void AFullTrackForgetsItsOldestRecord()
        {
            var track = Track(2);
            track.Record(1, 1f);
            track.Record(2, 2f);
            track.Record(3, 3f);

            Assert.That(track.Capacity, Is.EqualTo(2));
            Assert.That(track.Count, Is.EqualTo(2));
            Assert.That(track.TrySample(0d, out var oldest), Is.True);
            Assert.That(oldest, Is.EqualTo(2f), "the record at tick 1 is gone");
            Assert.That(track.TrySample(2.5d, out var between), Is.True);
            Assert.That(between, Is.EqualTo(2.5f).Within(1e-5f));
        }

        [Test]
        public void AClearedTrackHasNothingToSampleAndStartsAgainFromAnyTick()
        {
            var track = Track();
            Assert.That(track.TrySample(1d, out _), Is.False);
            Assert.That(track.NewestTick, Is.EqualTo(-1));
            track.Record(10, 1f);

            track.Clear();
            track.Clear();

            Assert.That(track.Count, Is.Zero);
            Assert.That(track.TrySample(11d, out _), Is.False);
            track.Record(5, 4f);
            Assert.That(track.TrySample(5d, out var again), Is.True);
            Assert.That(again, Is.EqualTo(4f));
        }

        [Test]
        public void ATrackInterpolatesBetweenTicksPastTheFloatRange()
        {
            var track = Track();
            track.Record(_lateTick, 0f);
            track.Record(_lateTick + 1, 4f);

            Assert.That(track.TrySample(_lateTick + 0.25d, out var quarter), Is.True);
            Assert.That(quarter, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(track.TrySample(_lateTick + 0.75d, out var later), Is.True);
            Assert.That(later, Is.EqualTo(3f).Within(1e-5f));
        }

        [Test]
        public void ATrackNeedsABlendAndRoomForTwoRecords()
        {
            Assert.That(RemoteTrack<float>.DefaultCapacity, Is.EqualTo(64));
            Assert.That(Track().Capacity, Is.EqualTo(64));
            Assert.Throws<ArgumentNullException>(() => new RemoteTrack<float>(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Track(1));
        }

        private static RemoteTrack<float> Track(int capacity = RemoteTrack<float>.DefaultCapacity)
        {
            return new RemoteTrack<float>((before, after, t) => before + ((after - before) * t), capacity);
        }
    }
}
