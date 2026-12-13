using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using static TopDown.Core.Tests.TestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class GameTests
    {
        private const float _frame = 1f / 60f;
        private static readonly int[] _poisonHurts = { 3, 3 };

        [Test]
        public void TheGamePutsThePlayerAloneOnItsSide()
        {
            var game = new Game(Content.Default);
            game.Start();

            Assert.That(Game.PlayerSide, Is.EqualTo(Side.Alpha));
            Assert.That(game.Score, Is.Zero, "the player's side starts with no points");
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void ThePlayerWalksOnTheFloorAtTheTunedSpeed()
        {
            var game = Started(Make(new[] { new RoomSpec("long", RoomWidth, 30f, new[] { At(DummyKind, 6f, 12f) }) }, new[] { Dummy() }));
            var start = game.Player.Position;

            Run(game, Move(0f, 1f), 1f);

            Assert.That(game.Player.Position.Z - start.Z, Is.EqualTo(Spec.DefaultMoveSpeed).Within(0.05f));
            Assert.That(game.Player.Position.X, Is.EqualTo(start.X).Within(1e-4f));
            Assert.That(game.Player.Position.Y, Is.EqualTo(0f).Within(0.1f), "the player stands on the floor");
            Assert.That(game.Player.Mover.IsGrounded, Is.True);
            Assert.That(game.Player.Facing.Z, Is.EqualTo(1f).Within(1e-4f), "the player faces where it walks");
        }

        [Test]
        public void TheEndWallStopsThePlayer()
        {
            var game = Started(Make(new[] { new RoomSpec("long", RoomWidth, 30f, new[] { At(DummyKind, 6f, 12f) }) }, new[] { Dummy() }));

            Run(game, Move(0f, 1f), 6f);

            Assert.That(game.Player.Position.Z, Is.LessThanOrEqualTo(30f - Spec.DefaultPlayerRadius + 0.01f));
            Assert.That(game.Player.Position.Z, Is.GreaterThan(29f));
        }

        [Test]
        public void ADodgeCoversTheDodgeDistanceSpendsStaminaAndACharge()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }));
            var start = game.Player.Position;

            game.Step(new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false), _frame);
            Assert.That(game.Player.IsDodging, Is.True);
            Run(game, InputFrame.None, 0.3f);

            Assert.That(game.Player.IsDodging, Is.False);
            Assert.That(game.Player.Position.X - start.X, Is.EqualTo(Spec.DefaultDodgeDistance).Within(0.05f));
            Assert.That(game.Player.Facing.X, Is.EqualTo(1f).Within(1e-4f), "the player faces the dodge");
            Assert.That(game.Player.Stamina.Current, Is.EqualTo(StaminaSpec.DefaultMax - Uses.DefaultDodgeCost).Within(0.01f), "stamina waits a second before it comes back");
            Assert.That(game.Player.Dodge.Charges, Is.EqualTo(Spec.DefaultDodgeCharges - 1));
        }

        [Test]
        public void WithoutAStickTheDodgeGoesWhereThePlayerFaces()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }));
            var start = game.Player.Position;

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, true, false), _frame);
            Run(game, InputFrame.None, 0.3f);

            Assert.That(game.Player.Position.Z - start.Z, Is.EqualTo(Spec.DefaultDodgeDistance).Within(0.05f));
        }

        [Test]
        public void TooLittleStaminaRefusesTheDodge()
        {
            var stamina = new StaminaSpec(max: 30f, recoverAmount: 10f, useCosts: Uses.DefaultCosts);
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, stamina: stamina));
            var dodge = new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false);

            game.Step(dodge, _frame);
            Run(game, InputFrame.None, 0.7f);
            game.Step(dodge, _frame);

            Assert.That(game.Player.IsDodging, Is.False);
            Assert.That(game.Player.Dodge.Charges, Is.EqualTo(Spec.DefaultDodgeCharges - 1), "the refused dodge keeps its charge");
            Assert.That(game.Player.Stamina.Current, Is.EqualTo(30f - Uses.DefaultDodgeCost).Within(0.01f));
        }

        [Test]
        public void AnEnemyStrikeMissesWhileThePlayerDodges()
        {
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(10) }));

            game.Step(new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false), _frame);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Enemies[0].Attack.Charges, Is.Zero, "the enemy has struck");
            Assert.That(game.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth));
        }

        [Test]
        public void AnEnemyStrikeLandsWithoutADodgeOrWhenTheDodgeIsNotInvulnerable()
        {
            var standing = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(10) }));
            Run(standing, InputFrame.None, 0.2f);
            Assert.That(standing.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 10));

            var exposed = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(10) }, new Spec(dodgeInvulnerable: false)));
            exposed.Step(new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false), _frame);
            Run(exposed, InputFrame.None, 0.2f);
            Assert.That(exposed.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 10));
        }

        [Test]
        public void ThePlayerIsMovingOnlyInTheStepItWalks()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }));
            Assert.That(game.Player.IsMoving, Is.False);

            game.Step(Move(1f, 0f), _frame);
            Assert.That(game.Player.IsMoving, Is.True);
            Assert.That(Poses.Of(game.Player), Is.EqualTo(Pose.Walk));

            game.Step(InputFrame.None, _frame);
            Assert.That(game.Player.IsMoving, Is.False);
            Assert.That(Poses.Of(game.Player), Is.EqualTo(Pose.Idle));
        }

        [Test]
        public void AStrikeShowsThePlayerHurtForTheTunedSeconds()
        {
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(10) }, new Spec(hurtPoseSeconds: 0.5f)));
            Assert.That(game.Player.IsHurt, Is.False);

            for (var i = 0; i < 30 && game.Player.Health.Current == Spec.DefaultPlayerMaxHealth; i++)
            {
                game.Step(InputFrame.None, _frame);
            }

            Assert.That(game.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 10), "the biter has struck");
            Assert.That(game.Player.HurtSeconds, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(Poses.Of(game.Player), Is.EqualTo(Pose.Hurt));

            Run(game, InputFrame.None, 0.45f);
            Assert.That(game.Player.IsHurt, Is.True);

            Run(game, InputFrame.None, 0.1f);
            Assert.That(game.Player.IsHurt, Is.False);
            Assert.That(game.Player.HurtSeconds, Is.Zero);
        }

        [Test]
        public void WithNoHurtSecondsAStrikeShowsNoHurtPose()
        {
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(10) }, new Spec(hurtPoseSeconds: 0f)));

            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 10));
            Assert.That(game.Player.IsHurt, Is.False);
        }

        [Test]
        public void ASwingThatLeavesTheEnemyStandingShowsItHurt()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 0f, -3.5f)) }, new[] { Dummy(100) }));
            Assert.That(game.Enemies[0].IsHurt, Is.False);

            game.Step(Swing, _frame);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Enemies[0].Health.Current, Is.EqualTo(100 - Spec.DefaultAttackDamage));
            Assert.That(game.Enemies[0].IsHurt, Is.True);
            Assert.That(Poses.Of(game.Enemies[0]), Is.EqualTo(Pose.Hurt));

            Run(game, InputFrame.None, Spec.DefaultHurtPoseSeconds);
            Assert.That(game.Enemies[0].IsHurt, Is.False);
            Assert.That(Poses.Of(game.Enemies[0]), Is.EqualTo(Pose.Idle), "the dummy holds still");
        }

        [Test]
        public void APoisonedStrikeKeepsHurtingUntilItWearsOff()
        {
            var poison = new StatusEffectSpec("poison", 1f, 0.5f, 3);
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1, 10f, poison) }));

            Run(game, InputFrame.None, 0.15f);
            Assert.That(game.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 1));
            Assert.That(game.Player.StatusEffects.Has("poison"), Is.True);

            Run(game, InputFrame.None, 1.2f);
            Assert.That(game.Player.Health.Current, Is.EqualTo(Spec.DefaultPlayerMaxHealth - 1 - 6), "two ticks of 3 in one second");
            Assert.That(game.Player.StatusEffects.Has("poison"), Is.False);
        }

        [Test]
        public void PoisonTicksAreToldAsHurts()
        {
            var poison = new StatusEffectSpec("poison", 1f, 0.5f, 3);
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1, 10f, poison) }));
            Run(game, InputFrame.None, 0.15f);
            var hurts = new List<int>();
            game.PlayerHurt += hurts.Add;

            Run(game, InputFrame.None, 1.2f);

            Assert.That(hurts, Is.EqualTo(_poisonHurts));
        }

        [Test]
        public void AnInvulnerableDodgeShrugsOffPoisonTicks()
        {
            var poison = new StatusEffectSpec("poison", 1f, 0.05f, 1);
            var standing = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1, 10f, poison) }));
            var dodging = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1, 10f, poison) }));
            Run(standing, InputFrame.None, 0.15f);
            Run(dodging, InputFrame.None, 0.15f);

            standing.Step(InputFrame.None, _frame);
            dodging.Step(new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false), _frame);
            Assert.That(dodging.Player.IsInvulnerable, Is.True);
            Run(standing, InputFrame.None, 1.2f);
            Run(dodging, InputFrame.None, 1.2f);

            Assert.That(standing.Player.StatusEffects.Has("poison"), Is.False);
            Assert.That(dodging.Player.StatusEffects.Has("poison"), Is.False, "the poison still wears off on time");
            Assert.That(dodging.Player.Health.Current, Is.GreaterThan(standing.Player.Health.Current));
        }

        [Test]
        public void TheLastPoisonTickThatKillsEndsTheGameAndClearsThePoison()
        {
            var poison = new StatusEffectSpec("poison", 5f, 0.5f, 10);
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1, 10f, poison) }, new Spec(playerMaxHealth: 21)));

            Run(game, InputFrame.None, 1.5f);

            Assert.That(game.Player.Health.IsDead, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Died));
            Assert.That(game.Player.StatusEffects.Count, Is.Zero);
        }

        [Test]
        public void ASwingHurtsTheEnemyInFrontAndClearingTheOnlyRoomWins()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 0f, -3.5f)) }, new[] { Dummy(30) }));
            var killed = new List<Enemy>();
            var cleared = new List<int>();
            var ended = new List<Outcome>();
            game.EnemyKilled += killed.Add;
            game.RoomCleared += cleared.Add;
            game.Ended += ended.Add;

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, true), _frame);
            Assert.That(game.Player.IsAttacking, Is.True, "the swing winds up first");
            Assert.That(game.Enemies[0].IsDead, Is.False);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Enemies[0].IsDead, Is.True);
            Assert.That(killed, Is.EqualTo(new[] { game.Enemies[0] }));
            Assert.That(cleared, Is.EqualTo(new List<int> { 0 }));
            Assert.That(ended, Is.EqualTo(new[] { Outcome.Won }));
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.ClearedRooms, Is.EqualTo(1));
            Assert.That(game.Player.Stamina.Current, Is.EqualTo(StaminaSpec.DefaultMax - Uses.DefaultAttackCost).Within(0.01f));
        }

        [Test]
        public void ASwingMissesTheEnemyBehind()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 0f, -6f)) }, new[] { Dummy(30) }));

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, true), _frame);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Enemies[0].Health.Current, Is.EqualTo(30));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void TheDoorHoldsUntilTheRoomIsCleared()
        {
            var game = Started(Make(new[] { Room("first", At(DummyKind, 5f, 5f)), Room("second", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }));

            Run(game, Move(0f, 1f), 4f);

            var doorFace = RoomLength - (LayoutSpec.DefaultWallThickness * 0.5f);
            Assert.That(game.Player.Position.Z, Is.LessThanOrEqualTo(doorFace - Spec.DefaultPlayerRadius + 0.01f));
            Assert.That(game.IsDoorOpen(0), Is.False);
            Assert.That(game.CurrentRoom, Is.EqualTo(0));
            Assert.That(game.Enemies[1].IsAwake, Is.False, "the next room sleeps until the player enters it");
        }

        [Test]
        public void ClearingARoomOpensItsDoorAndTheNextRoomWakesOnEntry()
        {
            var game = Started(Make(new[] { Room("first", At(DummyKind, 0f, -3.5f)), Room("second", At(DummyKind, 5f, 5f)) }, new[] { Dummy(30) }));
            var entered = new List<int>();
            game.RoomEntered += entered.Add;

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, true), _frame);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.IsRoomCleared(0), Is.True);
            Assert.That(game.IsDoorOpen(0), Is.True);
            Assert.That(game.ClearedRooms, Is.EqualTo(1));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing), "one more room to go");

            Run(game, Move(0f, 1f), 3f);

            Assert.That(game.CurrentRoom, Is.EqualTo(1));
            Assert.That(entered, Is.EqualTo(new List<int> { 1 }));
            Assert.That(game.Enemies[1].IsAwake, Is.True);
            Assert.That(game.IsRoomCleared(1), Is.False);
        }

        [Test]
        public void AnEmptyRoomIsClearedOnEntry()
        {
            var game = Started(Make(new[] { Room("first", At(DummyKind, 0f, -3.5f)), Room("empty") }, new[] { Dummy(30) }));

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, true), _frame);
            Run(game, InputFrame.None, 0.2f);
            Run(game, Move(0f, 1f), 3f);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.ClearedRooms, Is.EqualTo(2));
        }

        [Test]
        public void EachClearedRoomScoresTheSpecsPointsAndAllRoomsWin()
        {
            var spec = new Spec(scorePerRoom: 5);
            var game = Started(Make(new[] { Room("first", At(DummyKind, 0f, -3.5f)), Room("empty") }, new[] { Dummy(30) }, spec));

            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, true), _frame);
            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Score, Is.EqualTo(5d));
            Assert.That(game.ClearedRooms, Is.EqualTo(1));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));

            Run(game, Move(0f, 1f), 3f);

            Assert.That(game.Score, Is.EqualTo(10d));
            Assert.That(game.ClearedRooms, Is.EqualTo(2));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
        }

        [Test]
        public void ThePlayerLosesWhenItsHealthRunsOut()
        {
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(500) }));

            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Player.Health.IsDead, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Died));
            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
        }

        [Test]
        public void ThePlayerLosesWhenTimeRunsOut()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, new Spec(timeLimitSeconds: 1f)));

            Run(game, InputFrame.None, 1.1f);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.TimeUp));
        }

        [Test]
        public void TheDefaultGruntsCloseInOnThePlayer()
        {
            var game = Started(Content.Default);
            var before = game.DistanceToPlayer(game.Enemies[0]);

            Run(game, InputFrame.None, 1f);

            Assert.That(game.Enemies[0].IsAwake, Is.True);
            Assert.That(game.DistanceToPlayer(game.Enemies[0]), Is.LessThan(before - 1f));
            Assert.That(game.Enemies[2].IsAwake, Is.False, "the second room still sleeps");
        }

        [Test]
        public void EnemiesDoNotStandInsideThePlayer()
        {
            var game = Started(Content.Default);

            Run(game, InputFrame.None, 4f);

            foreach (var enemy in game.Enemies)
            {
                if (enemy.IsAwake && !enemy.IsDead)
                {
                    Assert.That(game.DistanceToPlayer(enemy), Is.GreaterThan(enemy.Radius + game.Player.Radius - 0.05f));
                }
            }
        }

        [Test]
        public void StepRefusesANegativeOrInfiniteTime()
        {
            var game = Started(Content.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(InputFrame.None, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => new Game(null));
        }

        [Test]
        public void TheInputMoveIsClampedToOne()
        {
            var input = new InputFrame(new System.Numerics.Vector2(3f, 4f), false, false);

            Assert.That(input.Move.Length(), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(new InputFrame(new System.Numerics.Vector2(float.NaN, 0f), false, false).Move, Is.EqualTo(System.Numerics.Vector2.Zero));
        }
    }
}
