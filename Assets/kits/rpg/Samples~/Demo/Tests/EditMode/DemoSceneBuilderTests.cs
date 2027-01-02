using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Editor;
using Rpg.Runtime;
using Rpg.Samples.Demo.Editor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rpg.Samples.Demo.Tests
{
    // シーンを保存する Build はプロジェクトのファイルを書き換えるので、-executeMethod Rpg.Samples.Demo.Editor.DemoSceneBuilder.Build で確かめる。
    public sealed class DemoSceneBuilderTests
    {
        private const string Tonic = "1c2d3e4f-5a6b-4c7d-8e9f-0a1b2c3d4e5f";
        private const string SteelHarpoon = "6b7c8d9e-0f1a-4b2c-9d4e-5f6071829304";

        // 1 マスを歩き終えるのに足りる秒数
        private const float LongSeconds = 100f;
        private const int MaxSteps = 500;

        // 浜と灯台の階段で戦ってきた分の経験値。嵐鳥に勝てるレベルまで上げる。
        private const long JourneyExperience = 300;

        private readonly List<string> _logs = new List<string>();
        private Scene _scene;
        private MemoryStorage _storage;
        private Adventure _adventure;
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            _storage = new MemoryStorage();
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        [Test]
        public void TheSampleRootIsThreeFoldersAboveTheEditorAsmdef()
        {
            Assert.That(
                DemoSceneBuilder.RootOf("Assets/Samples/RPG Kit/0.1.0/Demo/Scripts/Editor/Rpg.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/RPG Kit/0.1.0/Demo"));
            Assert.That(
                DemoSceneBuilder.RootOf(@"Assets\Samples\Demo\Scripts\Editor\Rpg.Samples.Demo.Editor.asmdef"),
                Is.EqualTo("Assets/Samples/Demo"));
            Assert.That(DemoSceneBuilder.RootOf("Packages/com.omnistove.game-kit.rpg/Samples~/Demo/Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf("Scripts/Editor/A.asmdef"), Is.Null);
            Assert.That(DemoSceneBuilder.RootOf(null), Is.Null);
        }

        [Test]
        public void TheDefaultSceneIsInTheSampleScenesFolder()
        {
            var root = DemoSceneBuilder.SampleRoot;
            Assume.That(root, Is.Not.Null, "the sample is imported under Assets");

            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.EqualTo(root + "/Scenes/RpgDemo.unity"));
            Assert.That(DemoSceneBuilder.DefaultScenePath, Is.Not.EqualTo(SceneBuilder.DefaultScenePath), "the kit's scene is left alone");
            Assert.That(
                DemoSceneBuilder.ResolveScenePath(new[] { "Unity", "-batchmode", "-executeMethod", "Rpg.Samples.Demo.Editor.DemoSceneBuilder.Build" }),
                Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
            Assert.That(DemoSceneBuilder.ResolveScenePath(null), Is.EqualTo(DemoSceneBuilder.DefaultScenePath));
        }

        [Test]
        public void ReadsTheScenePathArgument()
        {
            Assume.That(DemoSceneBuilder.SampleRoot, Is.Not.Null, "the sample is imported under Assets");
            var args = new[] { "Unity", DemoSceneBuilder.ScenePathArgument, @"Assets\Scenes\Other.unity", "-quit" };

            Assert.That(DemoSceneBuilder.ScenePathArgument, Is.EqualTo("-rpgDemoScenePath"));
            Assert.That(DemoSceneBuilder.ResolveScenePath(args), Is.EqualTo("Assets/Scenes/Other.unity"));
            Assert.Throws<ArgumentException>(() => DemoSceneBuilder.ResolveScenePath(new[] { DemoSceneBuilder.ScenePathArgument, "Other.unity" }));
        }

        [Test]
        public void TheBootstrapAndTheAdventureHoldTheSampleFiles()
        {
            var data = DemoSceneBuilder.LoadData();

            var adventure = DemoSceneBuilder.PopulateScene(_scene);

            var wired = adventure.Bootstrap.Data;
            foreach (var file in ContentFiles.All)
            {
                Assert.That(wired.Get(file), Is.SameAs(data.Get(file)), file.ToString());
            }

            foreach (var file in FieldFiles.All)
            {
                Assert.That(wired.Get(file), Is.SameAs(data.Get(file)), file.ToString());
            }

            foreach (var name in new[] { DataFiles.InputActionsFile, DataFiles.SoundsFile, DataFiles.FeedbackFile, DataFiles.TouchControlsFile })
            {
                Assert.That(wired[name], Is.SameAs(data[name]), name);
            }

            foreach (var name in new[] { DataFiles.ScreenInputFile, DataFiles.MenuFile, DataFiles.StringsFile, DataFiles.SaveSlotsFile })
            {
                Assert.That(adventure.Data[name], Is.SameAs(data[name]), name);
            }
        }

        // Awake と Start は EditMode で呼ばれないので、Start と同じく欄から読んで Begin で始め、Tick に操作を渡して Play と同じ手順で冒険を最後まで遊ぶ。
        // 出会いの乱数で戦う回数が変わらないよう、港と灯台の中ほど (出会いの無いマス) だけを歩き、浜は Field.Warp で飛ばす。
        [Test]
        public void PlayGoesThroughTheSampleAdventureToTheEnd()
        {
            Begin();
            var view = (StandInListMenuView)_adventure.View;
            Assert.That(view.Current.Title, Is.EqualTo("灯台の嵐"));
            Assert.That(view.Current.Rows.Select(r => r.Label), Is.EqualTo(new[] { "船出する" }));

            Screen(ScreenCommand.Confirm);
            Assert.That(_logs, Does.Contain("[Rpg] new game on map 'port'"));
            Assert.That(_bootstrap.Game.X, Is.EqualTo(2));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3));

            // 左下の木箱を開ける。
            Walk(FieldDirection.Left);
            Walk(FieldDirection.Down);
            Press();
            Assert.That(_bootstrap.Game.Inventory.CountOf(Tonic), Is.EqualTo(3));
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(110));

            // 船具屋で鋼の銛を買う。
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(2));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Menu);
            Assert.That(_adventure.MenuMode.Shop.Id, Is.EqualTo("harbor-shop"));
            Pick(MenuScreen.BuyRow);
            Pick(SteelHarpoon);
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(20));
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("demo.port.shop.bye"));
            PressUntil(() => _bootstrap.Field.RunningEvent == null);

            // メニューから銛を付け替える。付け替えると装備のスロットの一覧へ戻るので、2 回戻ればメニューが閉じる。
            Screen(ScreenCommand.Cancel);
            Pick(MenuScreen.GearRow);
            Pick("hand");
            Pick(SteelHarpoon);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Assert.That(_bootstrap.Game.Party.Find("sailor").Gear.ItemIn("hand"), Is.EqualTo(SteelHarpoon));
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));

            // 宿の女将の所で泊まり、航海日誌の 1 に記録する。
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(6));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Menu);
            Assert.That(_adventure.MenuMode.Inn.Id, Is.EqualTo("harbor-inn"));
            Pick(MenuScreen.StayRow);
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(5));
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _adventure.Page == SystemPage.Save);
            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { "1", "2", "3", "4" }));
            Assert.That(view.Current.Title, Is.EqualTo("航海日誌"));
            Screen(ScreenCommand.Confirm);
            Assert.That(_storage.Files.ContainsKey("rpg-demo-slot-1"), Is.True);
            Assert.That(_logs, Does.Contain("[Rpg] saved to slot 1 on map 'port' at (6, 2)"));
            PressUntil(() => _bootstrap.Field.RunningEvent == null);

            // 浜を飛ばして灯台の扉から嵐鳥の前まで歩き、戦って勝つ。
            Assert.That(_bootstrap.Field.Warp("lighthouse", "door"), Is.True);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.MapId, Is.EqualTo("lighthouse"));
            Assert.That(_bootstrap.Game.X, Is.EqualTo(4));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.AddExperience(JourneyExperience);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);
            Assert.That(_adventure.Battle.Battle.Troop.Id, Is.EqualTo("storm-bird"));
            Assert.That(PlayToTheResult().Outcome, Is.EqualTo(BattleOutcome.Won));
            Screen(ScreenCommand.Confirm);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("demo.lighthouse.bird.won"));

            PressUntil(() => _adventure.Page == SystemPage.Cleared);
            Assert.That(_logs, Does.Contain("[Rpg] the adventure was cleared by event 'demo.lighthouse.bird'"));
            Assert.That(view.Current.Title, Is.EqualTo("凪"));
            Assert.That(view.Current.Message, Is.EqualTo("嵐鳥は去り、灯台に明かりが戻った。遊んでくれてありがとう！"));

            // タイトルに戻り、記録した港から続ける。
            Screen(ScreenCommand.Confirm);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));
            Assert.That(view.Current.Rows.Select(r => r.Label), Is.EqualTo(new[] { "航海の続き", "航海日誌を開く", "船出する" }));
            Screen(ScreenCommand.Confirm);
            Assert.That(_logs, Does.Contain("[Rpg] loaded slot 1 on map 'port' at (6, 2)"));
            Assert.That(_bootstrap.Game.Party.Find("sailor").Gear.ItemIn("hand"), Is.EqualTo(SteelHarpoon));
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(5));
        }

        // 港の漁師は話の終わりに灯台へ行くかを尋ね、上下で選んで決めた答えの台詞へ進む。
        [Test]
        public void TheFisherAsksAndTheChosenAnswerIsPlayed()
        {
            Begin();
            Screen(ScreenCommand.Confirm);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Down);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(4));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3), "the fisher stops the player");

            Press();
            Assert.That(_logs, Does.Contain("[Rpg] event 'demo.port.fisher' started on map 'port'"));
            PressUntil(() => _bootstrap.IsChoosing);

            var choices = (StandInChoiceView)_bootstrap.Choices;
            Assert.That(choices.IsVisible, Is.True);
            Assert.That(choices.Options, Is.EqualTo(new[] { "行く", "まだ支度が要る" }));
            Assert.That(choices.Selected, Is.EqualTo(0));

            _adventure.Tick(FieldInput.Walk(FieldDirection.Down), null, 0f);
            Assert.That(choices.Selected, Is.EqualTo(1));
            Press();

            Assert.That(_logs, Does.Contain("[Rpg] event 'demo.port.fisher' chose option 1 'demo.port.fisher.wait'"));
            Assert.That(choices.IsVisible, Is.False);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("demo.port.fisher.wait.reply"));
            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            Assert.That(_logs, Does.Contain("[Rpg] event 'demo.port.fisher' ended"));
        }

        private void Begin()
        {
            _adventure = DemoSceneBuilder.PopulateScene(_scene);
            _bootstrap = _adventure.Bootstrap;
            var data = _bootstrap.Data;
            var more = _adventure.Data;
            var content = Bootstrap.LoadContent(data);
            var field = Bootstrap.LoadField(content, data);
            _bootstrap.Begin(content, field);
            var saveSlots = more[DataFiles.SaveSlotsFile];
            _adventure.UseSaves(new StorySaveSlots(_storage, StorySaveSlotFiles.ReadSpec(saveSlots.text, saveSlots.name)));
            data.Set(DataFiles.MenuFile, more[DataFiles.MenuFile]);
            _adventure.Begin(Adventure.LoadMenu(content, field, data));
            var table = TextTableLoader.LoadSingle(more[DataFiles.StringsFile], Log.Tag);
            Assert.That(table, Is.Not.Null);
            _adventure.Use(new TextLookup(() => table));
        }

        private Battle PlayToTheResult()
        {
            var screen = _adventure.Battle;
            var battle = screen.Battle;
            for (var step = 0; step < MaxSteps && screen.Phase != BattlePhase.Result; step++)
            {
                _adventure.Tick(FieldInput.None, screen.Phase == BattlePhase.Playing ? (ScreenCommand?)null : ScreenCommand.Confirm, 1f);
            }

            Assert.That(screen.Phase, Is.EqualTo(BattlePhase.Result));
            return battle;
        }

        private void Walk(FieldDirection direction)
        {
            _adventure.Tick(FieldInput.Walk(direction), null, 0f);
            _bootstrap.View.Animate(LongSeconds);
        }

        private void Press()
        {
            _adventure.Tick(FieldInput.Press(), null, 0f);
        }

        // 文字送りの途中で押すと全文を見せるだけなので、送り終えるまで何度か押す。
        private void PressUntil(Func<bool> done)
        {
            for (var i = 0; i < 8 && !done(); i++)
            {
                Press();
            }

            Assert.That(done(), Is.True);
        }

        private void Screen(ScreenCommand command)
        {
            _adventure.Tick(FieldInput.None, command, 0f);
        }

        // メニューの画面で id の行まで下げて決める。
        private void Pick(string id)
        {
            var menu = _adventure.Menu;
            for (var i = 0; i < 20 && menu.SelectedId != id; i++)
            {
                Screen(ScreenCommand.Down);
            }

            Assert.That(menu.SelectedId, Is.EqualTo(id));
            Screen(ScreenCommand.Confirm);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }

        private sealed class MemoryStorage : ISaveStorage
        {
            public Dictionary<string, string> Files { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text) => Files.TryGetValue(slot, out text);

            public void Write(string slot, string text) => Files[slot] = text;

            public void Delete(string slot) => Files.Remove(slot);
        }
    }
}
