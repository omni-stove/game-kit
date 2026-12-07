using System;
using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MinHeapTests
    {
        private static readonly int[] _ascending50 = { 10, 20, 30, 40, 50 };
        private static readonly int[] _tieOrder = { 8, 3, 7, 9 };
        private static readonly int[] _heapOrder = { 9, 7, 3 };
        private static readonly int[] _zeroToNine = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

        [Test]
        public void PopsTheSmallestKeyFirst()
        {
            var heap = new MinHeap();
            heap.Push(5f, 50);
            heap.Push(1f, 10);
            heap.Push(3f, 30);
            heap.Push(4f, 40);
            heap.Push(2f, 20);

            Assert.That(Drain(heap), Is.EqualTo(_ascending50));
            Assert.That(heap.Count, Is.Zero);
        }

        [Test]
        public void AnEmptyHeapPopsNothing()
        {
            var heap = new MinHeap();

            Assert.That(heap.TryPop(out var key, out var value), Is.False);
            Assert.That(key, Is.Zero);
            Assert.That(value, Is.EqualTo(-1));
        }

        [Test]
        public void TieByValuePopsTheSmallerValueOfEqualKeys()
        {
            var heap = new MinHeap(true);
            heap.Push(1f, 9);
            heap.Push(1f, 3);
            heap.Push(1f, 7);
            heap.Push(0f, 8);

            Assert.That(heap.TieByValue, Is.True);
            Assert.That(Drain(heap), Is.EqualTo(_tieOrder));
        }

        // 値で並べないヒープは、同じキーを入れた順ではなくヒープの並びで返す。経路や流れの向きをこれまでと同じにするため、この並びを保つ。
        [Test]
        public void WithoutTieByValueEqualKeysKeepTheHeapOrder()
        {
            var heap = new MinHeap();
            heap.Push(1f, 9);
            heap.Push(1f, 3);
            heap.Push(1f, 7);

            Assert.That(heap.TieByValue, Is.False);
            Assert.That(Drain(heap), Is.EqualTo(_heapOrder));
        }

        [Test]
        public void ClearEmptiesTheHeap()
        {
            var heap = new MinHeap(false, 4);
            heap.Push(1f, 1);
            heap.Push(2f, 2);

            heap.Clear();

            Assert.That(heap.Count, Is.Zero);
            Assert.That(heap.TryPop(out _, out _), Is.False);
        }

        [Test]
        public void GrowsPastItsCapacity()
        {
            var heap = new MinHeap(false, 1);
            for (var i = 9; i >= 0; i--)
            {
                heap.Push(i, i);
            }

            Assert.That(heap.Count, Is.EqualTo(10));
            Assert.That(Drain(heap), Is.EqualTo(_zeroToNine));
        }

        [Test]
        public void ANegativeCapacityIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MinHeap(false, -1));
        }

        [Test]
        public void TheNavigationAndCrowdAssembliesShareOneHeap()
        {
            Assert.That(typeof(MinHeap).Assembly, Is.SameAs(typeof(WorldGeometry).Assembly));
            Assert.That(typeof(INavigation).Assembly.GetType("GameKit.Navigation.MinHeap"), Is.Null);
            Assert.That(typeof(FlowField).Assembly.GetType("GameKit.Core.CrowdHeap"), Is.Null);
        }

        private static int[] Drain(MinHeap heap)
        {
            var values = new List<int>();
            while (heap.TryPop(out _, out var value))
            {
                values.Add(value);
            }

            return values.ToArray();
        }
    }
}
