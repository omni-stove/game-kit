using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class FieldJsonTests
    {
        private static readonly FieldDirection[] _rightThenLeft = { FieldDirection.Right, FieldDirection.Left };

        [Test]
        public void ReadsTheMapsRegionsAndScripts()
        {
            var field = FieldTestContent.Read(TestContent.Read());
            var village = field.Field.FindMap("village");
            var meadow = field.Field.FindMap("meadow");

            Assert.That(field.Field.FacingFlag, Is.EqualTo(FieldSpec.DefaultFacingFlag));
            Assert.That(village.Width, Is.EqualTo(8));
            Assert.That(village.Height, Is.EqualTo(6));
            Assert.That(village.TileAt(0, 0).Passable, Is.False);
            Assert.That(village.TileAt(1, 1).Passable, Is.True);
            Assert.That(village.TileAt(8, 0), Is.Null);
            Assert.That(village.ChestAt(1, 1).Money, Is.EqualTo(5));
            Assert.That(village.ThingAt(2, 4).Trigger, Is.EqualTo(FieldTrigger.Step));
            Assert.That(village.ThingAt(3, 1).Solid, Is.True);
            Assert.That(village.ExitAt(7, 3).ToMapId, Is.EqualTo("meadow"));
            Assert.That(village.FindEntrance("east").Facing, Is.EqualTo(FieldDirection.Left));
            Assert.That(village.Npcs[1].Route, Is.EqualTo(_rightThenLeft));
            Assert.That(village.Npcs[1].StepSeconds, Is.EqualTo(1f));
            Assert.That(village.Npcs[0].StepSeconds, Is.EqualTo(FieldNpcSpec.DefaultStepSeconds));
            Assert.That(meadow.TileAt(1, 1).RegionId, Is.EqualTo("plains"));
            Assert.That(field.Field.FindRegion("plains").Troops[0].Weight, Is.EqualTo(FieldTroopWeight.DefaultWeight));
            Assert.That(field.Scripts.Find("elder-talk").Commands, Has.Count.EqualTo(2));
        }

        [Test]
        public void MissingFilesReadAsNoMapsAndNoScripts()
        {
            var field = FieldTestContent.Read(TestContent.Read(), new Dictionary<FieldFile, string>());

            Assert.That(field.Field.Maps, Is.Empty);
            Assert.That(field.Scripts.Scripts, Is.Empty);
        }

        [Test]
        public void BrokenJsonIsRejectedWithTheFileName()
        {
            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Field, "{ \"maps\": [ "));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/field.json"));
            Assert.That(e.Message, Does.Contain("Rpg/field.json"));
        }

        [Test]
        public void AnUnknownRegionIsRejectedWithItsPlace()
        {
            AssertRejected(Edited("\"regionId\": \"plains\"", "\"regionId\": \"forest\""), "Rpg/field.json", "maps[1].legend[1].regionId");
        }

        [Test]
        public void AnExitToAnUnknownEntranceIsRejected()
        {
            AssertRejected(Edited("\"toEntranceId\": \"west\"", "\"toEntranceId\": \"north\""), "Rpg/field.json", "maps[0].exits[0].toEntranceId");
        }

        [Test]
        public void AnUnknownTroopIsRejected()
        {
            AssertRejected(Edited("\"troopId\": \"slimes\"", "\"troopId\": \"dragons\""), "Rpg/field.json", "regions[0].troops[0].troopId");
        }

        [Test]
        public void AFieldMapMustBeInTheMaps()
        {
            var content = TestContent.With(ContentFile.Maps, "{ \"maps\": [ { \"id\": \"village\" } ] }");

            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.Read(content));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/field.json"));
            Assert.That(e.Item, Is.EqualTo("maps[1].id"));
        }

        [Test]
        public void AnUnknownScriptIsRejected()
        {
            AssertRejected(Edited("\"scriptId\": \"trap\"", "\"scriptId\": \"pit\""), "Rpg/field.json", "maps[0].things[2].scriptId");
        }

        [Test]
        public void AnUnknownChestItemIsRejected()
        {
            AssertRejected(
                Edited(TestContent.Potion, "99999999-9999-4999-8999-999999999999"), "Rpg/field.json", "maps[0].chests[0].items[0].itemId");
        }

        [Test]
        public void AnUnknownItemInAScriptIsRejected()
        {
            var scripts = @"{
  ""scripts"": [
    { ""id"": ""elder-talk"", ""commands"": [{ ""type"": ""give"", ""itemId"": ""cake"" }] },
    { ""id"": ""sign"", ""commands"": [] },
    { ""id"": ""trap"", ""commands"": [] }
  ]
}";

            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, scripts));

            Assert.That(e.SourceName, Is.EqualTo("Rpg/field-scripts.json"));
            Assert.That(e.Item, Is.EqualTo("scripts[0].commands[0].itemId"));
        }

        [Test]
        public void TwoThingsOnOneCellAreRejected()
        {
            AssertRejected(Edited("\"x\": 6, \"y\": 1, \"scriptId\": \"sign\"", "\"x\": 4, \"y\": 1, \"scriptId\": \"sign\""), "Rpg/field.json", "maps[0].things");
        }

        [Test]
        public void AnNpcOnAWallIsRejected()
        {
            AssertRejected(Edited("\"x\": 4, \"y\": 1, \"scriptId\": \"elder-talk\"", "\"x\": 0, \"y\": 1, \"scriptId\": \"elder-talk\""), "Rpg/field.json", "maps[0].npcs");
        }

        [Test]
        public void ASymbolOutsideTheLegendIsRejected()
        {
            AssertRejected(Edited("\"#......=\"", "\"#......?\""), "Rpg/field.json", "maps[0].rows");
        }

        [Test]
        public void RowsOfDifferentLengthsAreRejected()
        {
            AssertRejected(Edited("\"#......=\"", "\"#.......=\""), "Rpg/field.json", "maps[0].rows");
        }

        [Test]
        public void ASolidThingThatRunsOnAStepIsRejected()
        {
            AssertRejected(Edited("\"trigger\": \"Step\"", "\"trigger\": \"Step\", \"solid\": true"), "Rpg/field.json", "maps[0].things[2].solid");
        }

        [Test]
        public void AChestCannotUseTheFacingFlag()
        {
            AssertRejected(Edited("\"money\": 5", "\"money\": 5, \"flag\": \"rpg.field.facing\""), "Rpg/field.json", "maps[0].chests[0].flag");
        }

        [Test]
        public void ANegativeEncounterChanceIsRejected()
        {
            AssertRejected(Edited("\"chancePerStep\": 0.3", "\"chancePerStep\": -0.3"), "Rpg/field.json", "regions[0].chancePerStep");
        }

        [Test]
        public void TheMoveDeadZoneIsReadOrDefaulted()
        {
            var unset = FieldTestContent.Read(TestContent.Read());
            var set = FieldTestContent.With(TestContent.Read(), FieldFile.Field, Edited("\"regions\": [", "\"moveDeadZone\": 0.25, \"regions\": ["));

            Assert.That(unset.Field.MoveDeadZone, Is.EqualTo(FieldSpec.DefaultMoveDeadZone));
            Assert.That(set.Field.MoveDeadZone, Is.EqualTo(0.25f));
        }

        [TestCase("1")]
        [TestCase("-0.1")]
        public void AMoveDeadZoneOutsideZeroToOneIsRejected(string value)
        {
            AssertRejected(Edited("\"regions\": [", "\"moveDeadZone\": " + value + ", \"regions\": ["), "Rpg/field.json", "moveDeadZone");
        }

        private static string Edited(string from, string to)
        {
            Assert.That(FieldTestContent.FieldText, Does.Contain(from), "the test field should contain the text to replace");
            return FieldTestContent.FieldText.Replace(from, to, System.StringComparison.Ordinal);
        }

        private static void AssertRejected(string field, string source, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Field, field));

            Assert.That(e.SourceName, Is.EqualTo(source));
            Assert.That(e.Item, Is.EqualTo(item));
        }
    }
}
