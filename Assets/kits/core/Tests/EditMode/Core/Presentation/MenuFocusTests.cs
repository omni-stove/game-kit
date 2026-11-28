using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MenuFocusTests
    {
        [TestCase(0, 1, 6, 1)]
        [TestCase(4, 1, 6, 5)]
        [TestCase(5, 1, 6, 0)]
        [TestCase(0, -1, 6, 5)]
        [TestCase(3, -1, 6, 2)]
        [TestCase(2, 0, 6, 2)]
        [TestCase(1, 7, 6, 2)]
        [TestCase(1, -8, 6, 5)]
        public void MoveWrapsAroundTheEnds(int current, int step, int count, int expected)
        {
            Assert.That(MenuFocus.Move(current, step, count), Is.EqualTo(expected));
        }

        [TestCase(-1, 1, 6, 0)]
        [TestCase(-1, 0, 6, 0)]
        [TestCase(-1, -1, 6, 5)]
        [TestCase(9, 1, 6, 0)]
        [TestCase(0, 1, 0, -1)]
        public void MoveWithoutAFocusStartsAtAnEnd(int current, int step, int count, int expected)
        {
            Assert.That(MenuFocus.Move(current, step, count), Is.EqualTo(expected));
        }

        [Test]
        public void AnEmptyMenuHasNoFocus()
        {
            Assert.That(MenuFocus.Move(0, 1, 0), Is.EqualTo(MenuFocus.None));
            Assert.That(MenuFocus.Move(MenuFocus.None, -1, 0), Is.EqualTo(MenuFocus.None));
        }

        [Test]
        public void MoveRejectsANegativeCount()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MenuFocus.Move(0, 1, -1));
        }
    }
}
