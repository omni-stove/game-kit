using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;
using static TopDown.Core.Tests.TestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PlayerTests
    {
        private const float _frame = 1f / 60f;

        [Test]
        public void ThePlayerTakesItsBodyHealthStaminaAndDodgesFromTheData()
        {
            var spec = new Spec(playerRadius: 0.3f, playerHeight: 1.2f, playerMaxHealth: 37, dodgeCharges: 3);
            var stamina = new StaminaSpec(max: 70f, useCosts: Uses.DefaultCosts);
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, spec, stamina));
            var player = game.Player;

            Assert.That(Player.ActorId, Is.EqualTo(0));
            Assert.That(player.Spec, Is.SameAs(spec));
            Assert.That(player.Radius, Is.EqualTo(0.3f));
            Assert.That(player.Mover.Radius, Is.EqualTo(0.3f));
            Assert.That(player.Mover.Height, Is.EqualTo(1.2f));
            Assert.That(player.Health.Max, Is.EqualTo(37));
            Assert.That(player.Health.Current, Is.EqualTo(37));
            Assert.That(player.Stamina.Current, Is.EqualTo(70f), "stamina starts full");
            Assert.That(player.Dodge.Charges, Is.EqualTo(3));
            Assert.That(player.Attack.Spec, Is.SameAs(spec.Attack.Ability));
            Assert.That(player.Position, Is.EqualTo(new Vector3(Spawn.X, Game.SpawnLift, (RoomLength * 0.5f) + Spawn.Y)));
            Assert.That(player.Facing, Is.EqualTo(new Vector3(0f, 0f, 1f)), "the player starts facing into the rooms");
            Assert.That(player.IsDodging, Is.False);
            Assert.That(player.IsAttacking, Is.False);
            Assert.That(player.IsInvulnerable, Is.False);
        }

        [Test]
        public void ThePlayerStartsWhereTheRoomFileSays()
        {
            var problems = new List<string>();

            var content = Read("{}", "{ \"playerSpawn\": [2, -3] }", problems);
            var game = Started(content);

            Assert.That(problems, Is.Empty);
            var expected = content.Layout.PlayerSpawnWorld;
            Assert.That(expected, Is.EqualTo(new Vector2(2f, content.Layout.RoomCenter(0).Y - 3f)));
            Assert.That(game.Player.Position.X, Is.EqualTo(expected.X).Within(1e-4f));
            Assert.That(game.Player.Position.Z, Is.EqualTo(expected.Y).Within(1e-4f));
        }

        [Test]
        public void TheTuningFileSetsThePlayer()
        {
            var problems = new List<string>();

            var game = Started(Read("{ \"playerMaxHealth\": 55, \"playerRadius\": 0.25, \"dodgeCharges\": 4, \"dodgeInvulnerable\": false }", "{}", problems));

            Assert.That(problems, Is.Empty);
            Assert.That(game.Player.Health.Max, Is.EqualTo(55));
            Assert.That(game.Player.Radius, Is.EqualTo(0.25f));
            Assert.That(game.Player.Dodge.Charges, Is.EqualTo(4));
            Assert.That(game.Player.Spec.DodgeInvulnerable, Is.False);
        }

        [TestCase("{ \"playerMaxHealth\": 0 }")]
        [TestCase("{ \"playerRadius\": 1, \"playerHeight\": 1.99 }")]
        [TestCase("{ \"playerMaxHealth\": 1.5 }")]
        [TestCase("{ \"playerMaxHealth\": 100")]
        public void ATuningFileThatDoesNotReadLeavesTheDefaultPlayer(string json)
        {
            var problems = new List<string>();

            var game = Started(Read(json, "{}", problems));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("tuning.json"));
            Assert.That(game.Player.Health.Max, Is.EqualTo(Spec.DefaultPlayerMaxHealth));
            Assert.That(game.Player.Radius, Is.EqualTo(Spec.DefaultPlayerRadius));
        }

        [Test]
        public void OneHealthIsLostToOneStrike()
        {
            var game = Started(Make(new[] { Room("only", At(BiterKind, 0f, -3f)) }, new[] { BiterSpec(1) }, new Spec(playerMaxHealth: 1)));

            Run(game, InputFrame.None, 0.2f);

            Assert.That(game.Player.Health.IsDead, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Died));
        }

        [Test]
        public void APlayerAsTallAsItIsWideStandsOnTheFloor()
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, new Spec(playerRadius: 0.5f, playerHeight: 1f)));

            Run(game, InputFrame.None, 0.5f);

            Assert.That(game.Player.Mover.IsGrounded, Is.True);
            Assert.That(game.Player.Position.Y, Is.EqualTo(0f).Within(0.1f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ThePlayerIsInvulnerableOnlyWhileDodgingAndOnlyIfTheSpecSaysSo(bool invulnerable)
        {
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, new Spec(dodgeInvulnerable: invulnerable)));

            game.Step(new InputFrame(new Vector2(1f, 0f), true, false), _frame);

            Assert.That(game.Player.IsDodging, Is.True);
            Assert.That(game.Player.IsInvulnerable, Is.EqualTo(invulnerable));

            Run(game, InputFrame.None, Spec.DefaultDodgeSeconds + 0.05f);

            Assert.That(game.Player.IsDodging, Is.False);
            Assert.That(game.Player.IsInvulnerable, Is.False);
        }

        [Test]
        public void WithOneDodgeChargeTheSecondDodgeWaitsForTheRecharge()
        {
            var spec = new Spec(dodgeCharges: 1, dodgeRechargeSeconds: 1f, dodgeCooldownSeconds: 0f);
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, spec));
            var dodge = new InputFrame(new Vector2(1f, 0f), true, false);

            game.Step(dodge, _frame);
            Run(game, InputFrame.None, 0.4f);
            game.Step(new InputFrame(new Vector2(-1f, 0f), true, false), _frame);
            Assert.That(game.Player.IsDodging, Is.False, "no charge is left");

            Run(game, InputFrame.None, 0.7f);
            game.Step(new InputFrame(new Vector2(-1f, 0f), true, false), _frame);
            Assert.That(game.Player.IsDodging, Is.True, "the charge came back after a second");
        }

        // 溜めを長くとるのは、振っている間だけの歩く速さを測る間に振りが終わらないようにするため。
        [TestCase(0f)]
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void WhileSwingingThePlayerWalksAtTheAttackMoveFactor(float factor)
        {
            var spec = new Spec(moveSpeed: 4f, attackMoveFactor: factor, attack: new AttackSpec(1.8f, 120f, 10, 2f, 3f));
            var game = Started(Make(new[] { new RoomSpec("long", RoomWidth, 30f, new[] { At(DummyKind, 6f, 12f) }) }, new[] { Dummy() }, spec));
            var start = game.Player.Position.Z;

            game.Step(new InputFrame(new Vector2(0f, 1f), false, true), _frame);
            Assert.That(game.Player.IsAttacking, Is.True);
            Run(game, Move(0f, 1f), 1f - _frame);

            Assert.That(game.Player.IsAttacking, Is.True);
            Assert.That(game.Player.Position.Z - start, Is.EqualTo(4f * factor).Within(0.05f));
            Assert.That(game.Player.Facing.Z, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void WhileSwingingThePlayerKeepsFacingWhereTheSwingStarted()
        {
            var spec = new Spec(attack: new AttackSpec(1.8f, 120f, 10, 2f, 3f));
            var game = Started(Make(new[] { Room("only", At(DummyKind, 5f, 5f)) }, new[] { Dummy() }, spec));

            game.Step(Swing, _frame);
            Run(game, Move(1f, 0f), 0.5f);

            Assert.That(game.Player.Facing.Z, Is.EqualTo(1f).Within(1e-4f));
        }

        private static Content Read(string tuning, string rooms, List<string> problems)
        {
            return ContentJson.Read(
                new ContentSource(tuning, "tuning.json"),
                new ContentSource("{}", "stamina.json"),
                new ContentSource("{}", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource(rooms, "rooms.json"),
                problems);
        }
    }
}
