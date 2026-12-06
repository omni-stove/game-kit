using System;
using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class FieldCommandsTests
    {
        // FieldTestContent のフィールドが指すスクリプトに、店・宿・戦闘・セーブ・クリアの命令を使うスクリプトを足したもの。
        private static readonly string _scripts = @"{
  ""scripts"": [
    { ""id"": ""elder-talk"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""elder.hello"" }] },
    { ""id"": ""sign"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""sign.read"" }] },
    { ""id"": ""trap"", ""commands"": [{ ""type"": ""line"", ""lineKey"": ""trap.sprung"" }] },
    {
      ""id"": ""shopping"",
      ""commands"": [
        { ""type"": ""line"", ""lineKey"": ""shop.hello"" },
        { ""type"": ""shop"", ""shopId"": ""village-shop"" },
        { ""type"": ""inn"", ""innId"": ""village-inn"" },
        { ""type"": ""save"" },
        { ""type"": ""line"", ""lineKey"": ""shop.bye"" }
      ]
    },
    {
      ""id"": ""boss"",
      ""commands"": [
        { ""type"": ""battle"", ""troopId"": ""slimes"", ""otherwise"": ""fled"" },
        { ""type"": ""clear"" },
        { ""type"": ""end"" },
        { ""label"": ""fled"", ""type"": ""line"", ""lineKey"": ""boss.fled"" }
      ]
    }
  ]
}";

        [Test]
        public void TheFieldReadsAndRunsTheKitCommandsByDefault()
        {
            var field = FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, _scripts);

            Assert.That(field.Commands, Is.SameAs(FieldCommands.Set));
            foreach (var id in new[] { FieldCommands.ShopId, FieldCommands.InnId, FieldCommands.BattleId, FieldCommands.SaveId, FieldCommands.ClearId })
            {
                Assert.That(field.Commands.Has(id), Is.True, id);
            }

            Assert.That(field.Commands.Has(StoryCommands.LineId), Is.True, "the core commands stay");
        }

        [Test]
        public void EachCommandSuspendsTheEventUntilTheScreenResumesIt()
        {
            var field = FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, _scripts);
            var runner = new StoryScriptRunner(field.Scripts.Find("shopping"), new StoryFlags(), field.Commands);
            var suspended = 0;
            runner.Suspended += command => suspended++;

            runner.Start();
            runner.Advance();

            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Suspended));
            Assert.That(runner.Current.Type, Is.EqualTo(FieldCommands.ShopId));
            Assert.That(((FieldFacility)runner.Current.Data).Id, Is.EqualTo("village-shop"));

            runner.Resume();
            Assert.That(runner.Current.Type, Is.EqualTo(FieldCommands.InnId));
            Assert.That(((FieldFacility)runner.Current.Data).Id, Is.EqualTo("village-inn"));

            runner.Resume();
            Assert.That(runner.Current.Type, Is.EqualTo(FieldCommands.SaveId));
            Assert.That(runner.Current.Data, Is.SameAs(FieldSignal.Instance));

            runner.Resume();
            Assert.That(runner.State, Is.EqualTo(StoryRunnerState.Line));
            Assert.That(runner.Line.LineKey, Is.EqualTo("shop.bye"));
            Assert.That(suspended, Is.EqualTo(3));
        }

        [Test]
        public void ABattleGoesOnAfterAWinAndJumpsToOtherwiseAfterFleeing()
        {
            var field = FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, _scripts);
            var won = new StoryScriptRunner(field.Scripts.Find("boss"), new StoryFlags(), field.Commands);
            won.Start();

            var battle = (FieldBattle)won.Current.Data;
            Assert.That(battle.TroopId, Is.EqualTo("slimes"));
            Assert.That(battle.Otherwise, Is.EqualTo("fled"));

            won.Resume();
            Assert.That(won.Current.Type, Is.EqualTo(FieldCommands.ClearId));

            var fled = new StoryScriptRunner(field.Scripts.Find("boss"), new StoryFlags(), field.Commands);
            fled.Start();
            fled.Resume(battle.Otherwise);
            Assert.That(fled.Line.LineKey, Is.EqualTo("boss.fled"));
        }

        [Test]
        public void ABattleWithoutOtherwiseGoesOnToTheNextCommand()
        {
            var battle = new FieldBattle("slimes");

            Assert.That(battle.Otherwise, Is.Empty);
        }

        [Test]
        public void AnUnknownTroopIsRefusedWhenTheFieldIsRead()
        {
            var scripts = _scripts.Replace("\"troopId\": \"slimes\"", "\"troopId\": \"dragons\"");

            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, scripts));

            Assert.That(e.Message, Does.Contain("scripts[4].commands[0].troopId"));
            Assert.That(e.Message, Does.Contain("'dragons'"));
        }

        [Test]
        public void AnUnknownOtherwiseLabelIsRefusedWhenTheScriptsAreRead()
        {
            var scripts = _scripts.Replace("\"otherwise\": \"fled\"", "\"otherwise\": \"nowhere\"");

            var e = Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, scripts));

            Assert.That(e.Message, Does.Contain("'nowhere'"));
        }

        [Test]
        public void AShopWithoutItsIdIsRefusedWhenTheScriptsAreRead()
        {
            var scripts = _scripts.Replace("{ \"type\": \"shop\", \"shopId\": \"village-shop\" }", "{ \"type\": \"shop\" }");

            Assert.Throws<TuningJsonException>(() => FieldTestContent.With(TestContent.Read(), FieldFile.Scripts, scripts));
        }

        [Test]
        public void TheShopsAndInnsTheScriptsOpenMustBeInTheMenu()
        {
            var content = TestMenu.ReadContent();
            var field = FieldTestContent.With(content, FieldFile.Scripts, _scripts);

            Assert.DoesNotThrow(() => field.CheckFacilities(TestMenu.ReadSpec(content, TestMenu.Menu)));

            var noShop = TestMenu.ReadSpec(content, TestMenu.Menu.Replace("\"village-shop\"", "\"town-shop\""));
            var shop = Assert.Throws<FieldReferenceException>(() => field.CheckFacilities(noShop));
            Assert.That(shop.File, Is.EqualTo(FieldFile.Scripts));
            Assert.That(shop.Item, Is.EqualTo("scripts[3].commands[1].shopId"));

            var noInn = TestMenu.ReadSpec(content, TestMenu.Menu.Replace("\"village-inn\"", "\"town-inn\""));
            var inn = Assert.Throws<FieldReferenceException>(() => field.CheckFacilities(noInn));
            Assert.That(inn.Item, Is.EqualTo("scripts[3].commands[2].innId"));

            var named = Assert.Throws<TuningJsonException>(() => FieldContentJson.CheckFacilities(field, noInn, "Resources/Rpg/field-scripts.json"));
            Assert.That(named.Message, Does.Contain("Resources/Rpg/field-scripts.json"));
            Assert.That(named.Message, Does.Contain("'village-inn'"));
        }

        [Test]
        public void TheKitCommandsCanBeAddedToAGamesOwnSet()
        {
            var own = StoryCommandSet.Default.With(new StoryCommandType<FieldSignal>(
                "fanfare", Array.Empty<string>(), (fields, rules) => FieldSignal.Instance, (signal, runner) => StoryStep.Next));

            var set = FieldCommands.AddTo(own);

            Assert.That(set.Has("fanfare"), Is.True);
            Assert.That(set.Has(FieldCommands.BattleId), Is.True);
            Assert.Throws<ArgumentNullException>(() => FieldCommands.AddTo(null));
        }
    }
}
