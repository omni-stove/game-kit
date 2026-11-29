using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;
using static TopDown.Core.Tests.TopDownTestContent;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownBrainTests
    {
        private const int _strike = 7;

        [TestCase(8.05f, true)]
        [TestCase(7.95f, false)]
        public void TargetWithinComparesThePlanarDistanceWithItsArg(float distance, bool strikes)
        {
            var tree = Tree(Sequence(Condition(TopDownBrain.TargetWithin, Arg(TopDownBrain.DistanceArg, distance)), Action(TopDownBrain.Attack)));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, -4f)));
            Assert.That(game.DistanceToPlayer(game.Enemies[0]), Is.EqualTo(8f).Within(1e-3f));

            Run(game, TopDownInput.None, 0.3f);

            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth - (strikes ? _strike : 0)));
        }

        [TestCase(-0.5f, true)]
        [TestCase(0.5f, false)]
        public void WithoutADistanceTargetWithinUsesTheDefaultDistance(float beyondDefault, bool strikes)
        {
            var tree = Tree(Sequence(Condition(TopDownBrain.TargetWithin), Action(TopDownBrain.Attack)));
            var enemyZ = LongSpawnZ + TopDownBrain.DefaultTargetDistance + beyondDefault - (LongRoomLength * 0.5f);
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, enemyZ)));
            Assert.That(game.DistanceToPlayer(game.Enemies[0]), Is.EqualTo(TopDownBrain.DefaultTargetDistance + beyondDefault).Within(1e-3f));

            Run(game, TopDownInput.None, 0.3f);

            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth - (strikes ? _strike : 0)));
        }

        // 体力 100 の敵をプレイヤーが一度だけ切り、残りの体力が割合を下回ったときだけ敵が振り返す。
        [TestCase(50, 0.6f, true)]
        [TestCase(50, 0.5f, false)]
        [TestCase(1, 1f, true)]
        public void HealthBelowComparesTheHealthLeftWithItsFraction(int playerDamage, float fraction, bool strikes)
        {
            var tree = Tree(Sequence(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, fraction)), Action(TopDownBrain.Attack)));

            var game = SwungAt(tree, playerDamage);

            Assert.That(game.Enemies[0].Health.Current, Is.EqualTo(100 - playerDamage));
            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth - (strikes ? _strike : 0)));
        }

        [TestCase(51, true)]
        [TestCase(50, false)]
        public void WithoutAFractionHealthBelowUsesTheDefaultFraction(int playerDamage, bool strikes)
        {
            Assert.That(TopDownBrain.DefaultHealthFraction, Is.EqualTo(0.5f), "the cases sit on both sides of half of 100");
            var tree = Tree(Sequence(Condition(TopDownBrain.HealthBelow), Action(TopDownBrain.Attack)));

            var game = SwungAt(tree, playerDamage);

            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth - (strikes ? _strike : 0)));
        }

        [Test]
        public void HealthBelowStaysFalseAtFullHealthEvenForTheWholeFraction()
        {
            var tree = Tree(Sequence(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, 1f)), Action(TopDownBrain.Attack)));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, -4f)));

            Run(game, TopDownInput.None, 0.5f);

            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth));
        }

        [Test]
        public void TheAttackActionStrikesOnceAndWaitsForItsCooldown()
        {
            var game = Started(Lone(Tree(Action(TopDownBrain.Attack)), LoneSpec(), new Vector2(0f, -4f)));
            var strikes = 0;
            game.EnemyAttacked += enemy => strikes++;

            Run(game, TopDownInput.None, 1f);

            Assert.That(strikes, Is.EqualTo(1), "the cooldown of 10 seconds holds the second swing");
            Assert.That(game.Player.Health.Current, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth - _strike));
        }

        [TestCase(0.8f)]
        [TestCase(0.25f)]
        public void LungeDashesTowardThePlayerForItsSpeedAndSeconds(float seconds)
        {
            var tree = Tree(Sequence(
                Action(TopDownBrain.Lunge, Arg(TopDownBrain.SpeedArg, 5f), Arg(TopDownBrain.SecondsArg, seconds)), BehaviorNodeSpec.Wait(100f)));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, 4f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1.5f);

            Assert.That(start - game.Enemies[0].Position.Z, Is.EqualTo(5f * seconds).Within(0.05f));
            Assert.That(game.Enemies[0].IsDashing, Is.False);
            Assert.That(game.Enemies[0].MoveSpeed, Is.Zero, "the enemy stops when the dash ends");
        }

        [Test]
        public void WithoutSecondsADashLastsTheDefaultSeconds()
        {
            var tree = Tree(Sequence(Action(TopDownBrain.Lunge, Arg(TopDownBrain.SpeedArg, 5f)), BehaviorNodeSpec.Wait(100f)));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, 4f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1.5f);

            Assert.That(start - game.Enemies[0].Position.Z, Is.EqualTo(5f * TopDownBrain.DefaultDashSeconds).Within(0.05f));
        }

        [TestCase(1.5f)]
        [TestCase(2.5f)]
        public void WithoutASpeedADashGoesTwiceTheKindsMoveSpeed(float moveSpeed)
        {
            var tree = Tree(Sequence(Action(TopDownBrain.Lunge, Arg(TopDownBrain.SecondsArg, 1f)), BehaviorNodeSpec.Wait(100f)));
            var game = Started(Lone(tree, LoneSpec(moveSpeed), new Vector2(0f, 4f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1.5f);

            Assert.That(start - game.Enemies[0].Position.Z, Is.EqualTo(moveSpeed * 2f).Within(0.05f));
        }

        [Test]
        public void RetreatDashesAwayFromThePlayer()
        {
            var tree = Tree(Sequence(
                Action(TopDownBrain.Retreat, Arg(TopDownBrain.SpeedArg, 3f), Arg(TopDownBrain.SecondsArg, 0.5f)), BehaviorNodeSpec.Wait(100f)));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, 4f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1f);

            Assert.That(game.Enemies[0].Position.Z - start, Is.EqualTo(1.5f).Within(0.05f));
        }

        // 刻み (0.1 秒) の間は向きと速さを変えないので、止まる距離を最大で 1 刻みの分 (速さ 2 で 0.2) だけ越えうる。
        [Test]
        public void ChaseClosesInUntilItsStopDistance()
        {
            var game = Started(Lone(Tree(Action(TopDownBrain.Chase, Arg(TopDownBrain.StopDistanceArg, 3f))), LoneSpec(2f), new Vector2(0f, 4f)));

            Run(game, TopDownInput.None, 10f);

            Assert.That(game.DistanceToPlayer(game.Enemies[0]), Is.InRange(2.75f, 3.01f));
            Assert.That(game.Enemies[0].MoveSpeed, Is.Zero);
        }

        [TestCase(2.5f)]
        [TestCase(5f)]
        public void WithoutAStopDistanceChaseStopsAtEightTenthsOfTheKindsReach(float range)
        {
            var kind = LoneSpec(2f, attack: new TopDownAttackSpec(range, 90f, 1, 0f, 1f));
            var game = Started(Lone(Tree(Action(TopDownBrain.Chase)), kind, new Vector2(0f, 4f)));

            Run(game, TopDownInput.None, 10f);

            Assert.That(game.DistanceToPlayer(game.Enemies[0]), Is.InRange((range * 0.8f) - 0.25f, (range * 0.8f) + 0.01f));
        }

        [Test]
        public void HoldKeepsTheEnemyWhereItStands()
        {
            var game = Started(Lone(Tree(Action(TopDownBrain.Hold)), LoneSpec(4f), new Vector2(2f, 4f)));
            var spawn = game.Enemies[0].Spawn;

            Run(game, TopDownInput.None, 1f);

            Assert.That(game.Enemies[0].Position.X, Is.EqualTo(spawn.X).Within(1e-4f));
            Assert.That(game.Enemies[0].Position.Z, Is.EqualTo(spawn.Z).Within(1e-4f));
            Assert.That(game.Enemies[0].MoveSpeed, Is.Zero);
        }

        [Test]
        public void ArgsReadFromTheBehaviorFileDriveTheEnemy()
        {
            var trees = TopDownContentJson.ParseTrees(
                "{ \"trees\": [ { \"id\": \"subject\", \"root\": { \"type\": \"Sequence\", \"children\": [ "
                + "{ \"type\": \"Action\", \"key\": \"lunge\", \"args\": { \"speed\": 4, \"seconds\": 0.75 } }, { \"type\": \"Wait\", \"seconds\": 100 } ] } } ] }",
                "behaviors.json");
            var game = Started(Lone(trees[0], LoneSpec(), new Vector2(0f, 4f)));
            var start = game.Enemies[0].Spawn.Z;

            Run(game, TopDownInput.None, 1.5f);

            Assert.That(start - game.Enemies[0].Position.Z, Is.EqualTo(3f).Within(0.05f), "4 per second for 0.75 seconds, as the file says");
        }

        [Test]
        public void CheckAcceptsTheEdgesOfEachArg()
        {
            Assert.DoesNotThrow(() => TopDownBrain.Check(Tree(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, 1f)))));
            Assert.DoesNotThrow(() => TopDownBrain.Check(Tree(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, 1e-4f)))));
            Assert.DoesNotThrow(() => TopDownBrain.Check(Tree(Condition(TopDownBrain.TargetWithin, Arg(TopDownBrain.DistanceArg, 1e-4f)))));
            Assert.DoesNotThrow(() => TopDownBrain.Check(Tree(BehaviorNodeSpec.Action(
                TopDownBrain.Lunge, Args(new KeyValuePair<string, BlackboardValue>(TopDownBrain.SecondsArg, BlackboardValue.FromInt(2)))))));
            Assert.DoesNotThrow(() => TopDownBrain.Check(Tree(Action(TopDownBrain.Chase))), "an arg left out is not a problem");
        }

        [Test]
        public void CheckRefusesValuesJustPastTheEdges()
        {
            AssertRefused(Tree(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, 0f))), TopDownBrain.FractionArg);
            AssertRefused(Tree(Condition(TopDownBrain.HealthBelow, Arg(TopDownBrain.FractionArg, 1.001f))), TopDownBrain.FractionArg);
            AssertRefused(Tree(Condition(TopDownBrain.TargetWithin, Arg(TopDownBrain.DistanceArg, 0f))), TopDownBrain.DistanceArg);
            AssertRefused(Tree(Action(TopDownBrain.Retreat, Arg(TopDownBrain.SpeedArg, -0.1f))), TopDownBrain.SpeedArg);
            AssertRefused(Tree(Action(TopDownBrain.Chase, Arg(TopDownBrain.StopDistanceArg, float.PositiveInfinity))), TopDownBrain.StopDistanceArg);
            AssertRefused(
                Tree(BehaviorNodeSpec.Condition(
                    TopDownBrain.TargetWithin, Args(new KeyValuePair<string, BlackboardValue>(TopDownBrain.DistanceArg, BlackboardValue.FromBool(true))))),
                TopDownBrain.DistanceArg);
            AssertRefused(Tree(Action(TopDownBrain.Attack, Arg(TopDownBrain.SpeedArg, 1f))), TopDownBrain.SpeedArg);
        }

        [Test]
        public void CheckLooksIntoEveryChildAndListsEveryProblem()
        {
            var tree = Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[] { BehaviorNodeSpec.Condition("seen", BehaviorArgs.Empty), BehaviorNodeSpec.Wait(0.5f) }),
                BehaviorNodeSpec.Invert(BehaviorNodeSpec.Action("fly", BehaviorArgs.Empty)),
            }));

            var message = Assert.Throws<ArgumentException>(() => TopDownBrain.Check(tree)).Message;

            Assert.That(message, Does.Contain("seen"));
            Assert.That(message, Does.Contain("fly"));
            Assert.That(message, Does.Contain(LoneKind), "the message names the tree");
            Assert.Throws<ArgumentNullException>(() => TopDownBrain.Check(null));
        }

        [Test]
        public void TheKeysTellConditionsFromActions()
        {
            Assert.That(TopDownBrain.IsCondition(TopDownBrain.TargetWithin), Is.True);
            Assert.That(TopDownBrain.IsCondition(TopDownBrain.Chase), Is.False);
            Assert.That(TopDownBrain.IsAction(TopDownBrain.Hold), Is.True);
            Assert.That(TopDownBrain.IsAction(TopDownBrain.AttackReady), Is.False);
            Assert.That(TopDownBrain.IsAction("Chase"), Is.False, "keys are matched case by case");
            Assert.That(TopDownBrain.IsAction(null), Is.False);
        }

        [Test]
        public void HandlersNeedAGameAndAnEnemy()
        {
            var game = Started(Lone(Tree(Action(TopDownBrain.Hold)), LoneSpec(), new Vector2(0f, 4f)));

            Assert.Throws<ArgumentNullException>(() => TopDownBrain.Handlers(null, game.Enemies[0]));
            Assert.Throws<ArgumentNullException>(() => TopDownBrain.Handlers(game, null));

            var handlers = TopDownBrain.Handlers(game, game.Enemies[0]);
            foreach (var key in TopDownBrain.ConditionKeys)
            {
                Assert.That(handlers.HasCondition(key), Is.True, key);
            }

            foreach (var key in TopDownBrain.ActionKeys)
            {
                Assert.That(handlers.HasAction(key), Is.True, key);
            }
        }

        [Test]
        public void ABehaviorFileWithAnUnknownKeyFallsBackToTheDefaultContent()
        {
            var problems = new List<string>();

            var content = Read(
                "{ \"trees\": [ { \"id\": \"grunt\", \"root\": { \"type\": \"Action\", \"key\": \"fly\" } }, { \"id\": \"stalker\", \"root\": { \"type\": \"Action\", \"key\": \"hold\" } } ] }",
                problems);

            Assert.That(content, Is.SameAs(TopDownContent.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("fly"));
        }

        [Test]
        public void ABehaviorFileWithATextArgFallsBackToTheDefaultContent()
        {
            var problems = new List<string>();

            var content = Read(
                "{ \"trees\": [ { \"id\": \"grunt\", \"root\": { \"type\": \"Condition\", \"key\": \"targetWithin\", \"args\": { \"distance\": \"far\" } } }, "
                + "{ \"id\": \"stalker\", \"root\": { \"type\": \"Action\", \"key\": \"hold\" } } ] }",
                problems);

            Assert.That(content, Is.SameAs(TopDownContent.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain(TopDownBrain.DistanceArg));
        }

        [TestCase("{ \"trees\": [")]
        [TestCase("[]")]
        [TestCase("{ \"trees\": [ { \"id\": \"grunt\" } ] }")]
        [TestCase("{ \"trees\": [ { \"id\": \"grunt\", \"root\": { \"type\": \"Fly\" } } ] }")]
        public void ABehaviorFileThatDoesNotReadFallsBackToTheDefaultTrees(string json)
        {
            var problems = new List<string>();

            var content = Read(json, problems);

            Assert.That(content.Behaviors, Is.EqualTo(TopDownBrain.DefaultTrees));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("behaviors.json"));
        }

        private static TopDownGame SwungAt(BehaviorTreeSpec tree, int playerDamage)
        {
            var spec = new TopDownSpec(attack: new TopDownAttackSpec(1.8f, 120f, playerDamage, 0f, 0.4f));
            var game = Started(Lone(tree, LoneSpec(), new Vector2(0f, -10.5f), spec));

            game.Step(Swing, 1f / 60f);
            Run(game, TopDownInput.None, 0.3f);
            return game;
        }

        private static TopDownContent Read(string behaviors, List<string> problems)
        {
            return TopDownContentJson.Read(
                new TopDownSource("{}", "tuning.json"),
                new TopDownSource("{}", "stamina.json"),
                new TopDownSource("{}", "enemies.json"),
                new TopDownSource(behaviors, "behaviors.json"),
                new TopDownSource("{}", "rooms.json"),
                problems);
        }

        private static void AssertRefused(BehaviorTreeSpec tree, string arg)
        {
            var message = Assert.Throws<ArgumentException>(() => TopDownBrain.Check(tree)).Message;
            Assert.That(message, Does.Contain(arg));
        }

        private static BehaviorNodeSpec Condition(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Condition(key, Args(args));
        }

        private static BehaviorNodeSpec Action(string key, params KeyValuePair<string, BlackboardValue>[] args)
        {
            return BehaviorNodeSpec.Action(key, Args(args));
        }

        private static BehaviorNodeSpec Sequence(params BehaviorNodeSpec[] children)
        {
            return BehaviorNodeSpec.Sequence(children);
        }
    }
}
