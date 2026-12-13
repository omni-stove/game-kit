using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // Unity の EditMode テストと dotnet/Platformer.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ActorStatesTests
    {
        private static readonly string[] _expectedStates = { "idle", "run", "jump", "fall", "attack", "defeated" };

        [Test]
        public void TheStateKeysAreTheOnesTheTableIsWrittenWith()
        {
            Assert.That(ActorStates.All, Is.EqualTo(_expectedStates));
        }

        [Test]
        public void StandingStillOnTheGroundIsIdle()
        {
            Assert.That(ActorStates.Of(false, false, true, Vector2.Zero), Is.EqualTo(ActorStates.Idle));
        }

        [Test]
        public void MovingSidewaysOnTheGroundIsRunningEitherWay()
        {
            Assert.That(ActorStates.Of(false, false, true, new Vector2(3f, 0f)), Is.EqualTo(ActorStates.Run));
            Assert.That(ActorStates.Of(false, false, true, new Vector2(-0.5f, 0f)), Is.EqualTo(ActorStates.Run));
        }

        [Test]
        public void RisingInTheAirIsJumpingAndOtherwiseFalling()
        {
            Assert.That(ActorStates.Of(false, false, false, new Vector2(4f, 2f)), Is.EqualTo(ActorStates.Jump));
            Assert.That(ActorStates.Of(false, false, false, new Vector2(4f, -2f)), Is.EqualTo(ActorStates.Fall));
            Assert.That(ActorStates.Of(false, false, false, Vector2.Zero), Is.EqualTo(ActorStates.Fall), "the top of the arc already counts as falling");
        }

        [Test]
        public void AttackingWinsOverMovingAndDefeatWinsOverAll()
        {
            Assert.That(ActorStates.Of(false, true, false, new Vector2(4f, 2f)), Is.EqualTo(ActorStates.Attack));
            Assert.That(ActorStates.Of(false, true, true, new Vector2(4f, 0f)), Is.EqualTo(ActorStates.Attack));
            Assert.That(ActorStates.Of(true, true, false, new Vector2(4f, 2f)), Is.EqualTo(ActorStates.Defeated));
            Assert.That(ActorStates.Of(true, false, true, Vector2.Zero), Is.EqualTo(ActorStates.Defeated));
        }

        [TestCase("idle", "idle")]
        [TestCase("run", "run")]
        [TestCase("jump", "jump")]
        [TestCase("fall", "fall")]
        [TestCase("attack", "attack")]
        [TestCase("defeated", "defeated")]
        public void TheDefaultTableNamesEachClipAfterItsState(string state, string clipId)
        {
            Assert.That(ActorStates.ClipFor(Spec.DefaultFlipbookStates, state), Is.EqualTo(clipId));
        }

        [Test]
        public void AWrittenTableLeadsEachStateToItsClip()
        {
            var map = new FlipbookStateMap(
                TestContent.Of(new FlipbookStateClip(ActorStates.Run, "hero-run"), new FlipbookStateClip(ActorStates.Defeated, "hero-down")));

            Assert.That(ActorStates.ClipFor(map, ActorStates.Run), Is.EqualTo("hero-run"));
            Assert.That(ActorStates.ClipFor(map, ActorStates.Defeated), Is.EqualTo("hero-down"));
        }

        [Test]
        public void AStateMissingFromTheTableGivesTheFallbackOrNoClip()
        {
            var listed = TestContent.Of(new FlipbookStateClip(ActorStates.Run, "hero-run"));

            Assert.That(ActorStates.ClipFor(new FlipbookStateMap(listed), ActorStates.Jump), Is.Empty);
            Assert.That(ActorStates.ClipFor(new FlipbookStateMap(listed, "hero-stand"), ActorStates.Jump), Is.EqualTo("hero-stand"));
            Assert.That(ActorStates.ClipFor(FlipbookStateMap.Empty, ActorStates.Idle), Is.Empty);
        }

        [Test]
        public void ClipForRefusesNoTable()
        {
            Assert.Throws<ArgumentNullException>(() => ActorStates.ClipFor(null, ActorStates.Idle));
        }

        [Test]
        public void ThePlayerStateIsReadFromTheGame()
        {
            var map = TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, TestContent.Arena("a"), TestContent.ClosedGoal());
            var game = new Game(TestContent.With(map));

            game.Step(InputFrame.None);
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Idle));

            game.Step(new InputFrame(1f, false, false, false));
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Run));

            game.Step(new InputFrame(0f, true, true, false));
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Jump));

            game.Step(new InputFrame(0f, false, true, false, true));
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Attack));

            game.Health.TakeDamage(game.Health.Max);
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Defeated));
        }

        [Test]
        public void TheEnemyStateIsReadFromTheEnemy()
        {
            var enemy = new Game(Content.Default).Enemies[0];

            Assert.That(ActorStates.Of(enemy), Is.EqualTo(ActorStates.Fall), "not yet on the ground before the first step");

            enemy.Health.TakeDamage(enemy.Health.Max);
            Assert.That(ActorStates.Of(enemy), Is.EqualTo(ActorStates.Defeated));
        }

        [Test]
        public void ReadingAStateRefusesNoGameOrEnemy()
        {
            Assert.Throws<ArgumentNullException>(() => ActorStates.Of((Game)null));
            Assert.Throws<ArgumentNullException>(() => ActorStates.Of((Enemy)null));
        }
    }
}
