using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class HealthShareWinTests
    {
        [Test]
        public void TheTimeLimitComparesTheShareOfHealthLeftNotTheAmount()
        {
            // 1 人目は 350 残り (8 分の 3.5)、2 人目は 250 残り (8 分の 5)。量では 1 人目、割合では 2 人目が多い。
            var first = new Health(800);
            var second = new Health(400);
            first.TakeDamage(450);
            second.TakeDamage(150);

            var win = new HealthShareWin(new[] { Side.Alpha, Side.Bravo }, new[] { first, second });

            var outcome = win.CheckTimeUp(null);
            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.EqualTo((Side?)Side.Bravo));
            Assert.That(win.ScoreLimit, Is.Null);
            Assert.That(win.CheckStanding(null).IsDecided, Is.False, "the share only decides at the time limit");
        }

        [Test]
        public void TheSameShareOfHealthAtTheTimeLimitIsADraw()
        {
            var first = new Health(800);
            var second = new Health(400);
            first.TakeDamage(400);
            second.TakeDamage(200);

            var outcome = new HealthShareWin(new[] { Side.Alpha, Side.Bravo }, new[] { first, second }).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void AtTheTimeLimitTheTeamWithTheLargerSumOfSharesWins()
        {
            // Alpha は 1/2 + 1/4 = 3/4、Bravo は 1 人が無傷 (1) で 1 人が倒れて 0。合計で Bravo が多い。
            var alphaOne = new Health(400);
            var alphaTwo = new Health(800);
            var bravoOne = new Health(600);
            var bravoTwo = new Health(500);
            alphaOne.TakeDamage(200);
            alphaTwo.TakeDamage(600);
            bravoTwo.TakeDamage(500);

            var win = new HealthShareWin(new[] { Side.Alpha, Side.Alpha, Side.Bravo, Side.Bravo }, new[] { alphaOne, alphaTwo, bravoOne, bravoTwo });

            Assert.That(win.CheckTimeUp(null).Winner, Is.EqualTo((Side?)Side.Bravo));
            Assert.That(win.ShareOf(Side.Alpha), Is.EqualTo(0.75d));
            Assert.That(win.ShareOf(Side.Bravo), Is.EqualTo(1d));
            Assert.That(win.ShareOf(new Side(2)), Is.EqualTo(0d), "a side without participants has nothing left");
        }

        [Test]
        public void SumsOfSharesThatOnlyDifferInRoundingAreADraw()
        {
            // 1/3 + 1/3 と 2/3 は浮動小数では丸めが違いうるが、分数のまま比べれば同じ。
            var alphaOne = new Health(3);
            var alphaTwo = new Health(3);
            var bravo = new Health(3);
            alphaOne.TakeDamage(2);
            alphaTwo.TakeDamage(2);
            bravo.TakeDamage(1);

            var outcome = new HealthShareWin(new[] { Side.Alpha, Side.Alpha, Side.Bravo }, new[] { alphaOne, alphaTwo, bravo }).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void SharesTooCloseForADoubleStillPickTheLargerOne()
        {
            // 999999999/1000000000 と 999999998/999999999 は double では同じ値に丸まりうるが、分数では前者が大きい。
            var alpha = new Health(1000000000);
            var bravo = new Health(999999999);
            alpha.TakeDamage(1);
            bravo.TakeDamage(1);

            var outcome = new HealthShareWin(new[] { Side.Alpha, Side.Bravo }, new[] { alpha, bravo }).CheckTimeUp(null);

            Assert.That(outcome.Winner, Is.EqualTo((Side?)Side.Alpha));
        }

        [Test]
        public void NoSidesIsADraw()
        {
            var outcome = new HealthShareWin(Array.Empty<Side>(), Array.Empty<Health>()).CheckTimeUp(null);

            Assert.That(outcome.IsDecided, Is.True);
            Assert.That(outcome.Winner, Is.Null);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new HealthShareWin(null, Array.Empty<Health>()));
            Assert.Throws<ArgumentNullException>(() => new HealthShareWin(Array.Empty<Side>(), null));
            Assert.Throws<ArgumentException>(() => new HealthShareWin(new[] { Side.Alpha }, Array.Empty<Health>()));
            Assert.Throws<ArgumentException>(() => new HealthShareWin(new[] { Side.Alpha }, new Health[] { null }));
        }
    }
}
