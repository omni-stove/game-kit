using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpawnScheduleTests
    {
        private static readonly string[] _keyOrderNames = { "first", "tieA", "tieB", "late" };
        private static readonly string[] _bcNames = { "b", "c" };
        private static readonly string[] _abNames = { "a", "b" };
        private static readonly int[] _unorderedValues = { 3, 1, 2, 1, 3 };
        private static readonly int[] _orderedValues = { 1, 1, 2, 3, 3 };
        private static readonly string[] _yxzNames = { "y", "x", "z" };

        [Test]
        public void EntriesComeOutInKeyOrderWithTiesInWrittenOrder()
        {
            var schedule = new SpawnSchedule<Entry>(
                new[] { new Entry("late", 5.0), new Entry("first", 1.0), new Entry("tieA", 3.0), new Entry("tieB", 3.0) },
                entry => entry.At);

            Assert.That(Names(schedule.Entries), Is.EqualTo(_keyOrderNames));
            Assert.That(schedule.KeyAt(3), Is.EqualTo(5.0));
        }

        [Test]
        public void OnlyTheEntriesWhoseKeyHasBeenReachedComeOut()
        {
            var schedule = new SpawnSchedule<Entry>(new[] { new Entry("a", 1.0), new Entry("b", 2.0), new Entry("c", 2.0) }, entry => entry.At);

            Assert.That(schedule.TryNext(0.5, out _), Is.False);
            Assert.That(schedule.TryNext(1.0, out var a), Is.True, "an entry comes out on its own key");
            Assert.That(a.Name, Is.EqualTo("a"));
            Assert.That(schedule.TryNext(1.9, out _), Is.False);

            var due = new List<Entry>();
            Assert.That(schedule.TakeDue(2.0, due), Is.EqualTo(2));
            Assert.That(Names(due), Is.EqualTo(_bcNames));
            Assert.That(schedule.Finished, Is.True);
            Assert.That(schedule.TryNext(100.0, out _), Is.False);
        }

        [Test]
        public void ALongJumpLetsEveryPassedEntryOutAtOnce()
        {
            var schedule = new SpawnSchedule<Entry>(new[] { new Entry("a", 10.0), new Entry("b", 20.0), new Entry("c", 30.0) }, entry => entry.At);
            var due = new List<Entry>();

            schedule.TakeDue(25.0, due);

            Assert.That(Names(due), Is.EqualTo(_abNames));
            Assert.That(schedule.NextIndex, Is.EqualTo(2));
        }

        [Test]
        public void RestartingPlaysTheTableAgain()
        {
            var schedule = new SpawnSchedule<Entry>(new[] { new Entry("a", 0.0) }, entry => entry.At);
            schedule.TryNext(0.0, out _);

            schedule.Restart();

            Assert.That(schedule.Finished, Is.False);
            Assert.That(schedule.TryNext(0.0, out var again), Is.True);
            Assert.That(again.Name, Is.EqualTo("a"));
        }

        [Test]
        public void AnEmptyTableIsFinishedFromTheStart()
        {
            var schedule = new SpawnSchedule<Entry>(Array.Empty<Entry>(), entry => entry.At);

            Assert.That(schedule.Finished, Is.True);
            Assert.That(schedule.TryNext(0.0, out _), Is.False);
        }

        [Test]
        public void BadTablesAndValuesAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new SpawnSchedule<Entry>(null, entry => entry.At));
            Assert.Throws<ArgumentNullException>(() => new SpawnSchedule<Entry>(Array.Empty<Entry>(), null));
            Assert.Throws<ArgumentException>(() => new SpawnSchedule<Entry>(new Entry[] { null }, entry => entry.At));
            Assert.That(
                Assert.Throws<ArgumentException>(() => new SpawnSchedule<Entry>(new[] { new Entry("a", 1.0), new Entry("b", double.NaN) }, entry => entry.At)).Message,
                Does.StartWith("entry 1 has a key that is not finite"));

            var schedule = new SpawnSchedule<Entry>(new[] { new Entry("a", 1.0) }, entry => entry.At);
            Assert.Throws<ArgumentOutOfRangeException>(() => schedule.TryNext(double.NaN, out _));
            Assert.Throws<ArgumentNullException>(() => schedule.TakeDue(1.0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => schedule.KeyAt(1));
        }

        [Test]
        public void StableOrderKeepsTheWrittenOrderOfEqualKeys()
        {
            var ordered = StableOrder.By(_unorderedValues, value => value);
            Assert.That(ordered, Is.EqualTo(_orderedValues));

            var named = StableOrder.By(new[] { new Entry("x", 2.0), new Entry("y", 1.0), new Entry("z", 2.0) }, entry => entry.At);
            Assert.That(Names(named), Is.EqualTo(_yxzNames));
        }

        private static List<string> Names(IEnumerable<Entry> entries)
        {
            var names = new List<string>();
            foreach (var entry in entries)
            {
                names.Add(entry.Name);
            }

            return names;
        }

        private sealed class Entry
        {
            public Entry(string name, double at)
            {
                Name = name;
                At = at;
            }

            public string Name { get; }

            public double At { get; }
        }
    }
}
