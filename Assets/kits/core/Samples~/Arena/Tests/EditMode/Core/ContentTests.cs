using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ContentTests
    {
        private const string _equipped =
            "[ { \"slotId\": \"frame\", \"itemId\": \"" + Armory.NimbleFrameId + "\" }, { \"slotId\": \"gun\", \"itemId\": \"" + Armory.NeedleGunId + "\" } ]";

        private const string _chipId = "3c9a8e51-2b7d-4f06-a1e4-7d5b0c2f9a61";

        // 撃つ枠 gun と、どのステータスでも変えられる枠 chip だけの表。chip は parts.json に書き足しただけで、コードは chip を知らない。
        private const string _chipParts =
            "{ \"slots\": [ { \"id\": \"gun\" }, { \"id\": \"chip\", \"nameKey\": \"arena.slot.chip\" } ], \"fireSlots\": [\"gun\"], \"items\": [ "
            + "{ \"id\": \"" + Armory.NeedleGunId + "\", \"slots\": [\"gun\"], \"shot\": { \"kind\": \"straight\" } }, "
            + "{ \"id\": \"" + _chipId + "\", \"nameKey\": \"arena.part.chip.boost\", \"slots\": [\"chip\"], \"modifiers\": [ "
            + "{ \"statId\": \"maxHealth\", \"kind\": \"Flat\", \"value\": 150 }, "
            + "{ \"statId\": \"walkSpeed\", \"kind\": \"PercentAdd\", \"value\": 0.25 }, "
            + "{ \"statId\": \"downResistance\", \"kind\": \"Multiply\", \"value\": 2 } ] } ] }";

        private const string _chipRobots =
            "{ \"robots\": [ "
            + "{ \"id\": \"robot.chipped\", \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": \"" + Armory.NeedleGunId + "\" }, { \"slotId\": \"chip\", \"itemId\": \"" + _chipId + "\" } ] }, "
            + "{ \"id\": \"robot.plain\", \"equipped\": [ { \"slotId\": \"gun\", \"itemId\": \"" + Armory.NeedleGunId + "\" } ] } ] }";

        private const string _holdTrees =
            "{ \"trees\": [ { \"id\": \"brawler\", \"root\": { \"type\": \"Action\", \"key\": \"hold\" } } ] }";

        private static readonly Vector2[] _spawns = { new Vector2(0f, -5f), new Vector2(0f, 5f) };

        [Test]
        public void TheDefaultContentHoldsEveryRobotAndStage()
        {
            var content = Content.Default;

            Assert.That(content.Stages, Is.EqualTo(StageSpec.Defaults));
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True);
            Assert.That(content.HasStage("stage.none"), Is.False);
            Assert.That(content.HasStage(null), Is.False);
            Assert.That(content.FindStage(StageSpec.OpenId).Obstacles, Is.Empty);
            Assert.That(content.BuildOf(RobotCatalog.BastionId).MaxHealth, Is.EqualTo(800));
            Assert.That(content.Armory, Is.SameAs(Armory.Default));
            Assert.Throws<ArgumentOutOfRangeException>(() => content.FindStage("stage.none"));
            Assert.Throws<ArgumentOutOfRangeException>(() => content.BuildOf("robot.none"));
            Assert.Throws<ArgumentNullException>(() => content.BuildOf(null));
        }

        [Test]
        public void ASlotAndAPartAddedToTheDataModifyTheStatsOfTheRobotWearingIt()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"),
                new ContentSource(_chipParts, "parts"),
                new ContentSource(_chipRobots, "robots"),
                new ContentSource("{}", "stages"),
                new ContentSource(_holdTrees, "behaviors"),
                problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Armory.HasSlot("chip"), Is.True);
            var chipped = content.BuildOf("robot.chipped");
            var plain = content.BuildOf("robot.plain");
            Assert.That(plain.MaxHealth, Is.EqualTo((int)ArenaStats.DefaultMaxHealth));
            Assert.That(chipped.MaxHealth, Is.EqualTo((int)ArenaStats.DefaultMaxHealth + 150));
            Assert.That(chipped.Value(ArenaStats.WalkSpeed), Is.EqualTo(ArenaStats.DefaultWalkSpeed * 1.25f).Within(1e-4f));
            Assert.That(chipped.DownResistance, Is.EqualTo(ArenaStats.DefaultDownResistance * 2f).Within(1e-4f));
            Assert.That(chipped.ItemIn("chip"), Is.EqualTo(_chipId));
            Assert.That(chipped.FireSlotCount, Is.EqualTo(1));

            var game = new Game(content, "robot.chipped", "robot.plain", StageSpec.OpenId);
            Assert.That(game.RobotOf(DuelSeats.FirstId).Health.Max, Is.EqualTo((int)ArenaStats.DefaultMaxHealth + 150), "the robot in the match wears the chip");
            Assert.That(game.RobotOf(DuelSeats.FirstId).Sheet.Value(ArenaStats.WalkSpeed), Is.EqualTo(ArenaStats.DefaultWalkSpeed * 1.25f).Within(1e-4f));
            Assert.That(game.RobotOf(DuelSeats.SecondId).Health.Max, Is.EqualTo((int)ArenaStats.DefaultMaxHealth));
        }

        [Test]
        public void APartChangingAStatTheBaseStatsLackIsRefused()
        {
            var parts = _chipParts.Replace("\"statId\": \"walkSpeed\"", "\"statId\": \"luck\"");
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"),
                new ContentSource(parts, "parts"),
                new ContentSource(_chipRobots, "robots"),
                new ContentSource("{}", "stages"),
                new ContentSource(_holdTrees, "behaviors"),
                problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("luck"));
        }

        [Test]
        public void ASpawnInsideAnObstacleOrAgainstAWallIsRefused()
        {
            var blocked = new StageSpec("a", null, 20f, 20f, _spawns, new[] { new StageBox(new Vector3(0f, 1f, 5f), new Vector3(2f, 2f, 2f)) });
            var tight = new StageSpec("a", null, 20f, 20f, new[] { new Vector2(9.75f, 0f), new Vector2(0f, 5f) });
            var overhead = new StageSpec("a", null, 20f, 20f, _spawns, new[] { new StageBox(new Vector3(0f, 6f, 5f), new Vector3(2f, 2f, 2f)) });

            Assert.Throws<ArgumentException>(() => With(blocked));
            Assert.Throws<ArgumentException>(() => With(tight));
            Assert.DoesNotThrow(() => With(overhead), "a box above the robot's height leaves the spawn free");
        }

        [Test]
        public void SpawnsCloserThanTheRobotWidthAreRefusedForEveryPair()
        {
            var touching = new StageSpec("a", null, 20f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f), new Vector2(0.9f, 5f) });
            var apart = new StageSpec("a", null, 20f, 20f, new[] { new Vector2(0f, -5f), new Vector2(0f, 5f), new Vector2(1f, -5f), new Vector2(1f, 5f) });

            Assert.That(Assert.Throws<ArgumentException>(() => With(touching)).Message, Does.Contain("spawns 1 and 2"));
            Assert.DoesNotThrow(() => With(apart));
        }

        [Test]
        public void ContentThatCannotHoldAMatchIsRefused()
        {
            var stage = new StageSpec("a", null, 20f, 20f, _spawns);
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, new RobotCatalog(Array.Empty<RobotSpec>()), new[] { stage }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, Array.Empty<StageSpec>()));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage, stage }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new StageSpec[] { null }));
            var noParts = new Armory(
                Array.Empty<ItemSpec>(), new EquipmentSpec(Armory.DefaultSourcePrefix, Armory.Default.Slots, Array.Empty<EquipmentItemSpec>()), Armory.DefaultFireSlots);
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, noParts, RobotCatalog.Default, new[] { stage }), "the robots wear parts the table lacks");
            Assert.Throws<ArgumentNullException>(() => new Content(Spec.Default, null, RobotCatalog.Default, new[] { stage }));
            Assert.Throws<ArgumentNullException>(() => new Content(null, Armory.Default, RobotCatalog.Default, new[] { stage }));
            Assert.Throws<ArgumentNullException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, null));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackToItsDefaultsAndSaysWhy()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"),
                new ContentSource("{}", "parts"),
                new ContentSource(null, "robots"),
                new ContentSource("{ \"stages\": [] }", "stages"),
                new ContentSource("{ \"trees\": 1 }", "behaviors"),
                problems);

            Assert.That(content.Stages, Is.SameAs(StageSpec.Defaults));
            Assert.That(content.Robots, Is.SameAs(RobotCatalog.Default));
            Assert.That(content.Behaviors, Is.SameAs(LockOnBrain.DefaultTrees));
            Assert.That(problems, Has.Count.EqualTo(3));
            Assert.That(problems[0], Is.EqualTo("[Arena] no 'robots' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith(Log.Tag).And.Contain("stages").And.EndWith("; using the built-in defaults"));
            Assert.That(problems[2], Does.StartWith(Log.Tag).And.Contain("behaviors").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void AnEmptyBehaviorsFileIsTheDefaultTrees()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"), new ContentSource("{}", "parts"), new ContentSource("{}", "robots"), new ContentSource("{}", "stages"), new ContentSource("{}", "behaviors"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Behaviors, Is.SameAs(LockOnBrain.DefaultTrees));
            Assert.That(content.BehaviorOf(RobotCatalog.BastionId).Id, Is.EqualTo(LockOnBrain.BrawlerId));
            Assert.That(content.BehaviorOf(RobotCatalog.SwiftId).Id, Is.EqualTo(LockOnBrain.SkirmisherId));
        }

        [Test]
        public void EachRobotUsesTheTreeItsBehaviorIdNames()
        {
            var robots = "{ \"robots\": [ { \"id\": \"robot.a\", \"equipped\": " + _equipped + ", \"behaviorId\": \"skirmisher\" }, "
                + "{ \"id\": \"robot.b\", \"equipped\": " + _equipped + " } ] }";
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"), new ContentSource("{}", "parts"), new ContentSource(robots, "robots"), new ContentSource("{}", "stages"), new ContentSource("{}", "behaviors"), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.BehaviorOf("robot.a").Id, Is.EqualTo(LockOnBrain.SkirmisherId));
            Assert.That(content.BehaviorOf("robot.b").Id, Is.EqualTo(LockOnBrain.DefaultTreeId), "a robot without behaviorId uses the default tree");
            Assert.Throws<ArgumentOutOfRangeException>(() => content.BehaviorOf("robot.none"));
        }

        [Test]
        public void ARobotWhoseTreeIsMissingFallsBackToTheDefaultsForAll()
        {
            var robots = "{ \"robots\": [ { \"id\": \"robot.a\", \"equipped\": " + _equipped + ", \"behaviorId\": \"sniper\" } ] }";
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"), new ContentSource("{}", "parts"), new ContentSource(robots, "robots"), new ContentSource("{}", "stages"), new ContentSource("{}", "behaviors"), problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("robot 'robot.a'").And.Contain("'sniper'"));
        }

        [Test]
        public void ATreeTheRobotsCannotRunFallsBackToTheDefaultsForAll()
        {
            var behaviors = "{ \"trees\": [ { \"id\": \"brawler\", \"root\": { \"type\": \"Action\", \"key\": \"fly\" } }, "
                + "{ \"id\": \"skirmisher\", \"root\": { \"type\": \"Action\", \"key\": \"hold\" } } ] }";
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning"), new ContentSource("{}", "parts"), new ContentSource("{}", "robots"), new ContentSource("{}", "stages"), new ContentSource(behaviors, "behaviors"), problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("unknown action 'fly'"));
        }

        [Test]
        public void TreesThatCannotBeTiedToTheRobotsAreRefused()
        {
            var stage = new StageSpec("a", null, 20f, 20f, _spawns);
            var hold = BehaviorNodeSpec.Action(LockOnBrain.Hold);
            var brawler = new BehaviorTreeSpec(LockOnBrain.BrawlerId, hold);
            var skirmisher = new BehaviorTreeSpec(LockOnBrain.SkirmisherId, hold);

            Assert.Throws<ArgumentNullException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage }, null));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage }, new BehaviorTreeSpec[] { null }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage }, new[] { brawler }));
            Assert.Throws<ArgumentException>(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage }, new[] { brawler, brawler, skirmisher }));
            Assert.DoesNotThrow(() => new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage }, new[] { brawler, skirmisher }));
        }

        [Test]
        public void FilesThatDoNotFitTogetherFallBackToTheDefaultsForAll()
        {
            var problems = new List<string>();
            var stages = "{ \"stages\": [ { \"id\": \"a\", \"width\": 20, \"depth\": 20, \"spawns\": [[0, -5], [0, 5]] } ] }";

            // 半径 6 の機体は、壁から 5 しか離れていない出る位置に収まらない。
            var content = ContentJson.Read(
                new ContentSource("{ \"robotRadius\": 6, \"robotHeight\": 12 }", "tuning"),
                new ContentSource("{}", "parts"),
                new ContentSource("{}", "robots"),
                new ContentSource(stages, "stages"),
                new ContentSource("{}", "behaviors"),
                problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag).And.Contain("stage 'a'"));
            Assert.Throws<ArgumentNullException>(() => ContentJson.Read(default, default, default, default, default, null));
        }

        private static Content With(StageSpec stage)
        {
            return new Content(Spec.Default, Armory.Default, RobotCatalog.Default, new[] { stage });
        }
    }
}
