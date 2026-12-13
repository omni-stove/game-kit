using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class FlipbookStatesTests
    {
        [TestCase(0f, false, false, FlipbookStates.Idle)]
        [TestCase(-1f, false, false, FlipbookStates.BankLeft)]
        [TestCase(-0.70710678f, false, false, FlipbookStates.BankLeft)]
        [TestCase(1f, false, false, FlipbookStates.BankRight)]
        [TestCase(0.70710678f, false, false, FlipbookStates.BankRight)]
        [TestCase(-1f, true, false, FlipbookStates.Hit)]
        [TestCase(0f, true, false, FlipbookStates.Hit)]
        [TestCase(1f, true, true, FlipbookStates.Down)]
        [TestCase(0f, false, true, FlipbookStates.Down)]
        public void TheStateIsDownThenHitThenTheSideOfTheHeading(float headingX, bool hit, bool down, string expected)
        {
            Assert.That(FlipbookStates.State(headingX, hit, down), Is.EqualTo(expected));
        }

        [TestCase(0f, false, false, "idle")]
        [TestCase(-1f, false, false, "bankLeft")]
        [TestCase(1f, false, false, "bankRight")]
        [TestCase(1f, true, false, "hit")]
        [TestCase(-1f, true, true, "down")]
        public void TheDefaultMapPlaysTheClipNamedLikeTheState(float headingX, bool hit, bool down, string expected)
        {
            Assert.That(FlipbookStates.ClipFor(FlipbookStates.DefaultMap, headingX, hit, down), Is.EqualTo(expected));
        }

        [TestCase(0f, false, false, "ship.cruise")]
        [TestCase(-1f, false, false, "ship.lean")]
        [TestCase(1f, false, false, "ship.lean")]
        [TestCase(0f, true, false, "ship.cruise")]
        [TestCase(0f, false, true, "ship.burst")]
        public void AWrittenMapPicksItsClipAndFallsBackForTheRest(float headingX, bool hit, bool down, string expected)
        {
            var map = new FlipbookStateMap(
                new[]
                {
                    new FlipbookStateClip(FlipbookStates.Idle, "ship.cruise"),
                    new FlipbookStateClip(FlipbookStates.BankLeft, "ship.lean"),
                    new FlipbookStateClip(FlipbookStates.BankRight, "ship.lean"),
                    new FlipbookStateClip(FlipbookStates.Down, "ship.burst"),
                },
                "ship.cruise");

            Assert.That(FlipbookStates.ClipFor(map, headingX, hit, down), Is.EqualTo(expected));
        }

        [Test]
        public void AStateMissingFromAMapWithoutAFallbackKeepsTheCurrentClip()
        {
            var map = new FlipbookStateMap(new[] { new FlipbookStateClip(FlipbookStates.Idle, "idle") });

            Assert.That(FlipbookStates.ClipFor(map, -1f, false, false), Is.Empty);
            Assert.That(FlipbookStates.ClipFor(map, 0f, false, false), Is.EqualTo("idle"));
            Assert.That(FlipbookStates.ClipFor(map, null), Is.Empty);
        }

        [Test]
        public void AMissingMapOrSourceIsRefused()
        {
            Assert.Throws<System.ArgumentNullException>(() => FlipbookStates.ClipFor(null, 0f, false, false));
            Assert.Throws<System.ArgumentNullException>(() => FlipbookStates.State((Player)null));
            Assert.Throws<System.ArgumentNullException>(() => FlipbookStates.State(null, 0.1f, false));
        }

        [Test]
        public void ThePlayerBanksToTheSideItIsPushedAndIsHitWhileInvincibleAfterAHit()
        {
            var game = new Game(Content.Default);
            Assert.That(FlipbookStates.State(game.Player), Is.EqualTo(FlipbookStates.Idle));

            game.Step(new InputFrame(new Vector2(-1f, 0f), false, false, false));
            Assert.That(FlipbookStates.State(game.Player), Is.EqualTo(FlipbookStates.BankLeft));

            game.Step(new InputFrame(new Vector2(1f, 1f), false, false, false));
            Assert.That(FlipbookStates.State(game.Player), Is.EqualTo(FlipbookStates.BankRight));

            game.Step(new InputFrame(new Vector2(0f, 1f), false, false, false));
            Assert.That(FlipbookStates.State(game.Player), Is.EqualTo(FlipbookStates.Idle));

            game.Player.HitInvulnerability.Start(1f);
            Assert.That(FlipbookStates.State(game.Player), Is.EqualTo(FlipbookStates.Hit));
        }

        [Test]
        public void AnEnemyIsHitForTheHitSecondsAfterAShotLands()
        {
            // 自機の真上に止まった硬いボスへ撃ち、当たった刻みで止める。
            var game = TestContent.BossOnly(TestContent.Kind(TestContent.BossId, new PhaseSpec(health: 1000)), new Vector2(192f, 300f));
            for (var i = 0; i < 60 && (game.Boss == null || game.Boss.SinceHit > 0f); i++)
            {
                game.Step(TestContent.Shoot(false));
            }

            var boss = game.Boss;
            Assert.That(boss.SinceHit, Is.Zero, "a shot landed on the boss");
            Assert.That(FlipbookStates.State(boss, 0.1f, false), Is.EqualTo(FlipbookStates.Hit));
            Assert.That(FlipbookStates.State(boss, 0f, false), Is.EqualTo(FlipbookStates.Idle), "no hit state with zero hit seconds");
            Assert.That(FlipbookStates.State(boss, 0.1f, true), Is.EqualTo(FlipbookStates.Down));

            // 0.1 秒は 60 刻み毎秒で 6 刻み。飛んでいる弾を消して撃つのを止め、もう当たらないようにして進める。
            game.Shots.Clear();
            game.FocusShots.Clear();
            TestContent.Run(game, InputFrame.None, 6);
            Assert.That(boss.SinceHit, Is.EqualTo(0.1f).Within(1e-4f));
            Assert.That(FlipbookStates.State(boss, 0.2f, false), Is.EqualTo(FlipbookStates.Hit));
            Assert.That(FlipbookStates.State(boss, 0.05f, false), Is.EqualTo(FlipbookStates.Idle));
        }

        [Test]
        public void AnEnemyBanksToTheSideItMovesAndIsNeverHitUnshot()
        {
            var grunt = TestContent.Kind(TestContent.GruntId, new PhaseSpec(health: 1000));
            var idle = TestContent.Kind(TestContent.BossId, new PhaseSpec());
            var path = new[] { new Vector2(300f, 400f), new Vector2(100f, 400f) };
            var game = new Game(TestContent.Make(
                new[] { TestContent.Spawn(0f, TestContent.GruntId, path) },
                TestContent.Spawn(TestContent.Never, TestContent.BossId, new Vector2(192f, 400f)),
                new[] { grunt, idle }));

            TestContent.Run(game, InputFrame.None, 2);

            var enemy = game.Enemies[0];
            Assert.That(enemy.SinceHit, Is.EqualTo(float.PositiveInfinity));
            Assert.That(enemy.Moved.X, Is.LessThan(0f));
            Assert.That(FlipbookStates.State(enemy, float.MaxValue, false), Is.EqualTo(FlipbookStates.BankLeft));
        }
    }
}
