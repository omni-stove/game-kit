using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DetailSweepTests
    {
        private static readonly int[] _afterRefusal = { 0, 4 };
        private static readonly int[] _listAfterRefusal = { 0, 4, 2, 3 };
        private static readonly int[] _fromTheTop = { 7 };
        private static readonly int[] _wrapped = { 4, 0 };
        private static readonly int[] _firstTwo = { 0, 1 };
        private static readonly int[] _nextTwo = { 2, 3 };
        private static readonly int[] _allThree = { 0, 1, 2 };

        [Test]
        public void EachStepVisitsNoMoreThanTheLimitAndCarriesOn()
        {
            var items = new List<int> { 0, 1, 2, 3, 4 };
            var sweep = new DetailSweep();
            var visited = new List<int>();

            Assert.That(sweep.Step(items, 2, Record(visited)), Is.EqualTo(2));
            Assert.That(visited, Is.EqualTo(_firstTwo));
            Assert.That(sweep.Cursor, Is.EqualTo(2));

            visited.Clear();
            Assert.That(sweep.Step(items, 2, Record(visited)), Is.EqualTo(2));
            Assert.That(visited, Is.EqualTo(_nextTwo));

            visited.Clear();
            Assert.That(sweep.Step(items, 2, Record(visited)), Is.EqualTo(2));
            Assert.That(visited, Is.EqualTo(_wrapped), "wraps around to the start");
            Assert.That(sweep.Cursor, Is.EqualTo(1));
        }

        [Test]
        public void ALimitAboveTheCountVisitsEachItemOnce()
        {
            var items = new List<int> { 0, 1, 2 };
            var visited = new List<int>();

            Assert.That(new DetailSweep().Step(items, 10, Record(visited)), Is.EqualTo(3));
            Assert.That(visited, Is.EqualTo(_allThree));
        }

        [Test]
        public void EveryItemIsReachedWithinCountOverLimitSteps()
        {
            var items = new List<int>();
            for (var i = 0; i < 100; i++)
            {
                items.Add(i);
            }

            var sweep = new DetailSweep();
            var visited = new HashSet<int>();
            for (var step = 0; step < 100 / 8; step++)
            {
                Assert.That(sweep.Step(items, 8, item => visited.Add(item) || true), Is.EqualTo(8));
            }

            Assert.That(visited, Has.Count.EqualTo(96));
            sweep.Step(items, 8, item => visited.Add(item) || true);
            Assert.That(visited, Has.Count.EqualTo(100));
        }

        [Test]
        public void ARefusedItemLeavesTheListWithoutUsingTheLimit()
        {
            var items = new List<int> { 0, 1, 2, 3, 4 };
            var visited = new List<int>();

            var count = new DetailSweep().Step(items, 2, item =>
            {
                if (item == 1)
                {
                    return false;
                }

                visited.Add(item);
                return true;
            });

            Assert.That(count, Is.EqualTo(2));
            Assert.That(visited, Is.EqualTo(_afterRefusal), "the last item takes the place of the gone one");
            Assert.That(items, Is.EqualTo(_listAfterRefusal));
        }

        [Test]
        public void AnEmptyOrAllGoneListVisitsNothing()
        {
            var sweep = new DetailSweep();
            var items = new List<int> { 0, 1 };

            Assert.That(sweep.Step(new List<int>(), 4, _ => true), Is.Zero);
            Assert.That(sweep.Step(items, 4, _ => false), Is.Zero);
            Assert.That(items, Is.Empty);
            Assert.That(sweep.Cursor, Is.Zero);
        }

        [Test]
        public void AShrunkListStartsAgainFromTheTop()
        {
            var sweep = new DetailSweep();
            var visited = new List<int>();
            sweep.Step(new List<int> { 0, 1, 2, 3 }, 3, _ => true);

            sweep.Step(new List<int> { 7, 8 }, 1, Record(visited));

            Assert.That(visited, Is.EqualTo(_fromTheTop));
        }

        [Test]
        public void RefusesBadArguments()
        {
            var sweep = new DetailSweep();

            Assert.Throws<ArgumentNullException>(() => sweep.Step<int>(null, 1, _ => true));
            Assert.Throws<ArgumentNullException>(() => sweep.Step(new List<int>(), 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => sweep.Step(new List<int>(), 0, _ => true));
        }

        private static Func<int, bool> Record(List<int> visited)
        {
            return item =>
            {
                visited.Add(item);
                return true;
            };
        }
    }
}
