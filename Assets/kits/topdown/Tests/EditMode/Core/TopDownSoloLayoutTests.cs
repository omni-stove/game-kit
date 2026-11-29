using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownSoloLayoutTests
    {
        [Test]
        public void ItHoldsOneSideWithRoomForOne()
        {
            var layout = new TopDownSoloLayout(Side.Bravo);

            Assert.That(layout.Side, Is.EqualTo(Side.Bravo));
            Assert.That(layout.FixedSides, Is.EqualTo(new[] { Side.Bravo }));
            Assert.That(layout.Capacity, Is.EqualTo(1));
            Assert.That(layout.Contains(Side.Bravo), Is.True);
            Assert.That(layout.Contains(Side.Alpha), Is.False);
            Assert.That(layout.Contains(new Side(7)), Is.False);
        }

        [Test]
        public void ASideThatIsNotATeamWorksToo()
        {
            var layout = new TopDownSoloLayout(new Side(7));

            Assert.That(layout.Contains(new Side(7)), Is.True);
            Assert.That(layout.Assign(0, side => 0), Is.EqualTo(new Side(7)));
        }

        [Test]
        public void TheFirstJoinerGetsTheSideAndNoOneAfter()
        {
            var layout = new TopDownSoloLayout(Side.Alpha);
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
        public void AssignNeedsAMemberCount()
        {
            Assert.Throws<ArgumentNullException>(() => new TopDownSoloLayout(Side.Alpha).Assign(0, null));
        }

        [Test]
        public void TheGamePutsThePlayerAloneOnItsSide()
        {
            var game = new TopDownGame(TopDownContent.Default);
            game.Start();

            Assert.That(TopDownGame.PlayerSide, Is.EqualTo(Side.Alpha));
            Assert.That(game.Score, Is.Zero, "the player's side starts with no points");
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }
    }
}
