using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class DuelLayoutTests
    {
        [Test]
        public void TheDefaultPutsAlphaFirstAndBravoSecond()
        {
            var layout = DuelLayout.Default;

            Assert.That(layout.First, Is.EqualTo(Side.Alpha));
            Assert.That(layout.Second, Is.EqualTo(Side.Bravo));
            Assert.That(layout.FixedSides, Is.EqualTo(new[] { Side.Alpha, Side.Bravo }));
            Assert.That(layout.Capacity, Is.EqualTo(1));
            Assert.That(layout.Contains(Side.Alpha), Is.True);
            Assert.That(layout.Contains(Side.Bravo), Is.True);
            Assert.That(layout.Contains(new Side(2)), Is.False);
        }

        [Test]
        public void OnePlayerGoesToEachSideInJoinOrder()
        {
            var layout = DuelLayout.Default;
            var counts = new Dictionary<Side, int> { { Side.Alpha, 0 }, { Side.Bravo, 0 } };

            Assert.That(layout.Assign(0, s => counts[s]), Is.EqualTo(Side.Alpha));
            counts[Side.Alpha] = 1;
            Assert.That(layout.Assign(1, s => counts[s]), Is.EqualTo(Side.Bravo));
            counts[Side.Bravo] = 1;
            Assert.That(layout.Assign(2, s => counts[s]), Is.Null);
        }

        [Test]
        public void ALaterJoinerTakesTheSideThatWasLeft()
        {
            var layout = DuelLayout.Default;
            var counts = new Dictionary<Side, int> { { Side.Alpha, 0 }, { Side.Bravo, 1 } };

            Assert.That(layout.Assign(5, s => counts[s]), Is.EqualTo(Side.Alpha));
        }

        [Test]
        public void SidesThatAreNotTeamsWorkToo()
        {
            var layout = new DuelLayout(new Side(4), new Side(2));

            Assert.That(layout.FixedSides, Is.EqualTo(new[] { new Side(4), new Side(2) }));
            Assert.That(layout.Contains(new Side(4)), Is.True);
            Assert.That(layout.Contains(Side.Alpha), Is.False);
            Assert.That(layout.Assign(0, _ => 0), Is.EqualTo(new Side(4)));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => DuelLayout.Default.Assign(0, null));
            Assert.Throws<ArgumentException>(() => new DuelLayout(Side.Alpha, Side.Alpha));
        }

        [Test]
        public void ASessionTakesTwoPlayersAndTurnsAwayAThird()
        {
            var session = new ModeSession(
                DuelLayout.Default,
                float.PositiveInfinity,
                Array.Empty<IScoreRule>(),
                null,
                Array.Empty<IWinCondition>());

            Assert.That(session.Join(10), Is.EqualTo(Side.Alpha));
            Assert.That(session.Join(20), Is.EqualTo(Side.Bravo));
            Assert.That(session.NextSide, Is.Null);
            Assert.Throws<InvalidOperationException>(() => session.Join(30));
        }
    }
}
