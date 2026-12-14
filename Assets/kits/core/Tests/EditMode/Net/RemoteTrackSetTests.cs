using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Net.Tests
{
    public sealed class RemoteTrackSetTests
    {
        private static readonly int[] _threeAndSeven = { 3, 7 };
        private static readonly int[] _onlySeven = { 7 };
        private static readonly int[] _onlyThree = { 3 };
        private static readonly int[] _onlyFive = { 5 };
        private static readonly int[] _twoFiveNine = { 2, 5, 9 };

        [Test]
        public void EachIdInterpolatesBetweenItsOwnRecords()
        {
            var set = Set();
            set.Record(3, 10, 0f);
            set.Record(7, 10, 100f);
            set.RemoveUnseen();
            set.Record(3, 12, 2f);
            set.Record(7, 12, 120f);
            set.RemoveUnseen();

            Assert.That(set.TrySample(3, 11d, out var three), Is.True);
            Assert.That(three, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(set.TrySample(7, 11d, out var seven), Is.True);
            Assert.That(seven, Is.EqualTo(110f).Within(1e-5f));
            Assert.That(set.TrySample(7, 20d, out var late), Is.True);
            Assert.That(late, Is.EqualTo(120f), "past the newest record it holds the newest pose");
            Assert.That(set.TrySample(4, 11d, out _), Is.False);
        }

        [Test]
        public void RecordAndHideSayWhenAnIdIsNew()
        {
            var set = Set();

            Assert.That(set.Record(3, 10, 0f), Is.True);
            Assert.That(set.Hide(7), Is.True);
            set.RemoveUnseen();
            Assert.That(set.Record(3, 11, 1f), Is.False);
            Assert.That(set.Record(7, 11, 1f), Is.False);
            Assert.That(set.Hide(3), Is.False);
            Assert.That(set.Count, Is.EqualTo(2));
            Assert.That(set.Ids, Is.EqualTo(_threeAndSeven));
        }

        [Test]
        public void AnIdNotGivenSinceTheLastRemoveIsRemovedAndReported()
        {
            var set = Set();
            set.Record(3, 10, 0f);
            set.Hide(7);
            set.RemoveUnseen();

            var removed = new List<int>();
            set.Record(7, 11, 1f);
            set.RemoveUnseen(removed);

            Assert.That(removed, Is.EqualTo(_onlyThree));
            Assert.That(set.Ids, Is.EqualTo(_onlySeven));
            Assert.That(set.Contains(3), Is.False);
            Assert.That(set.TrySample(3, 10d, out _), Is.False);

            removed.Clear();
            set.Record(7, 12, 2f);
            set.RemoveUnseen(removed);
            Assert.That(removed, Is.Empty);
        }

        [Test]
        public void AHiddenIdKeepsItsPlaceButHasNothingToSampleUntilItIsRecordedAgain()
        {
            var set = Set();
            set.Record(3, 10, 0f);
            set.Record(3, 11, 1f);
            set.RemoveUnseen();

            set.Hide(3);
            set.RemoveUnseen();

            Assert.That(set.Contains(3), Is.True);
            Assert.That(set.IsHidden(3), Is.True);
            Assert.That(set.TrySample(3, 10.5d, out _), Is.False);

            set.Record(3, 20, 5f);
            set.RemoveUnseen();

            Assert.That(set.IsHidden(3), Is.False);
            Assert.That(set.TrySample(3, 10.5d, out var again), Is.True);
            Assert.That(again, Is.EqualTo(5f), "the records from before hiding are gone, so it does not slide from them");
        }

        [Test]
        public void ARemovedHiddenIdIsNoLongerHiddenWhenItComesBack()
        {
            var set = Set();
            set.Hide(3);
            set.RemoveUnseen();
            set.RemoveUnseen();

            Assert.That(set.IsHidden(3), Is.False);
            Assert.That(set.Record(3, 10, 4f), Is.True);
            Assert.That(set.TrySample(3, 10d, out var pose), Is.True);
            Assert.That(pose, Is.EqualTo(4f));
        }

        [Test]
        public void ForgetDropsTheRecordsOfOneIdButKeepsTheId()
        {
            var set = Set();
            set.Record(3, 10, 0f);
            set.Record(7, 10, 100f);
            set.RemoveUnseen();

            set.Forget(3);
            set.Forget(42);

            Assert.That(set.Contains(3), Is.True);
            Assert.That(set.IsHidden(3), Is.False);
            Assert.That(set.TrySample(3, 10d, out _), Is.False);
            Assert.That(set.TrySample(7, 10d, out var seven), Is.True);
            Assert.That(seven, Is.EqualTo(100f));
            set.Record(3, 11, 9f);
            Assert.That(set.TrySample(3, 10d, out var three), Is.True);
            Assert.That(three, Is.EqualTo(9f));
        }

        [Test]
        public void IdsAreInAscendingOrderWhateverOrderTheyArrive()
        {
            var set = Set();
            set.Record(9, 10, 0f);
            set.Hide(2);
            set.Record(5, 10, 0f);

            Assert.That(set.Ids.ToArray(), Is.EqualTo(_twoFiveNine));

            var removed = new List<int>();
            set.RemoveUnseen();
            set.RemoveUnseen(removed);
            Assert.That(removed, Is.EqualTo(_twoFiveNine));
        }

        [Test]
        public void ClearForgetsEveryIdAndWhatWasSeen()
        {
            var set = Set();
            set.Record(3, 10, 0f);
            set.Hide(7);

            set.Clear();

            Assert.That(set.Count, Is.Zero);
            Assert.That(set.IsHidden(7), Is.False);
            var removed = new List<int>();
            set.Record(5, 20, 1f);
            set.RemoveUnseen(removed);
            Assert.That(removed, Is.Empty);
            Assert.That(set.Ids.ToArray(), Is.EqualTo(_onlyFive));
        }

        [Test]
        public void EveryTrackUsesTheGivenCapacityAndOlderTicksAreDropped()
        {
            var set = Set(2);
            set.Record(3, 1, 1f);
            set.Record(3, 2, 2f);
            set.Record(3, 3, 3f);
            set.Record(3, 2, 9f);

            Assert.That(set.Capacity, Is.EqualTo(2));
            Assert.That(set.TrySample(3, 0d, out var oldest), Is.True);
            Assert.That(oldest, Is.EqualTo(2f), "the record at tick 1 is gone");
            Assert.That(set.TrySample(3, 2.5d, out var between), Is.True);
            Assert.That(between, Is.EqualTo(2.5f).Within(1e-5f), "the late tick 2 did not replace the record");
        }

        [Test]
        public void ASetNeedsABlendAndRoomForTwoRecords()
        {
            Assert.That(Set().Capacity, Is.EqualTo(RemoteTrack<float>.DefaultCapacity));
            Assert.Throws<ArgumentNullException>(() => new RemoteTrackSet<float>(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Set(1));
        }

        private static RemoteTrackSet<float> Set(int capacity = RemoteTrack<float>.DefaultCapacity)
        {
            return new RemoteTrackSet<float>((before, after, t) => before + ((after - before) * t), capacity);
        }
    }
}
