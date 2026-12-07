using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class ContentTests
    {
        [Test]
        public void TheDefaultContentHoldsTogether()
        {
            var content = Content.Default;

            Assert.That(content.Map, Is.SameAs(MapSpec.Default));
            foreach (var kind in content.Enemies.Kinds)
            {
                Assert.That(content.BehaviorOf(kind).Id, Is.EqualTo(kind.BehaviorId));
            }
        }

        [Test]
        public void APickupOfAnUnknownAbilityIsRefused()
        {
            var room = TestContent.Arena("a", pickups: new[] { new PickupSpec("orb", "fly", new Spot(3, 1)) });
            var map = TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, room, TestContent.ClosedGoal());

            var e = Assert.Throws<ArgumentException>(() => TestContent.With(map));

            Assert.That(e.Message, Does.Contain("'fly'"));
        }

        [Test]
        public void AnEnemyOfAnUnknownKindIsRefused()
        {
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec("ghost", new Spot(3, 1)) });
            var map = TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, room, TestContent.ClosedGoal());

            var e = Assert.Throws<ArgumentException>(() => TestContent.With(map));

            Assert.That(e.Message, Does.Contain("'ghost'"));
        }

        [Test]
        public void AKindWithoutItsBehaviorIsRefused()
        {
            var enemies = new EnemyCatalog(new[] { new EnemySpec("ghost") });

            var e = Assert.Throws<ArgumentException>(() => TestContent.With(MapSpec.Default, enemies: enemies));

            Assert.That(e.Message, Does.Contain("behavior tree 'ghost'"));
        }

        [Test]
        public void AnExitNarrowerThanThePlayerIsRefused()
        {
            var a = new RoomSpec(
                "a",
                TestContent.Of("#####", "#....", "#...#", "#####"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 2, 1, "b", "west") });
            var b = new RoomSpec(
                "b",
                TestContent.Of("#####", "....#", "#...#", "#####"),
                exits: new[] { new ExitSpec("west", ExitSide.Left, 2, 1, "a", "east") });
            var map = TestContent.Map("a", new Spot(1, 1), "b", a, b);

            var e = Assert.Throws<ArgumentException>(() => TestContent.With(map));

            Assert.That(e.Message, Does.Contain("narrower than the player"));
        }

        [Test]
        public void ATreeWithAnUnknownKeyIsRefused()
        {
            var trees = new[] { new BehaviorTreeSpec(EnemyCatalog.WalkerId, BehaviorNodeSpec.Action("fly")) };
            var enemies = new EnemyCatalog(new[] { new EnemySpec(EnemyCatalog.WalkerId) });

            var e = Assert.Throws<ArgumentException>(() => _ = new Content(Spec.Default, AbilityCatalog.Default, enemies, trees, TestContent.Map(
                "a", new Spot(2, 1), TestContent.GoalId, TestContent.Arena("a"), TestContent.ClosedGoal())));

            Assert.That(e.Message, Does.Contain("unknown action 'fly'"));
        }

        [Test]
        public void AFileThatCannotBeReadFallsBackAloneAndIsReported()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource("{ \"runSpeed\": -1 }", "tuning.json"),
                new ContentSource(null, "abilities.json"),
                new ContentSource("{ \"enemies\": [] }", "enemies.json"),
                new ContentSource("{}", "behaviors.json"),
                new ContentSource("{}", "rooms.json"),
                problems);

            Assert.That(content.Spec.RunSpeed, Is.EqualTo(Spec.DefaultRunSpeed));
            Assert.That(content.Abilities, Is.SameAs(AbilityCatalog.Default));
            Assert.That(problems, Has.Count.EqualTo(3));
            Assert.That(problems[0], Does.StartWith("[Platformer] ").And.Contain("runSpeed").And.EndWith("; using the built-in defaults"));
            Assert.That(problems[1], Is.EqualTo("[Platformer] no 'abilities.json' was found; using the built-in defaults"));

            // 敵の種類が無いので、既定のマップが置く敵の種類が合わず、内容ごと既定値に戻る。
            Assert.That(problems[2], Does.StartWith("[Platformer] the JSON files do not fit together ("));
            Assert.That(content, Is.SameAs(Content.Default));
        }

        [Test]
        public void EmptyTreesReadAsTheDefaultTrees()
        {
            Assert.That(BehaviorTreeJson.ParseOr("{ \"trees\": [] }", "behaviors.json", Brain.DefaultTrees), Is.SameAs(Brain.DefaultTrees));
        }

        [Test]
        public void AbilitiesAreReadAndFoundById()
        {
            var catalog = AbilityJson.Parse("{ \"abilities\": [{ \"id\": \"glide\", \"nameKey\": \"ability.glide\", \"visualId\": \"fx.glide\" }] }", "abilities.json");

            Assert.That(catalog.Abilities, Has.Count.EqualTo(1));
            Assert.That(catalog.Find("glide").NameKey, Is.EqualTo("ability.glide"));
            Assert.That(catalog.Find("glide").VisualId, Is.EqualTo("fx.glide"));
            Assert.That(catalog.Contains("dash"), Is.False);
            Assert.That(AbilityJson.Parse("{}", "abilities.json"), Is.SameAs(AbilityCatalog.Default));
        }

        [Test]
        public void ARepeatedAbilityIdIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => AbilityJson.Parse("{ \"abilities\": [{ \"id\": \"dash\" }, { \"id\": \"dash\" }] }", "abilities.json"));

            Assert.That(e.Item, Is.EqualTo("abilities[1].id"));
            Assert.That(e.Message, Does.Contain("id 'dash' is used by more than one ability"));
        }

        [Test]
        public void ARepeatedEnemyIdIsRefused()
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [{ \"id\": \"bat\" }, { \"id\": \"bat\" }] }", "enemies.json"));

            Assert.That(e.Item, Is.EqualTo("enemies[1].id"));
            Assert.That(e.Message, Does.Contain("id 'bat' is used by more than one enemy kind"));
        }

        [Test]
        public void EmptyListsReadAsNoAbilitiesAndNoEnemies()
        {
            Assert.That(AbilityJson.Parse("{ \"abilities\": [] }", "abilities.json").Abilities, Is.Empty);
            Assert.That(EnemyJson.Parse("{ \"enemies\": [] }", "enemies.json").Kinds, Is.Empty);
            Assert.That(EnemyJson.Parse("{}", "enemies.json"), Is.SameAs(EnemyCatalog.Default));
        }

        [Test]
        public void AnUnknownAbilityIsNotFoundButAnUnknownEnemyKindIsRefused()
        {
            Assert.That(AbilityCatalog.Default.Find("fly"), Is.Null);
            Assert.That(AbilityCatalog.Default.Find(null), Is.Null);
            Assert.That(AbilityCatalog.Default.Contains(null), Is.False);
            Assert.That(EnemyCatalog.Default.Contains(null), Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => EnemyCatalog.Default.Find("ghost"));
            Assert.Throws<ArgumentNullException>(() => EnemyCatalog.Default.Find(null));
        }

        [Test]
        public void TheCatalogsKeepTheirOrderAndRefuseRepeatsAndNull()
        {
            var kinds = new EnemyCatalog(new[] { new EnemySpec("b"), new EnemySpec("a") });
            Assert.That(kinds.Kinds[0].Id, Is.EqualTo("b"));
            Assert.That(kinds.Kinds[1].Id, Is.EqualTo("a"));

            Assert.Throws<ArgumentNullException>(() => _ = new AbilityCatalog(null));
            Assert.Throws<ArgumentNullException>(() => _ = new EnemyCatalog(null));
            Assert.Throws<ArgumentException>(() => _ = new AbilityCatalog(new[] { new AbilitySpec("dash"), new AbilitySpec("dash") }));
            Assert.Throws<ArgumentException>(() => _ = new EnemyCatalog(new[] { new EnemySpec("bat"), null }));
        }

        [Test]
        public void EnemiesAreReadWithTheirDefaults()
        {
            var catalog = EnemyJson.Parse("{ \"enemies\": [{ \"id\": \"bat\", \"maxHealth\": 4, \"shotDamage\": 2 }] }", "enemies.json");

            var bat = catalog.Find("bat");
            Assert.That(bat.BehaviorId, Is.EqualTo("bat"));
            Assert.That(bat.MaxHealth, Is.EqualTo(4));
            Assert.That(bat.ShotDamage, Is.EqualTo(2));
            Assert.That(bat.Width, Is.EqualTo(EnemySpec.DefaultWidth));
            Assert.That(bat.ContactDamage, Is.EqualTo(EnemySpec.DefaultContactDamage));
        }

        [Test]
        public void ABadEnemyValueIsReportedAtItsItem()
        {
            var e = Assert.Throws<TuningJsonException>(() => EnemyJson.Parse("{ \"enemies\": [{ \"id\": \"bat\", \"width\": 0 }] }", "enemies.json"));

            Assert.That(e.Item, Is.EqualTo("enemies[0].width"));
        }
    }
}
