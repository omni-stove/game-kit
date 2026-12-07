using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Rpg.Tests
{
    // キットの Resources/Rpg の冒険を、Play と同じ Tick に操作を渡して進める。EditMode では Awake と Start が呼ばれないので、Begin で内容を渡して始める。
    // 出会いの乱数で戦う回数が変わらないよう、町と洞くつの最奥 (出会いの無いマップ) だけを歩き、草原と洞くつは Field.Warp で飛ばす。
    public sealed class AdventureTests
    {
        private const string Potion = "6b1f3c2a-8d4e-4a7b-9c1d-2e5f8a0b3c4d";
        private const string IronSword = "f7b8c9d0-4e5f-4a6b-8c7d-8e9f0a1b2c34";

        // 1 マスを歩き終えるのに足りる秒数
        private const float LongSeconds = 100f;
        private const int MaxSteps = 500;

        // 洞くつで戦ってきた分の経験値。番人に勝てるレベルまで上げる。
        private const long CaveExperience = 300;

        private readonly List<GameObject> _hosts = new List<GameObject>();
        private readonly List<string> _logs = new List<string>();
        private DataFileSet _data;
        private MemoryStorage _storage;
        private Camera _camera;
        private Bootstrap _bootstrap;
        private Adventure _adventure;

        [SetUp]
        public void SetUp()
        {
            _data = DataFiles.Create().WithResources();
            _storage = new MemoryStorage();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _logs.Clear();
            Application.logMessageReceived += OnLog;
            NewSession();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            foreach (var host in _hosts)
            {
                if (host != null)
                {
                    Object.DestroyImmediate(host);
                }
            }

            _hosts.Clear();
            Object.DestroyImmediate(_camera.gameObject);
        }

        [Test]
        public void TheAdventureStartsAtTheTitleWithoutASaveAndANewGameWalksTheField()
        {
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));
            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { Adventure.NewGameRow }));
            Assert.That(_bootstrap.TicksItself, Is.False);
            Assert.That(_adventure.View, Is.InstanceOf<StandInListMenuView>());
            var view = (StandInListMenuView)_adventure.View;
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.Title, Is.EqualTo(AdventureKeys.DefaultTitle));
            Assert.That(view.Labels, Is.EqualTo(new[] { AdventureKeys.DefaultNewGame }));
            Assert.That(view.Selected, Is.EqualTo(0));
            Assert.That(view.Message, Is.Empty);
            Assert.That(view.Covers, Is.True, "the title shades the field behind it");
            Assert.That(view.DrawDepth, Is.EqualTo(Adventure.SystemDrawDepth));
            Assert.That(view.TopFraction, Is.EqualTo(Adventure.SystemTopFraction));
            Assert.That(view.Drawer.CenterTitle, Is.True);
            Assert.That(view.Drawer.TitleFontSize, Is.EqualTo(Adventure.SystemTitleFontSize));
            Assert.That(view.Drawer.TitleHeightPixels, Is.EqualTo(Adventure.SystemTitleHeightPixels));
            Assert.That(view.Drawer.LabelsLeft, Is.False);

            _adventure.Tick(FieldInput.Walk(FieldDirection.Up), null, 0f);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(4), "the field does not move under the title");

            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(((StandInListMenuView)_adventure.View).IsVisible, Is.False);
            Assert.That(_bootstrap.Game.Modes.Find(ModeKind.Battle), Is.SameAs(_adventure.BattleMode));
            Assert.That(_bootstrap.Game.Modes.Find(ModeKind.Menu), Is.SameAs(_adventure.MenuMode));
            Assert.That(_logs, Does.Contain("[Rpg] new game on map 'village'"));

            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3));
        }

        [Test]
        public void EscOnTheFieldOpensTheMenuAndTheFieldStandsStillWhileItIsOpen()
        {
            StartNewGame();

            Screen(ScreenCommand.Cancel);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(_adventure.Menu.Page, Is.EqualTo(MenuPage.Top));

            _adventure.Tick(FieldInput.Walk(FieldDirection.Up), ScreenCommand.Down, 0f);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(4), "the arrow keys move the cursor, not the player");
            Assert.That(_adventure.Menu.Selected, Is.EqualTo(1));

            Screen(ScreenCommand.Cancel);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3));
        }

        [Test]
        public void TheShopkeeperOpensTheShopAndTheTalkGoesOnAfterItCloses()
        {
            StartNewGame();
            OpenTheVillageChest();
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(120));

            TalkToTheShopkeeper();

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(_adventure.MenuMode.Shop.Id, Is.EqualTo("village-shop"));
            Assert.That(_adventure.Menu.Page, Is.EqualTo(MenuPage.Shop));
            Assert.That(_adventure.WaitingCommand.Type, Is.EqualTo(FieldCommands.ShopId));
            Assert.That(_bootstrap.Window.Runner, Is.Null, "the shopkeeper's line is taken off under the shop");

            Pick(MenuScreen.BuyRow);
            Pick(IronSword);

            Assert.That(_bootstrap.Game.Inventory.CountOf(IronSword), Is.EqualTo(1));
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(20));

            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(_adventure.WaitingEvent, Is.Null);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("rpg.village.shop.bye"));

            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            Walk(FieldDirection.Down);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3), "the player walks again after the talk");
        }

        [Test]
        public void TheGearBoughtAtTheShopIsWornFromTheMenu()
        {
            StartNewGame();
            OpenTheVillageChest();
            TalkToTheShopkeeper();
            Pick(MenuScreen.BuyRow);
            Pick(IronSword);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _bootstrap.Field.RunningEvent == null);

            WearTheIronSword();

            Assert.That(_bootstrap.Game.Party.Find("hero").Gear.ItemIn("weapon"), Is.EqualTo(IronSword));
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void TheInnkeeperLetsThePartyStayAndThenRecordTheJourney()
        {
            StartNewGame();
            TalkToTheInnkeeper();

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
            Assert.That(_adventure.Menu.Page, Is.EqualTo(MenuPage.Inn));

            Pick(MenuScreen.StayRow);
            Assert.That(_bootstrap.Game.Money, Is.EqualTo(80));

            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _adventure.Page == SystemPage.Save);

            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { "1", "2", "3" }));
            Assert.That(_adventure.WaitingCommand.Type, Is.EqualTo(FieldCommands.SaveId));

            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(_storage.Files.ContainsKey("rpg-slot-1"), Is.True);
            Assert.That(_logs, Does.Contain("[Rpg] saved to slot 1 on map 'village' at (7, 2)"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("rpg.village.inn.bye"));
            PressUntil(() => _bootstrap.Field.RunningEvent == null);
        }

        [Test]
        public void LeavingTheSaveListGoesOnWithoutRecording()
        {
            StartNewGame();
            TalkToTheInnkeeper();
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _adventure.Page == SystemPage.Save);

            Screen(ScreenCommand.Cancel);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(_storage.Files, Is.Empty);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("rpg.village.inn.bye"));
        }

        [Test]
        public void ASavedJourneyContinuesFromTheTitleOfTheNextSession()
        {
            StartNewGame();
            OpenTheVillageChest();
            TalkToTheShopkeeper();
            Pick(MenuScreen.BuyRow);
            Pick(IronSword);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            WearTheIronSword();
            TalkToTheInnkeeper();
            Pick(MenuScreen.StayRow);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
            PressUntil(() => _adventure.Page == SystemPage.Save);
            PickSlot("2");
            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            var saved = GameSaveJson.Write(_bootstrap.Game);

            NewSession();

            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { Adventure.ContinueRow, Adventure.LoadRow, Adventure.NewGameRow }));
            Screen(ScreenCommand.Confirm);

            var game = _bootstrap.Game;
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(GameSaveJson.Write(game), Is.EqualTo(saved));
            Assert.That(game.X, Is.EqualTo(7));
            Assert.That(game.Y, Is.EqualTo(2));
            Assert.That(game.Party.Find("hero").Gear.ItemIn("weapon"), Is.EqualTo(IronSword));
            Assert.That(_bootstrap.View.Player.transform.localPosition, Is.EqualTo(_bootstrap.View.CellPosition(7, 2)), "the player is put on the saved cell, not walked there");
            Assert.That(_bootstrap.Field.Facing, Is.EqualTo(FieldDirection.Up));
            Assert.That(game.Modes.Find(ModeKind.Menu), Is.SameAs(_adventure.MenuMode), "the loaded game gets the menu and battle modes");
            Assert.That(_logs, Does.Contain("[Rpg] loaded slot 2 on map 'village' at (7, 2)"));

            Walk(FieldDirection.Left);
            Assert.That(game.X, Is.EqualTo(6));
        }

        [Test]
        public void LoadPicksTheSlotFromTheTitle()
        {
            StartNewGame();
            Walk(FieldDirection.Up);
            Assert.That(_adventure.Save(3), Is.True);

            _adventure.ShowTitle();
            Choose(Adventure.LoadRow);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Load));
            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { "3" }));

            Screen(ScreenCommand.Cancel);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title), "Esc goes back to the title");

            Choose(Adventure.LoadRow);
            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3));
        }

        [Test]
        public void ASaveWrittenBeforeTheFlagsMovedToCoreStillLoads()
        {
            StartNewGame();
            _bootstrap.Game.Flags.Clear();
            _bootstrap.Game.Flags.Set("old", 4);
            Assert.That(_adventure.Save(1), Is.True);
            const string current = "\\\"flags\\\": {\\\"old\\\":4}";
            var file = _storage.Files["rpg-slot-1"];
            Assert.That(file, Does.Contain(current));
            Assert.That(file, Does.Contain("\\\"version\\\": 2"));
            _storage.Files["rpg-slot-1"] = file
                .Replace("\\\"version\\\": 2", "\\\"version\\\": 1")
                .Replace(current, "\\\"flags\\\": [{\\\"key\\\": \\\"old\\\", \\\"value\\\": 4}]");
            _bootstrap.Game.Flags.Set("old", 9);

            _adventure.ShowTitle();
            Choose(Adventure.ContinueRow);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(_bootstrap.Game.Flags.Get("old"), Is.EqualTo(4));
        }

        [Test]
        public void ABrokenSaveIsRefusedAndTheTitleStays()
        {
            StartNewGame();
            Assert.That(_adventure.Save(1), Is.True);
            _storage.Files["rpg-slot-1"] = _storage.Files["rpg-slot-1"].Replace("\\\"money\\\"", "\\\"gold\\\"");
            var before = _bootstrap.Game;

            _adventure.ShowTitle();
            LogAssert.Expect(LogType.Error, new Regex(Regex.Escape("[Rpg] could not load slot 1")));
            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));
            Assert.That(_adventure.MessageKey, Is.EqualTo(_adventure.Keys.SaveFailed));
            Assert.That(_bootstrap.Game, Is.SameAs(before));
        }

        [Test]
        public void BeatingTheGuardianClearsTheAdventureAndGoesBackToTheTitle()
        {
            StartNewGame();
            GoBeforeTheGuardian();
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.AddExperience(CaveExperience);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);

            Assert.That(_adventure.Battle.Battle.Troop.Id, Is.EqualTo("guardian"));
            Assert.That(_bootstrap.View.gameObject.activeSelf, Is.False, "the field is hidden behind the battle");

            var battle = PlayToTheResult();
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Won));
            Screen(ScreenCommand.Confirm);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(_bootstrap.View.gameObject.activeSelf, Is.True);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("rpg.depths.guardian.won"));

            PressUntil(() => _adventure.Page == SystemPage.Cleared);

            Assert.That(_logs, Does.Contain("[Rpg] the adventure was cleared by event 'rpg.depths.guardian'"));
            Assert.That(_adventure.RowIds, Is.EqualTo(new[] { Adventure.ToTitleRow }));
            Assert.That(_adventure.MessageKey, Is.EqualTo(_adventure.Keys.ClearedMessage));

            Screen(ScreenCommand.Confirm);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));
        }

        [Test]
        public void AWipedOutPartyEndsTheGameAndGoesBackToTheTitle()
        {
            StartNewGame();
            GoBeforeTheGuardian();
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.SetHp(1);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);
            var battle = PlayToTheResult();
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Lost));
            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.GameOver));
            Assert.That(_adventure.WaitingEvent, Is.Null);
            Assert.That(_logs, Does.Contain("[Rpg] the party was wiped out by 'guardian'; game over"));

            _adventure.Tick(FieldInput.Walk(FieldDirection.Down), ScreenCommand.Cancel, 0f);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.GameOver), "Esc does not leave the game over");

            Screen(ScreenCommand.Confirm);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));

            Screen(ScreenCommand.Confirm);
            Assert.That(_bootstrap.Game.Party.Members[0].IsDown, Is.False, "a new game starts with the party standing");
        }

        [Test]
        public void ABrokenMenuIsRefusedBeforeTheAdventureBegins()
        {
            var content = Bootstrap.LoadContent(_data);
            var field = Bootstrap.LoadField(content, _data);
            var menu = new TextAsset(_data[DataFiles.MenuFile].text.Replace("\"village-inn\"", "\"other-inn\"")) { name = "menu" };
            try
            {
                var data = DataFiles.Create().Set(DataFiles.MenuFile, menu).WithResources();

                var e = Assert.Throws<TuningJsonException>(() => Adventure.LoadMenu(content, field, data));
                Assert.That(e.Message, Does.Contain("'village-inn'"));
            }
            finally
            {
                Object.DestroyImmediate(menu);
            }
        }

        [Test]
        public void WithoutTheAdventureTheFieldSkipsTheShopAndGoesOn()
        {
            var host = new GameObject("Field only");
            _hosts.Add(host);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Wire(null, null, _camera);
            var content = Bootstrap.LoadContent(_data);
            bootstrap.Begin(content, Bootstrap.LoadField(content, _data));
            foreach (var direction in new[] { FieldDirection.Up, FieldDirection.Up, FieldDirection.Up })
            {
                bootstrap.Tick(FieldInput.Walk(direction), 0f);
                bootstrap.View.Animate(LongSeconds);
            }

            bootstrap.Tick(FieldInput.Press(), 0f);
            LogAssert.Expect(LogType.Warning, new Regex(Regex.Escape("[Rpg] event 'rpg.village.shop' could not shop (no Adventure opens its screen)")));
            for (var i = 0; i < 4 && bootstrap.Window.Flow.Line.LineKey != "rpg.village.shop.bye"; i++)
            {
                bootstrap.Tick(FieldInput.Press(), 0f);
            }

            Assert.That(bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("rpg.village.shop.bye"));
            Assert.That(bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        // Play を始め直すのと同じく、同じ置き場を持つ新しいブートストラップと冒険を作る。
        private void NewSession()
        {
            var host = new GameObject("Rpg");
            _hosts.Add(host);
            _bootstrap = host.AddComponent<Bootstrap>();
            _adventure = host.AddComponent<Adventure>();
            _bootstrap.Wire(null, null, _camera);
            var content = Bootstrap.LoadContent(_data);
            var field = Bootstrap.LoadField(content, _data);
            _bootstrap.Begin(content, field);
            _adventure.UseSaves(new StorySaveSlots(_storage, StorySaveSlotFiles.ReadSpec(_data[DataFiles.SaveSlotsFile].text, _data[DataFiles.SaveSlotsFile].name)));
            _adventure.Begin(Adventure.LoadMenu(content, field, _data));
        }

        private void StartNewGame()
        {
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Title));
            Choose(Adventure.NewGameRow);
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Closed));
            Assert.That(_bootstrap.Game.X, Is.EqualTo(3));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(4));
        }

        // 開始の (3, 4) から (1, 2) へ歩き、上の宝箱を開けて (3, 2) へ戻る。
        private void OpenTheVillageChest()
        {
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Left);
            Walk(FieldDirection.Left);
            Walk(FieldDirection.Up);
            Press();
            Assert.That(_bootstrap.Game.Inventory.CountOf(Potion), Is.EqualTo(4));
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
        }

        // (3, 2) にいなければ (3, 4) から歩き、上の道具屋に話しかけて店が開くまで送る。
        private void TalkToTheShopkeeper()
        {
            while (_bootstrap.Game.Y > 2)
            {
                Walk(FieldDirection.Up);
            }

            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(3));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Menu);
        }

        // (3, 4) か (3, 2) から長老と看板をよけて (7, 2) へ歩き、上の宿の主人に話しかけて宿が開くまで送る。
        private void TalkToTheInnkeeper()
        {
            while (_bootstrap.Game.Y < 3)
            {
                Walk(FieldDirection.Down);
            }

            while (_bootstrap.Game.Y > 3)
            {
                Walk(FieldDirection.Up);
            }

            while (_bootstrap.Game.X < 6)
            {
                Walk(FieldDirection.Right);
            }

            Walk(FieldDirection.Up);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(7));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Menu);
        }

        private void WearTheIronSword()
        {
            Screen(ScreenCommand.Cancel);
            Pick(MenuScreen.GearRow);
            Pick("weapon");

            // 付け替えると装備のスロットの一覧へ戻るので、2 回戻ればメニューが閉じる。
            Pick(IronSword);
            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Cancel);
        }

        // 草原と洞くつは出会いがあるので飛ばし、最奥の入口から番人の前まで歩く。
        private void GoBeforeTheGuardian()
        {
            Assert.That(_bootstrap.Field.Warp("depths", "stairs"), Is.True);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.MapId, Is.EqualTo("depths"));
            Assert.That(_bootstrap.Game.X, Is.EqualTo(4));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Assert.That(_bootstrap.Field.Facing, Is.EqualTo(FieldDirection.Up));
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

        // タイトルの一覧で id の行まで下げて決める。
        private void Choose(string id)
        {
            for (var i = 0; i < 10 && _adventure.RowIds[_adventure.Selected] != id; i++)
            {
                Screen(ScreenCommand.Down);
            }

            Assert.That(_adventure.RowIds[_adventure.Selected], Is.EqualTo(id));
            Screen(ScreenCommand.Confirm);
        }

        private void PickSlot(string number)
        {
            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.Save));
            Choose(number);
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }
    }
}
