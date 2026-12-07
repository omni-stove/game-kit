using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoloLayoutTests
    {
        [Test]
        public void ItHoldsOneSideWithRoomForOne()
        {
            var layout = new SoloLayout(Side.Bravo);

            Assert.That(layout.Side, Is.EqualTo(Side.Bravo));
            Assert.That(layout.FixedSides, Is.EqualTo(new[] { Side.Bravo }));
            Assert.That(layout.Capacity, Is.EqualTo(1));
            Assert.That(SoloLayout.DefaultCapacity, Is.EqualTo(1));
            Assert.That(layout.Contains(Side.Bravo), Is.True);
            Assert.That(layout.Contains(Side.Alpha), Is.False);
            Assert.That(layout.Contains(new Side(7)), Is.False);
        }

        [Test]
        public void ASideThatIsNotATeamWorksToo()
        {
            var layout = new SoloLayout(new Side(7));

            Assert.That(layout.Contains(new Side(7)), Is.True);
            Assert.That(layout.Assign(0, side => 0), Is.EqualTo(new Side(7)));
        }

        [Test]
        public void TheFirstJoinerGetsTheSideAndNoOneAfter()
        {
            var layout = new SoloLayout(Side.Alpha);
            var asked = new List<Side>();

            Assert.That(layout.Assign(0, side =>
            {
                asked.Add(side);
                return 0;
            }), Is.EqualTo(Side.Alpha));
            Assert.That(asked, Is.EqualTo(new[] { Side.Alpha }), "it counts the members of its own side");

            Assert.That(layout.Assign(1, side => 1), Is.Null);
            Assert.That(layout.Assign(1, side => 5), Is.Null);
            Assert.That(layout.Assign(9, side => 0), Is.EqualTo(Side.Alpha), "only the count of members decides, not the join order");
        }

        [Test]
        public void ALargerCapacityTakesThatManyJoiners()
        {
            var layout = new SoloLayout(Side.Alpha, 3);

            Assert.That(layout.Capacity, Is.EqualTo(3));
            Assert.That(layout.Assign(2, side => 2), Is.EqualTo(Side.Alpha));
            Assert.That(layout.Assign(3, side => 3), Is.Null);
        }

        [Test]
        public void NoCapacityPutsEveryoneOnTheSide()
        {
            var layout = new SoloLayout(new Side(3), null);

            Assert.That(layout.Capacity, Is.Null);
            Assert.That(layout.FixedSides, Is.EqualTo(new[] { new Side(3) }));
            Assert.That(layout.Assign(0, _ => 0), Is.EqualTo((Side?)new Side(3)));
            Assert.That(layout.Assign(7, _ => 7), Is.EqualTo((Side?)new Side(3)));
            Assert.That(layout.Assign(100, _ => 100), Is.EqualTo((Side?)new Side(3)));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new SoloLayout(Side.Alpha).Assign(0, null));
            Assert.Throws<ArgumentNullException>(() => new SoloLayout(Side.Alpha, null).Assign(0, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoloLayout(Side.Alpha).Assign(-1, _ => 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoloLayout(Side.Alpha, null).Assign(-1, _ => 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoloLayout(Side.Alpha, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoloLayout(Side.Alpha, -1));
        }

        [Test]
        public void ASessionTurnsAwayASecondPlayer()
        {
            var session = new ModeSession(
                new SoloLayout(Side.Alpha),
                float.PositiveInfinity,
                Array.Empty<IScoreRule>(),
                null,
                Array.Empty<IWinCondition>());

            Assert.That(session.Join(0), Is.EqualTo(Side.Alpha));

            Assert.That(session.NextSide, Is.Null);
            Assert.Throws<InvalidOperationException>(() => session.Join(1));
            Assert.Throws<InvalidOperationException>(() => session.AddPlayer(1, Side.Alpha));
        }
    }
}
