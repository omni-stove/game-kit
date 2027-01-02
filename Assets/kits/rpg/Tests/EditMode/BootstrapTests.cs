using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rpg.Tests
{
    // EditMode では Awake も MessageWindow と CameraRig の Update も呼ばれないので、Begin で内容を渡して始め、Tick に操作を渡して Play と同じ手順で進める。
    public sealed class BootstrapTests
    {
        // 1 マスを歩き終えるのに足りる秒数
        private const float LongSeconds = 100f;

        private readonly List<string> _logs = new List<string>();
        private Bootstrap _bootstrap;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("Rpg").AddComponent<Bootstrap>();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _bootstrap.Wire(null, null, _camera);
            _logs.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
            if (_bootstrap != null)
            {
                Object.DestroyImmediate(_bootstrap.gameObject);
            }

            if (_camera != null)
            {
                Object.DestroyImmediate(_camera.gameObject);
            }
        }

        [Test]
        public void BeginHandsTheGameToTheUiAndShowsTheStartMap()
        {
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;

            Begin();

            Assert.That(started, Is.EqualTo(new[] { _bootstrap.Game }));
            Assert.That(_bootstrap.Game.Modes.Find(ModeKind.Field), Is.SameAs(_bootstrap.Field), "the field is the game's field mode");
            Assert.That(_logs, Does.Contain("[Rpg] entered map 'village' at (2, 3)"));

            var view = _bootstrap.View;
            Assert.That(view.MapId, Is.EqualTo("village"));
            Assert.That(view.TileCount, Is.EqualTo(8 * 6));
            Assert.That(view.TileAt(0, 0).GetComponent<StandInTint>(), Is.Not.Null, "an empty look builds stand-in tiles");
            Assert.That(view.FindThing("sign"), Is.Not.Null);
            Assert.That(view.FindChest("chest"), Is.Not.Null);
            Assert.That(view.FindNpc("elder"), Is.Not.Null);
            Assert.That(view.FindNpc("guard"), Is.Not.Null);
            Assert.That(view.Player, Is.Not.Null);
            Assert.That(view.Player.transform.localPosition, Is.EqualTo(view.CellPosition(2, 3)));

            Assert.That(_camera.orthographic, Is.True);
            Assert.That(_camera.orthographicSize, Is.EqualTo(_bootstrap.Look.ViewHeight * _bootstrap.Look.CellSize / 2f));
            AssertCameraOver(2, 3);
        }

        [Test]
        public void TheStandInWalkersTakeTheirColorFromTheIdNotFromTheObjectName()
        {
            Begin();
            var view = _bootstrap.View;
            var player = view.Player;
            var before = player.GetComponentInChildren<StandInTint>().Color;

            player.name = "Renamed";
            view.FacePlayer(view.PlayerFacing == FieldDirection.Up ? FieldDirection.Down : FieldDirection.Up);

            Assert.That(player.GetComponentInChildren<StandInTint>().Color, Is.EqualTo(before), "renaming the player does not repaint it");

            Assert.That(FieldView.NpcStandInId("elder"), Is.EqualTo(FieldView.NpcNamePrefix + "elder"));
            Assert.That(
                FieldView.WalkerStandInColor(string.Empty, FieldView.PlayerStandInId),
                Is.EqualTo(StandInShapes.IdColor(FieldView.PlayerName, 0.55f, 0.9f)),
                "a walker without a visual id keeps the color it had when the color came from its object name");
            Assert.That(
                FieldView.WalkerStandInColor(null, FieldView.NpcStandInId("elder")),
                Is.EqualTo(StandInShapes.IdColor(FieldView.NpcNamePrefix + "elder", 0.55f, 0.9f)));
            Assert.That(
                FieldView.WalkerStandInColor("walker.hero", FieldView.PlayerStandInId),
                Is.EqualTo(StandInShapes.IdColor("walker.hero", 0.55f, 0.9f)),
                "a visual id comes first");
        }

        [Test]
        public void HoldingADirectionWalksCellByCellBetweenTheCells()
        {
            Begin();
            var view = _bootstrap.View;
            var seconds = _bootstrap.Look.WalkSeconds;

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Up), 0f);

            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2), "the game moves to the next cell at once");
            Assert.That(view.IsPlayerWalking, Is.True);
            Assert.That(view.Player.transform.localPosition, Is.EqualTo(view.CellPosition(2, 3)));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Up), seconds / 2f);

            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2), "no step is taken while walking");
            Assert.That(view.Player.transform.localPosition.y, Is.EqualTo(-2.5f * _bootstrap.Look.CellSize).Within(1e-4f));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Up), seconds / 2f);

            Assert.That(_bootstrap.Game.Y, Is.EqualTo(1), "the next step starts in the frame the last one ends");
            Assert.That(view.PlayerFacing, Is.EqualTo(FieldDirection.Up));
        }

        [Test]
        public void WallsStopThePlayerAndTurnIt()
        {
            Begin();

            Walk(FieldDirection.Left);
            Walk(FieldDirection.Left);

            Assert.That(_bootstrap.Game.X, Is.EqualTo(1));
            Assert.That(_bootstrap.Field.Facing, Is.EqualTo(FieldDirection.Left));
            Assert.That(_bootstrap.View.IsPlayerWalking, Is.False);
            Assert.That(_bootstrap.View.Player.transform.localPosition, Is.EqualTo(_bootstrap.View.CellPosition(1, 3)));

            Walk(FieldDirection.Down);
            Walk(FieldDirection.Down);

            Assert.That(_bootstrap.Game.Y, Is.EqualTo(4), "the wall below the bottom row stops the second step");
            Assert.That(_bootstrap.View.PlayerFacing, Is.EqualTo(FieldDirection.Down));
        }

        [Test]
        public void TalkingToAnNpcShowsItsLinesInTheMessageWindow()
        {
            Begin();
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Right);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2), "the elder stops the player");

            _bootstrap.Tick(FieldInput.Press(), 0f);

            Assert.That(_bootstrap.Field.RunningEvent, Is.Not.Null);
            Assert.That(_logs, Does.Contain("[Rpg] event 'elder-talk' started on map 'village'"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("elder.hello"));
            Assert.That(_bootstrap.Window.Flow.Line.SpeakerKey, Is.EqualTo("npc.elder"));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), LongSeconds);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2), "the player cannot walk away during the talk");

            PressUntil(() => _bootstrap.Window.Flow.HasLine && _bootstrap.Window.Flow.Line.LineKey == "elder.bye");
            PressUntil(() => _bootstrap.Field.RunningEvent == null);

            Assert.That(_logs, Does.Contain("[Rpg] event 'elder-talk' ended"));
            Assert.That(_bootstrap.Window.Runner, Is.Null);

            Walk(FieldDirection.Down);
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3), "the player walks again after the talk");
        }

        [Test]
        public void AChoiceInAnEventIsShownPickedWithUpAndDownAndLeadsToTheChosenBranch()
        {
            Begin();
            WalkToThePost();

            _bootstrap.Tick(FieldInput.Press(), 0f);

            Assert.That(_logs, Does.Contain("[Rpg] event 'post-ask' started on map 'village'"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("post.ask"));
            Assert.That(_bootstrap.IsChoosing, Is.False);

            PressUntil(() => _bootstrap.IsChoosing);

            Assert.That(_bootstrap.Choices, Is.InstanceOf<StandInChoiceView>(), "an empty prefab slot draws the core stand-in");
            var choices = (StandInChoiceView)_bootstrap.Choices;
            Assert.That(choices.IsVisible, Is.True);
            Assert.That(choices.Options, Is.EqualTo(new[] { "post.east", "post.west", "post.stay" }), "without a table the keys are shown");
            Assert.That(choices.Selected, Is.EqualTo(0));
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(0));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1));
            Assert.That(choices.Selected, Is.EqualTo(1));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), LongSeconds);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1), "holding the direction moves the choice once");

            _bootstrap.Tick(FieldInput.None, 0f);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(2));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            _bootstrap.Tick(FieldInput.None, 0f);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(0), "the last option wraps to the first");

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Up), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(2), "the first option wraps to the last");
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(0), "turning to the other direction counts as a new press");
            _bootstrap.Tick(FieldInput.None, 0f);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1));

            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Left), 0f);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Right), 0f);
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(1), "left and right do not move the choice");
            Assert.That(_bootstrap.Game.X, Is.EqualTo(6), "the player does not walk while choosing");
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2));
            Assert.That(_bootstrap.IsChoosing, Is.True);

            _bootstrap.Tick(FieldInput.Press(), 0f);

            Assert.That(_logs, Does.Contain("[Rpg] event 'post-ask' chose option 1 'post.west'"));
            Assert.That(_bootstrap.IsChoosing, Is.False);
            Assert.That(choices.IsVisible, Is.False);
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("post.went-west"), "the chosen branch is played");

            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            Assert.That(_logs, Does.Contain("[Rpg] event 'post-ask' ended"));
            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(0));
        }

        [Test]
        public void TheFirstOptionIsChosenWhenConfirmedAtOnce()
        {
            Begin();
            WalkToThePost();
            _bootstrap.Tick(FieldInput.Press(), 0f);
            PressUntil(() => _bootstrap.IsChoosing);

            _bootstrap.Tick(FieldInput.Press(), 0f);

            Assert.That(_logs, Does.Contain("[Rpg] event 'post-ask' chose option 0 'post.east'"));
            Assert.That(_bootstrap.Window.Flow.Line.LineKey, Is.EqualTo("post.went-east"));
            PressUntil(() => _bootstrap.Field.RunningEvent == null);
            Assert.That(_bootstrap.Choices.GetComponent<StandInChoiceView>().IsVisible, Is.False);
        }

        [Test]
        public void TheChoicesAreLookedUpAgainWhenTheTableChanges()
        {
            Begin();
            WalkToThePost();
            _bootstrap.Tick(FieldInput.Press(), 0f);
            PressUntil(() => _bootstrap.IsChoosing);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);

            var table = new StringTable(new Dictionary<string, string>
            {
                ["post.east"] = "East",
                ["post.west"] = "West",
                ["post.stay"] = "Stay",
            });
            _bootstrap.Use(new TextLookup(() => table));

            var choices = (StandInChoiceView)_bootstrap.Choices;
            Assert.That(choices.Options, Is.EqualTo(new[] { "East", "West", "Stay" }));
            Assert.That(choices.Selected, Is.EqualTo(1), "the pointed option stays");
        }

        [Test]
        public void HoldingADirectionThroughTheLineDoesNotMoveTheChoiceWhenItAppears()
        {
            Begin();
            WalkToThePost();
            _bootstrap.Tick(FieldInput.Press(), 0f);
            for (var i = 0; i < 4 && !_bootstrap.IsChoosing; i++)
            {
                _bootstrap.Tick(new FieldInput(FieldDirection.Down, true), 0f);
            }

            Assert.That(_bootstrap.IsChoosing, Is.True);
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Down), 0f);

            Assert.That(_bootstrap.SelectedOption, Is.EqualTo(0));
        }

        [Test]
        public void TheExitMovesToTheOtherMapAndLogsIt()
        {
            Begin();
            for (var i = 0; i < 5; i++)
            {
                Walk(FieldDirection.Right);
            }

            Assert.That(_bootstrap.Game.MapId, Is.EqualTo("meadow"));
            Assert.That(_logs, Does.Contain("[Rpg] entered map 'meadow' at (1, 1)"));

            var view = _bootstrap.View;
            Assert.That(view.MapId, Is.EqualTo("meadow"));
            Assert.That(view.TileCount, Is.EqualTo(10 * 3));
            Assert.That(view.FindNpc("elder"), Is.Null, "the village is taken down");
            Assert.That(view.IsPlayerWalking, Is.False, "the player is put at the entrance, not walked to it");
            Assert.That(view.Player.transform.localPosition, Is.EqualTo(view.CellPosition(1, 1)));
            Assert.That(view.PlayerFacing, Is.EqualTo(FieldDirection.Right), "the entrance turns the player");
            AssertCameraOver(1, 1);
        }

        [Test]
        public void AnEncounterIsLoggedAndWithoutABattleModeTheFieldGoesOn()
        {
            Begin();
            for (var i = 0; i < 5; i++)
            {
                Walk(FieldDirection.Right);
            }

            // 種 0 では、草地の 1 歩目は safeSteps の内で、2 歩目で出会う。
            Walk(FieldDirection.Right);
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            _bootstrap.Tick(FieldInput.Walk(FieldDirection.Right), LongSeconds);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Assert.That(_logs, Does.Contain("[Rpg] encounter with troop 'slimes' on map 'meadow' at (3, 1) after 2 steps"));
            Assert.That(_logs, Does.Contain("[Rpg] mode Field -> Battle"));

            _bootstrap.Tick(FieldInput.None, 0f);

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
            Assert.That(_logs, Has.Some.StartsWith("[Rpg] no battle mode is registered, so the battle with troop 'slimes'"));
            Assert.That(_logs, Does.Contain("[Rpg] mode Battle -> Field"));
        }

        [Test]
        public void ARegisteredBattleModeKeepsTheBattle()
        {
            _bootstrap.GameStarted += game => game.Modes.Register(new HeldMode(ModeKind.Battle));
            Begin();
            for (var i = 0; i < 7; i++)
            {
                Walk(FieldDirection.Right);
            }

            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Battle));
            Walk(FieldDirection.Right);
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Battle), "the game's battle mode ends the battle");
            Assert.That(_bootstrap.Game.X, Is.EqualTo(3), "the player does not walk during the battle");
        }

        [Test]
        public void OpeningAChestShowsItOpened()
        {
            Begin();
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Left);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(2), "the chest stops the player");

            _bootstrap.Tick(FieldInput.Press(), 0f);

            Assert.That(_bootstrap.Game.Money, Is.EqualTo(55));
            Assert.That(_bootstrap.View.FindChest("chest").name, Does.Contain("(opened)"));
            Assert.That(_logs, Does.Contain("[Rpg] opened chest 'chest' on map 'village' (money 5)"));
        }

        [Test]
        public void NpcsWalkTheirRouteInTheView()
        {
            Begin();

            _bootstrap.Tick(FieldInput.None, 1f);

            var view = _bootstrap.View;
            Assert.That(_bootstrap.Field.FindNpc("guard").X, Is.EqualTo(6));
            Assert.That(view.IsNpcWalking("guard"), Is.True);
            Assert.That(view.NpcFacing("guard"), Is.EqualTo(FieldDirection.Right));

            view.Animate(LongSeconds);

            Assert.That(view.IsNpcWalking("guard"), Is.False);
            Assert.That(view.FindNpc("guard").transform.localPosition, Is.EqualTo(view.CellPosition(6, 4)));
        }

        [Test]
        public void SetSpritesReplaceTheStandIns()
        {
            var texture = new Texture2D(4, 4);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            try
            {
                _bootstrap.Use(new Look(
                    tiles: new[] { new LookEntry<Sprite>("wall", sprite) },
                    walkers: new[] { new WalkerLookEntry("hero", sprite, null, null, null) },
                    chests: new[] { new ChestLookEntry("box", sprite, null) }));

                Begin();

                var view = _bootstrap.View;
                Assert.That(view.TileAt(0, 0).GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
                Assert.That(view.TileAt(1, 1).GetComponent<StandInTint>(), Is.Not.Null, "a floor without a sprite stays a stand-in");
                Assert.That(view.Player.GetComponentInChildren<SpriteRenderer>().sprite, Is.SameAs(sprite));
                Assert.That(view.FindChest("chest").GetComponent<SpriteRenderer>(), Is.Not.Null);
                Assert.That(view.FindNpc("elder").GetComponentInChildren<SpriteRenderer>(), Is.Null, "the elder has no sprite");

                Walk(FieldDirection.Left);
                Assert.That(
                    view.Player.GetComponentInChildren<SpriteRenderer>().sprite,
                    Is.SameAs(sprite),
                    "a walker without a sprite for the direction keeps the one facing down");
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void UsingALookAfterBeginAimsTheCameraAgain()
        {
            Begin();

            _bootstrap.Use(new Look(cellSize: 2f, viewHeight: 5f, cameraDistance: 4f));

            Assert.That(_camera.orthographicSize, Is.EqualTo(5f));
            Assert.That(_camera.transform.position.z, Is.EqualTo(-4f).Within(1e-4f));
        }

        [Test]
        public void DestroyingTheBootstrapUnfollowsTheCameraRig()
        {
            Begin();
            var rig = _bootstrap.Rig;
            Assert.That(rig.Snap(), Is.True, "the rig follows the player while the bootstrap lives");

            Object.DestroyImmediate(_bootstrap.gameObject);

            Assert.That(rig.Snap(), Is.False, "the rig no longer reads the broken view");
        }

        [Test]
        public void NewGameStartsOverAndHandsTheNewGame()
        {
            var started = new List<Game>();
            _bootstrap.GameStarted += started.Add;
            Begin();
            var first = _bootstrap.Game;
            Walk(FieldDirection.Up);

            _bootstrap.NewGame();

            Assert.That(started, Has.Count.EqualTo(2));
            Assert.That(_bootstrap.Game, Is.Not.SameAs(first));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(3));
            Assert.That(_bootstrap.View.Player.transform.localPosition, Is.EqualTo(_bootstrap.View.CellPosition(2, 3)));

            first.MoveTo("meadow", 1, 1);
            Assert.That(_bootstrap.View.MapId, Is.EqualTo("village"), "the old game no longer moves the view");
        }

        [Test]
        public void BeginRefusesAFieldCheckedAgainstAnotherContent()
        {
            var content = FieldPlayContent.ReadContent();
            var other = FieldPlayContent.ReadField(FieldPlayContent.ReadContent());

            Assert.Throws<ArgumentException>(() => _bootstrap.Begin(content, other));
            Assert.Throws<InvalidOperationException>(() => _bootstrap.Tick(FieldInput.None, 0f));
        }

        [Test]
        public void TheKitDataReadsAndStartsOnTheField()
        {
            var data = DataFiles.Create().WithResources();
            var content = Bootstrap.LoadContent(data);

            _bootstrap.Begin(content, Bootstrap.LoadField(content, data));

            Assert.That(_bootstrap.View.MapId, Is.EqualTo(content.Rules.Start.MapId));
            Assert.That(data[DataFiles.InputActionsFile], Is.Not.Null);
        }

        [Test]
        public void UseDataPutsTheFilesInTheSlots()
        {
            var members = new TextAsset(FieldPlayContent.Members) { name = "members" };
            var input = new TextAsset("{}") { name = "input" };
            var sounds = new TextAsset("{}") { name = "sounds" };
            var feedback = new TextAsset("{}") { name = "feedback" };
            var touch = new TextAsset("{}") { name = "touch-controls" };
            try
            {
                _bootstrap.UseData(DataFiles.Create()
                    .Set(DataFiles.InputActionsFile, input)
                    .Set(ContentFile.Members, members)
                    .Set(DataFiles.SoundsFile, sounds)
                    .Set(DataFiles.FeedbackFile, feedback)
                    .Set(DataFiles.TouchControlsFile, touch));

                var data = _bootstrap.Data;
                Assert.That(data[DataFiles.SoundsFile], Is.SameAs(sounds));
                Assert.That(data[DataFiles.FeedbackFile], Is.SameAs(feedback));
                Assert.That(data[DataFiles.TouchControlsFile], Is.SameAs(touch));
                Assert.That(data.Get(ContentFile.Members), Is.SameAs(members));
                Assert.That(data.Get(ContentFile.Rules), Is.Null);
                Assert.That(data.Get(FieldFile.Field), Is.Null);
                Assert.That(data[DataFiles.InputActionsFile], Is.SameAs(input));
                Assert.That(data.Source(ContentFile.Members).Name, Is.EqualTo("members"));
                Assert.That(data.Source(ContentFile.Rules).Found, Is.False);
                Assert.That(data.Source(ContentFile.Rules).Name, Is.EqualTo("Resources/Rpg/rules.json"));
                Assert.That(data.Source(FieldFile.Scripts).Name, Is.EqualTo("Resources/Rpg/field-scripts.json"));
            }
            finally
            {
                Object.DestroyImmediate(members);
                Object.DestroyImmediate(input);
                Object.DestroyImmediate(sounds);
                Object.DestroyImmediate(feedback);
                Object.DestroyImmediate(touch);
            }
        }

        private void Begin()
        {
            var content = FieldPlayContent.ReadContent();
            _bootstrap.Begin(content, FieldPlayContent.ReadField(content));
        }

        // 一歩を始めてから歩き終えるまで進める。
        private void Walk(FieldDirection direction)
        {
            _bootstrap.Tick(FieldInput.Walk(direction), 0f);
            _bootstrap.View.Animate(LongSeconds);
        }

        // 開始の (2, 3) から (6, 2) へ歩き、上の立て札に向く。
        private void WalkToThePost()
        {
            for (var i = 0; i < 4; i++)
            {
                Walk(FieldDirection.Right);
            }

            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.X, Is.EqualTo(6));
            Assert.That(_bootstrap.Game.Y, Is.EqualTo(2), "the post stops the player");
            Assert.That(_bootstrap.Field.Facing, Is.EqualTo(FieldDirection.Up));
        }

        // 文字送りの途中で押すと全文を見せるだけなので、送り終えるまで何度か押す。
        private void PressUntil(Func<bool> done)
        {
            for (var i = 0; i < 4 && !done(); i++)
            {
                _bootstrap.Tick(FieldInput.Press(), 0f);
            }

            Assert.That(done(), Is.True);
        }

        private void AssertCameraOver(int x, int y)
        {
            var cell = _bootstrap.View.CellPosition(x, y);
            var position = _camera.transform.position;
            Assert.That(position.x, Is.EqualTo(cell.x).Within(1e-4f));
            Assert.That(position.y, Is.EqualTo(cell.y).Within(1e-4f));
            Assert.That(position.z, Is.EqualTo(-_bootstrap.Look.CameraDistance).Within(1e-4f));
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            _logs.Add(condition);
        }

        // 戦闘の画面の代わり。入ったまま出ない。
        private sealed class HeldMode : IMode<ModeKind, Game>
        {
            public HeldMode(ModeKind kind)
            {
                Kind = kind;
            }

            public ModeKind Kind { get; }

            public void Enter(Game game)
            {
            }

            public void Leave(Game game)
            {
            }

            public void Tick(Game game, float deltaSeconds)
            {
            }
        }
    }
}
