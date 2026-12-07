using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JsonTests
    {
        [Test]
        public void AnEmptyTuningFileGivesTheDefaults()
        {
            var spec = SpecJson.Parse("{}", "tuning.json");

            Assert.That(spec.MoveSpeed, Is.EqualTo(Spec.DefaultMoveSpeed));
            Assert.That(spec.DodgeDistance, Is.EqualTo(Spec.DefaultDodgeDistance));
            Assert.That(spec.Attack, Is.SameAs(Spec.DefaultAttack));
            Assert.That(spec.CameraOffset, Is.EqualTo(Spec.DefaultCameraOffset));
        }

        [Test]
        public void TheTuningFileOverridesWhatItWrites()
        {
            var spec = SpecJson.Parse(
                "{ \"moveSpeed\": 8, \"dodgeInvulnerable\": false, \"attack\": { \"damage\": 50, \"statusEffect\": { \"kindId\": \"burn\", \"durationSeconds\": 2, \"tickSeconds\": 0.5, \"damagePerTick\": 4 } }, \"cameraOffset\": [0, 20, -5], \"scorePerRoom\": 3 }",
                "tuning.json");

            Assert.That(spec.MoveSpeed, Is.EqualTo(8f));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(3));
            Assert.That(spec.DodgeInvulnerable, Is.False);
            Assert.That(spec.Attack.Damage, Is.EqualTo(50));
            Assert.That(spec.Attack.Range, Is.EqualTo(Spec.DefaultAttackRange), "an attack item not written keeps its default");
            Assert.That(spec.Attack.StatusEffect.KindId, Is.EqualTo("burn"));
            Assert.That(spec.Attack.StatusEffect.DamagePerTick, Is.EqualTo(4));
            Assert.That(spec.CameraOffset, Is.EqualTo(new Vector3(0f, 20f, -5f)));
        }

        [TestCase("{ \"speed\": 1 }", "speed")]
        [TestCase("{ \"moveSpeed\": -1 }", "moveSpeed")]
        [TestCase("{ \"attack\": { \"cooldownSeconds\": 0 } }", "attack.cooldownSeconds")]
        [TestCase("{ \"attack\": { \"statusEffect\": { \"kindId\": \"burn\", \"durationSeconds\": 0, \"tickSeconds\": 1 } } }", "attack.statusEffect.durationSeconds")]
        [TestCase("{ \"cameraOffset\": [0, -1, 0] }", "cameraOffset")]
        [TestCase("{ \"dodgeRechargeSeconds\": 0 }", "dodgeRechargeSeconds")]
        [TestCase("{ \"scorePerRoom\": 0 }", "scorePerRoom")]
        public void TheTuningFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, "tuning.json"));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("tuning.json"));
        }

        [Test]
        public void TheEnemyFileListsKindsByIdAndFallsBackToTheDefaultKinds()
        {
            var catalog = EnemyJson.Parse(
                "{ \"enemies\": [ { \"id\": \"brute\", \"maxHealth\": 200, \"attack\": { \"damage\": 30 } }, { \"id\": \"imp\", \"behaviorId\": \"grunt\", \"visualId\": \"enemy.imp\" } ] }",
                "enemies.json");

            Assert.That(catalog.Kinds, Has.Count.EqualTo(2));
            var brute = catalog.Find("brute");
            Assert.That(brute.MaxHealth, Is.EqualTo(200));
            Assert.That(brute.BehaviorId, Is.EqualTo("brute"), "without a behaviorId the kind uses the tree of its own id");
            Assert.That(brute.Attack.Damage, Is.EqualTo(30));
            Assert.That(brute.Attack.WindupSeconds, Is.EqualTo(EnemySpec.DefaultAttackWindupSeconds));
            Assert.That(catalog.Find("imp").BehaviorId, Is.EqualTo("grunt"));
            Assert.That(catalog.Find("imp").VisualId, Is.EqualTo("enemy.imp"));
            Assert.That(catalog.Contains("ghost"), Is.False);

            Assert.That(EnemyJson.Parse("{}", "enemies.json"), Is.SameAs(EnemyCatalog.Default));
            Assert.That(EnemyJson.Parse("{ \"enemies\": [] }", "enemies.json").Kinds, Is.Empty);
        }

        [TestCase("{ \"enemies\": [ { \"maxHealth\": 3 } ] }", "enemies[0].id")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\" }, { \"id\": \"a\" } ] }", "enemies[1].id")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"radius\": 1, \"height\": 1 } ] }", "enemies[0].height")]
        [TestCase("{ \"enemies\": [ { \"id\": \"a\", \"attack\": { \"arcDegrees\": 400 } } ] }", "enemies[0].attack.arcDegrees")]
        public void TheEnemyFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse(json, "enemies.json"));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void TheRoomFileListsRoomsInOrder()
        {
            var layout = LayoutJson.Parse(
                "{ \"playerSpawn\": [1, -2], \"doorWidth\": 3, \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [2, 1] } ] }, { \"id\": \"b\", \"width\": 12, \"length\": 6 } ] }",
                "rooms.json");

            Assert.That(layout.Rooms, Has.Count.EqualTo(2));
            Assert.That(layout.Rooms[0].Id, Is.EqualTo("a"));
            Assert.That(layout.Rooms[0].Enemies[0].Kind, Is.EqualTo("grunt"));
            Assert.That(layout.Rooms[0].Enemies[0].Position, Is.EqualTo(new Vector2(2f, 1f)));
            Assert.That(layout.Rooms[1].Enemies, Is.Empty);
            Assert.That(layout.PlayerSpawn, Is.EqualTo(new Vector2(1f, -2f)));
            Assert.That(layout.DoorWidth, Is.EqualTo(3f));
            Assert.That(layout.RoomStart(1), Is.EqualTo(8f));
            Assert.That(LayoutJson.Parse("{}", "rooms.json").Rooms, Has.Count.EqualTo(LayoutSpec.DefaultRooms.Count));
        }

        [TestCase("{ \"rooms\": [ { \"width\": 10, \"length\": 8 } ] }", "rooms[0].id")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"length\": 8 } ] }", "rooms[0].width")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [9, 0] } ] } ] }", "rooms[0].enemies")]
        [TestCase("{ \"rooms\": [ { \"id\": \"a\", \"width\": 10, \"length\": 8, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [1, 2, 3] } ] } ] }", "rooms[0].enemies[0].position")]
        [TestCase("{ \"rooms\": [] }", "rooms")]
        [TestCase("{ \"doorWidth\": 30 }", "doorWidth")]
        [TestCase("{ \"playerSpawn\": [0, 50] }", "playerSpawn")]
        public void TheRoomFileNamesTheItemItRefuses(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => LayoutJson.Parse(json, "rooms.json"));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void TheBrainRefusesUnknownKeysArgsAndValues()
        {
            Assert.DoesNotThrow(() =>
            {
                foreach (var tree in Brain.DefaultTrees)
                {
                    Brain.Check(tree);
                }
            });

            var unknown = new BehaviorTreeSpec("bad", BehaviorNodeSpec.Action("fly"));
            Assert.That(Assert.Throws<System.ArgumentException>(() => Brain.Check(unknown)).Message, Does.Contain("fly"));

            var wrongArg = new BehaviorTreeSpec("bad", BehaviorNodeSpec.Action(Brain.Chase, Args("range", BlackboardValue.FromFloat(2f))));
            Assert.That(Assert.Throws<System.ArgumentException>(() => Brain.Check(wrongArg)).Message, Does.Contain("range"));

            var text = new BehaviorTreeSpec("bad", BehaviorNodeSpec.Condition(Brain.TargetWithin, Args(Brain.DistanceArg, BlackboardValue.FromText("far"))));
            Assert.Throws<System.ArgumentException>(() => Brain.Check(text));

            var fraction = new BehaviorTreeSpec("bad", BehaviorNodeSpec.Condition(Brain.HealthBelow, Args(Brain.FractionArg, BlackboardValue.FromFloat(1.5f))));
            Assert.Throws<System.ArgumentException>(() => Brain.Check(fraction));

            var negative = new BehaviorTreeSpec("bad", BehaviorNodeSpec.Action(Brain.Lunge, Args(Brain.SecondsArg, BlackboardValue.FromInt(-1))));
            Assert.Throws<System.ArgumentException>(() => Brain.Check(negative));
        }

        [Test]
        public void TheContentRefusesReferencesThatDoNotMeet()
        {
            var noTree = new EnemyCatalog(new[] { new EnemySpec("ghost") });
            Assert.Throws<System.ArgumentException>(() => new Content(
                Spec.Default, Uses.DefaultStamina, noTree, Brain.DefaultTrees, new LayoutSpec(new[] { TestContent.Room("a") })));

            Assert.Throws<System.ArgumentException>(() => new Content(
                Spec.Default,
                Uses.DefaultStamina,
                EnemyCatalog.Default,
                Brain.DefaultTrees,
                new LayoutSpec(new[] { TestContent.Room("a", TestContent.At("ghost", 0f, 0f)) })));

            Assert.Throws<System.ArgumentException>(() => new Content(
                Spec.Default, StaminaSpec.Default, EnemyCatalog.Default, Brain.DefaultTrees, LayoutSpec.Default));

            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Content(
                new Spec(playerRadius: 1.5f, playerHeight: 3f), Uses.DefaultStamina, EnemyCatalog.Default, Brain.DefaultTrees, LayoutSpec.Default));
        }

        [Test]
        public void TheContentRefusesBodiesThatWouldStartInAWall()
        {
            var inside = new LayoutSpec(new[] { TestContent.Room("a", TestContent.At(EnemyCatalog.GruntId, 6.29f, 0f)) }, new Vector2(0f, -6.34f));
            Assert.DoesNotThrow(() => new Content(Spec.Default, Uses.DefaultStamina, EnemyCatalog.Default, Brain.DefaultTrees, inside));

            var enemy = Assert.Throws<System.ArgumentOutOfRangeException>(() => new Content(
                Spec.Default,
                Uses.DefaultStamina,
                EnemyCatalog.Default,
                Brain.DefaultTrees,
                new LayoutSpec(new[] { TestContent.Room("a"), TestContent.Room("b", TestContent.At(EnemyCatalog.StalkerId, 0f, -6.45f)) })));
            Assert.That(enemy.Message, Does.Contain("'b'").And.Contain("'stalker'"));

            var player = Assert.Throws<System.ArgumentOutOfRangeException>(() => new Content(
                Spec.Default, Uses.DefaultStamina, EnemyCatalog.Default, Brain.DefaultTrees, new LayoutSpec(new[] { TestContent.Room("a") }, new Vector2(6.4f, 0f))));
            Assert.That(player.Message, Does.Contain("playerSpawn"));
        }

        [Test]
        public void AnEnemyAgainstAWallInTheRoomFileIsReportedAndEverythingFallsBack()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning.json"),
                new ContentSource("{}", "stamina.json"),
                new ContentSource("{}", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource(
                    "{ \"rooms\": [ { \"id\": \"entry\", \"width\": 14, \"length\": 14, \"enemies\": [ { \"kind\": \"grunt\", \"position\": [6.8, 0] } ] } ] }",
                    "rooms.json"),
                problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[TopDown] ").And.Contain("'entry'").And.Contain("'grunt'"));
        }

        [Test]
        public void ReadingFallsBackFileByFileAndSaysWhy()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{ \"moveSpeed\": 9 }", "tuning.json"),
                new ContentSource(null, "stamina.json"),
                new ContentSource("{ \"enemies\": \"none\" }", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource("{}", "rooms.json"),
                problems);

            Assert.That(content.Spec.MoveSpeed, Is.EqualTo(9f), "a good file is used even when another is not");
            Assert.That(content.Stamina, Is.SameAs(Uses.DefaultStamina));
            Assert.That(content.Enemies, Is.SameAs(EnemyCatalog.Default));
            Assert.That(content.Behaviors, Is.EqualTo(Brain.DefaultTrees), "a file with no trees falls back to the default trees");
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[TopDown] no 'stamina.json' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith("[TopDown] ").And.Contain("enemies.json").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void ReadingFallsBackToEveryDefaultWhenTheFilesDoNotFitTogether()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{}", "tuning.json"),
                new ContentSource("{}", "stamina.json"),
                new ContentSource("{ \"enemies\": [ { \"id\": \"orphan\" } ] }", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource("{}", "rooms.json"),
                problems);

            Assert.That(content, Is.SameAs(Content.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.Contain("orphan"));
        }

        private static BehaviorArgs Args(string key, BlackboardValue value)
        {
            return new BehaviorArgs(new[] { new KeyValuePair<string, BlackboardValue>(key, value) });
        }
    }
}
