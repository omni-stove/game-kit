using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;
using static TopDown.Core.Tests.TopDownTestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownEnemyTests
    {
        [Test]
        public void EachEnemyTakesItsKindRoomAndPlaceFromTheData()
        {
            var kind = new TopDownEnemySpec(DummyKind, IdleTree, maxHealth: 42, radius: 0.3f, height: 1.1f);
            var game = Started(Make(new[] { Room("first", At(DummyKind, 1f, 2f)), Room("second", At(DummyKind, -2f, 3f)) }, new[] { kind }));
            var first = game.Enemies[0];
            var second = game.Enemies[1];

            Assert.That(first.Spec, Is.SameAs(kind));
            Assert.That(first.Index, Is.EqualTo(0));
            Assert.That(first.ActorId, Is.EqualTo(1), "0 is the player");
            Assert.That(first.RoomIndex, Is.EqualTo(0));
            Assert.That(first.Spawn, Is.EqualTo(new Vector3(1f, TopDownGame.SpawnLift, (RoomLength * 0.5f) + 2f)));
            Assert.That(second.Index, Is.EqualTo(1));
            Assert.That(second.ActorId, Is.EqualTo(2));
            Assert.That(second.RoomIndex, Is.EqualTo(1));
            Assert.That(second.Spawn, Is.EqualTo(new Vector3(-2f, TopDownGame.SpawnLift, RoomLength + (RoomLength * 0.5f) + 3f)));

            Assert.That(first.Health.Max, Is.EqualTo(42));
            Assert.That(first.Health.Current, Is.EqualTo(42));
            Assert.That(first.Radius, Is.EqualTo(0.3f));
            Assert.That(first.Mover.Radius, Is.EqualTo(0.3f));
            Assert.That(first.Mover.Height, Is.EqualTo(1.1f));
            Assert.That(first.Attack.Spec, Is.SameAs(kind.Attack.Ability));
            Assert.That(first.Facing, Is.EqualTo(new Vector3(0f, 0f, -1f)), "an enemy starts facing the player's side");
            Assert.That(first.MoveSpeed, Is.Zero);
            Assert.That(first.IsDashing, Is.False);
            Assert.That(first.IsAttacking, Is.False);
            Assert.That(first.IsAwake, Is.True, "the first room wakes when the game starts");
            Assert.That(second.IsAwake, Is.False);
        }

        [Test]
        public void AnEnemyFallsOntoTheFloorAndFacesThePlayer()
        {
            var game = Started(Lone(Tree(BehaviorNodeSpec.Action(TopDownBrain.Hold, BehaviorArgs.Empty)), LoneSpec(), new Vector2(4f, -12f)));

            Run(game, TopDownInput.None, 1f);

            var enemy = game.Enemies[0];
            Assert.That(enemy.Position.Y, Is.EqualTo(0f).Within(0.1f));
            Assert.That(enemy.Mover.IsGrounded, Is.True);
            Assert.That(enemy.Facing.X, Is.EqualTo(-1f).Within(1e-4f), "the player stands to the -x side");
        }

        [Test]
        public void ASleepingEnemyDoesNotAct()
        {
            var biter = new TopDownEnemySpec(BiterKind, BiterTree, attack: Anywhere(10));
            var game = Started(Make(new[] { Room("first", At(DummyKind, 5f, 5f)), Room("second", At(BiterKind, 0f, -6f)) }, new[] { Dummy(), biter }));

            Run(game, TopDownInput.None, 1f);

            Assert.That(game.Enemies[1].IsAwake, Is.False);
            Assert.That(game.Enemies[1].Attack.Charges, Is.EqualTo(1), "it has not swung");
            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth));
        }

        [Test]
        public void AnEnemyWalksAtItsKindsMoveSpeed()
        {
            var slow = Walked(1f);
            var fast = Walked(3f);

            Assert.That(slow, Is.GreaterThan(0.5f));
            Assert.That(fast / slow, Is.EqualTo(3f).Within(0.05f));
        }

        [Test]
        public void AnEnemyWithNoMoveSpeedStaysPut()
        {
            Assert.That(Walked(0f), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void OneHealthIsKilledByOneSwingAndADeadEnemyStops()
        {
            var game = Started(Lone(Tree(BehaviorNodeSpec.Action(TopDownBrain.Chase, BehaviorArgs.Empty)), LoneSpec(2f, maxHealth: 1), new Vector2(0f, -10.5f)));
            var killed = new List<TopDownEnemy>();
            game.EnemyKilled += killed.Add;

            game.Step(Swing, 1f / 60f);
            Run(game, TopDownInput.None, 0.2f);

            var enemy = game.Enemies[0];
            Assert.That(enemy.IsDead, Is.True);
            Assert.That(killed, Is.EqualTo(new[] { enemy }));
            Assert.That(enemy.MoveSpeed, Is.Zero);
            Assert.That(enemy.IsDashing, Is.False);
            Assert.That(enemy.IsAttacking, Is.False);
            Assert.That(game.Outcome, Is.EqualTo(TopDownOutcome.Won));
        }

        [Test]
        public void AnEnemyAsTallAsItIsWideStandsInTheRoom()
        {
            var kind = new TopDownEnemySpec(LoneKind, LoneKind, radius: 0.5f, height: 1f, attack: Anywhere(1));

            var game = Started(Lone(Tree(BehaviorNodeSpec.Action(TopDownBrain.Hold, BehaviorArgs.Empty)), kind, new Vector2(0f, 4f)));
            Run(game, TopDownInput.None, 0.5f);

            Assert.That(game.Enemies[0].Mover.Height, Is.EqualTo(1f));
            Assert.That(game.Enemies[0].Mover.IsGrounded, Is.True);
        }

        [Test]
        public void TheEnemyFileSetsWhatTheEnemiesInTheGameAre()
        {
            var problems = new List<string>();

            var content = Read("{ \"enemies\": [ { \"id\": \"grunt\", \"maxHealth\": 5, \"radius\": 0.3, \"height\": 0.9 }, { \"id\": \"stalker\" } ] }", problems);
            var game = new TopDownGame(content);

            Assert.That(problems, Is.Empty);
            Assert.That(game.Enemies[0].Spec.Id, Is.EqualTo(TopDownEnemyCatalog.GruntId));
            Assert.That(game.Enemies[0].Health.Max, Is.EqualTo(5));
            Assert.That(game.Enemies[0].Radius, Is.EqualTo(0.3f));
            Assert.That(game.Enemies[0].Mover.Height, Is.EqualTo(0.9f));
            Assert.That(game.Enemies[3].Spec.Id, Is.EqualTo(TopDownEnemyCatalog.StalkerId), "the hall puts a grunt first and stalkers after it");
            Assert.That(game.Enemies[3].Health.Max, Is.EqualTo(TopDownEnemySpec.DefaultMaxHealth), "an item left out keeps the kind default");
        }

        [TestCase("{ \"enemies\": [ { \"id\": \"grunt\", \"maxHealth\": 0 }, { \"id\": \"stalker\" } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"grunt\", \"maxHealth\": \"many\" }, { \"id\": \"stalker\" } ] }")]
        [TestCase("{ \"enemies\": [ { \"id\": \"grunt\" ")]
        public void AnEnemyFileThatDoesNotReadLeavesTheDefaultKindsInTheGame(string json)
        {
            var problems = new List<string>();

            var game = new TopDownGame(Read(json, problems));

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("enemies.json"));
            Assert.That(game.Enemies[0].Health.Max, Is.EqualTo(TopDownEnemyCatalog.Default.Find(TopDownEnemyCatalog.GruntId).MaxHealth));
        }

        private static float Walked(float moveSpeed)
        {
            // 届く距離の短い振りにするのは、追う行動が既定で振りの届く距離の 8 割で止まり、遠くまで届くと歩き出さないため。
            var kind = LoneSpec(moveSpeed, attack: new TopDownAttackSpec(1f, 90f, 1, 0f, 1f));
            var game = Started(Lone(Tree(BehaviorNodeSpec.Action(TopDownBrain.Chase, BehaviorArgs.Empty)), kind, new Vector2(0f, 8f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1f);

            return start - game.Enemies[0].Position.Z;
        }

        private static TopDownContent Read(string enemies, List<string> problems)
        {
            return TopDownContentJson.Read(
                new TopDownSource("{}", "tuning.json"),
                new TopDownSource("{}", "stamina.json"),
                new TopDownSource(enemies, "enemies.json"),
                new TopDownSource("{}", "behaviors.json"),
                new TopDownSource("{}", "rooms.json"),
                problems);
        }
    }
}
