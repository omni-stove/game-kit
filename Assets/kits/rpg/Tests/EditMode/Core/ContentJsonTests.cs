using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class ContentJsonTests
    {
        private static readonly string[] _slimesOnly = { "slimes" };
        private static readonly string[] _twoSlimes = { "slime", "slime" };

        [Test]
        public void ReadsEveryFileIntoOneContent()
        {
            var content = TestContent.Read();

            Assert.That(content.Members, Has.Count.EqualTo(2));
            Assert.That(content.FindMember("hero").NameKey, Is.EqualTo("member.hero"));
            Assert.That(content.FindMember("mage").Level, Is.EqualTo(2));
            Assert.That(content.FindEnemy("slime").Experience, Is.EqualTo(3));
            Assert.That(content.FindSkill("fire").MpCost, Is.EqualTo(4));
            Assert.That(content.FindItem(TestContent.Potion).MaxStack, Is.EqualTo(9));
            Assert.That(content.FindGear(TestContent.Sword).Kind, Is.EqualTo("sword"));
            Assert.That(content.FindMap("meadow").TroopIds, Is.EqualTo(_slimesOnly));
            Assert.That(content.FindTroop("slimes").EnemyIds, Is.EqualTo(_twoSlimes));
            Assert.That(content.Rules.MaxPartySize, Is.EqualTo(3));
            Assert.That(content.Rules.Start.MapId, Is.EqualTo("village"));
            Assert.That(content.LevelCurve.MaxLevel, Is.EqualTo(5));
        }

        [Test]
        public void PutsItemsAndGearInOneItemCatalog()
        {
            var content = TestContent.Read();

            Assert.That(content.ItemCatalog.TryFind(TestContent.Potion, out var potion), Is.True);
            Assert.That(potion.MaxStack, Is.EqualTo(9));
            Assert.That(content.ItemCatalog.TryFind(TestContent.Sword, out _), Is.True);
            Assert.That(content.GearSpec.FindItem(TestContent.Armor).ItemKind, Is.EqualTo("armor"));
        }

        [Test]
        public void MissingFilesUseTheKitDefaults()
        {
            var content = TestContent.Read(new System.Collections.Generic.Dictionary<ContentFile, string>());

            Assert.That(content.Members, Is.Empty);
            Assert.That(content.Troops, Is.Empty);
            Assert.That(content.Stats.Find(DefaultStats.MaxHp), Is.Not.Null);
            Assert.That(content.Rules.HpStatId, Is.EqualTo(RulesSpec.DefaultHpStatId));
        }

        [Test]
        public void BrokenJsonIsRejectedWithTheFileName()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Enemies, "{ \"enemies\": [ { \"id\": \"slime\" "));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/enemies.json"));
            Assert.That(e.Message, Does.Contain("Rpg/enemies.json"));
        }

        [Test]
        public void UnknownItemsAreRejectedWithTheirPlace()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Skills, "{ \"skills\": [ { \"id\": \"slash\", \"power\": 3 } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/skills.json"));
            Assert.That(e.Item, Is.EqualTo("skills[0].power"));
        }

        [Test]
        public void DuplicateIdsAreRejectedWithTheFileAndPlace()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Skills, "{ \"skills\": [ { \"id\": \"slash\" }, { \"id\": \"slash\" } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/skills.json"));
            Assert.That(e.Item, Is.EqualTo("skills[1].id"));
            Assert.That(e.Message, Does.Contain("Rpg/skills.json").And.Contain("slash"));
        }

        [Test]
        public void BadValuesAreRejectedWithTheirPlace()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Skills, "{ \"skills\": [ { \"id\": \"fire\", \"mpCost\": -1 } ] }"));

            Assert.That(e.Item, Is.EqualTo("skills[0].mpCost"));
        }

        [Test]
        public void ItemIdsMustBeLowercaseUuids()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Items, "{ \"items\": [ { \"id\": \"potion\" } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/items.json"));
            Assert.That(e.Item, Is.EqualTo("items[0].id"));
        }

        [Test]
        public void AnUnknownSkillIsRejectedInTheFileThatUsesIt()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Skills, "{ \"skills\": [ { \"id\": \"slash\" } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/members.json"));
            Assert.That(e.Item, Is.EqualTo("members[1].skillIds[0]"));
            Assert.That(e.Message, Does.Contain("Rpg/members.json").And.Contain("members[1].skillIds[0]").And.Contain("fire"));
            Assert.That(e.InnerException, Is.InstanceOf<ContentReferenceProblem>());
            Assert.That(((ContentReferenceProblem)e.InnerException).File, Is.EqualTo("members"));
        }

        [Test]
        public void AnUnknownEnemyInATroopIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Troops, "{ \"troops\": [ { \"id\": \"slimes\", \"enemyIds\": [\"slime\", \"ghost\"] } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/troops.json"));
            Assert.That(e.Item, Is.EqualTo("troops[0].enemyIds[1]"));
        }

        [Test]
        public void AnUnknownTroopOnAMapIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Maps, "{ \"maps\": [ { \"id\": \"village\", \"troopIds\": [\"dragons\"] } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/maps.json"));
            Assert.That(e.Item, Is.EqualTo("maps[0].troopIds[0]"));
        }

        [Test]
        public void AnUnknownStatIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(
                ContentFile.Enemies, "{ \"enemies\": [ { \"id\": \"slime\", \"stats\": [ { \"statId\": \"luck\", \"value\": 1 } ] } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/enemies.json"));
            Assert.That(e.Item, Is.EqualTo("enemies[0].stats[0].statId"));
        }

        [Test]
        public void GearInASlotThatDoesNotAcceptItIsRejected()
        {
            var members = "{ \"members\": [ { \"id\": \"hero\", \"equipment\": [ { \"slotId\": \"body\", \"itemId\": \"" + TestContent.Sword + "\" } ] } ] }";
            var files = TestContent.Files();
            files[ContentFile.Members] = members;
            files[ContentFile.Rules] = "{}";

            var e = Assert.Throws<TuningJsonException>(() => TestContent.Read(files));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/members.json"));
            Assert.That(e.Item, Is.EqualTo("members[0].equipment[0].itemId"));
        }

        [Test]
        public void GearOfAKindNoSlotAcceptsIsRejected()
        {
            var gear = "{ \"slots\": [ { \"id\": \"weapon\", \"itemKinds\": [\"sword\"] } ], \"items\": [ { \"id\": \"" + TestContent.Armor + "\", \"kind\": \"armor\" } ] }";
            var files = TestContent.Files();
            files[ContentFile.Gear] = gear;
            files[ContentFile.Members] = "{}";
            files[ContentFile.Rules] = "{}";

            var e = Assert.Throws<TuningJsonException>(() => TestContent.Read(files));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/gear.json"));
            Assert.That(e.Item, Is.EqualTo("items[0].kind"));
        }

        [Test]
        public void GearSharingAnIdWithAnItemIsRejected()
        {
            var gear = "{ \"slots\": [ { \"id\": \"weapon\", \"itemKinds\": [\"sword\"] } ], \"items\": [ { \"id\": \"" + TestContent.Potion + "\", \"kind\": \"sword\" } ] }";
            var files = TestContent.Files();
            files[ContentFile.Gear] = gear;
            files[ContentFile.Members] = "{}";
            files[ContentFile.Rules] = "{}";

            var e = Assert.Throws<TuningJsonException>(() => TestContent.Read(files));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/gear.json"));
            Assert.That(e.Item, Is.EqualTo("items[0].id"));
        }

        [Test]
        public void AnUnknownStartMemberIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Rules, "{ \"start\": { \"members\": [\"hero\", \"thief\"] } }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/rules.json"));
            Assert.That(e.Item, Is.EqualTo("start.members[1]"));
        }

        [Test]
        public void AnHpStatMissingFromTheStatsIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Rules, "{ \"hpStatId\": \"life\" }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/rules.json"));
            Assert.That(e.Item, Is.EqualTo("hpStatId"));
        }

        [Test]
        public void AStartPartyLargerThanTheMaxIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Rules, "{ \"maxPartySize\": 1, \"start\": { \"members\": [\"hero\", \"mage\"] } }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/rules.json"));
            Assert.That(e.Item, Is.EqualTo("start"));
        }

        [Test]
        public void AMemberLevelAboveTheCurveIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.LevelCurve, "{ \"maxLevel\": 1 }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/members.json"));
            Assert.That(e.Item, Is.EqualTo("members[1].level"));
        }

        [Test]
        public void GrowthOfAnUnknownStatIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(
                ContentFile.LevelCurve, "{ \"maxLevel\": 5, \"growth\": [ { \"statId\": \"luck\", \"gains\": [1] } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/level-curve.json"));
            Assert.That(e.Item, Is.EqualTo("growth[0].statId"));
        }

        [Test]
        public void ATroopWithoutEnemiesIsRejected()
        {
            var e = Assert.Throws<TuningJsonException>(() => TestContent.With(ContentFile.Troops, "{ \"troops\": [ { \"id\": \"slimes\", \"enemyIds\": [] } ] }"));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/troops.json"));
            Assert.That(e.Item, Is.EqualTo("troops[0].enemyIds"));
        }
    }
}
