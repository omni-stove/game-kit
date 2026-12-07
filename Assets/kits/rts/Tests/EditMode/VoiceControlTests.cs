using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using FactionSpec = Rts.Core.FactionSpec;
using Object = UnityEngine.Object;

namespace Rts.Tests
{
    // TestMatches の戦場に北の橋 (10, 2) を置き、キットの Resources/Rts/voice.json の日本語の文法で声の命令を流す。
    // 始めに青の作業員 (3, 4) がアルファ班、兵 (5) がブラボー班に入る。文言の表を渡さないテストでは、欄にキーがそのまま出る。
    public sealed class VoiceControlTests
    {
        // キットの文言の表 (strings.json) のキー。
        private const string _orderKeyPrefix = VoiceControl.HudKeyPrefix + VoiceHudKeys.OrderPrefixName;
        private const string _refusedKeyPrefix = VoiceControl.HudKeyPrefix + VoiceHudKeys.RefusedPrefixName;
        private const string _heardKeyPrefix = VoiceControl.HudKeyPrefix + VoiceHudKeys.HeardPrefixName;
        private const string _pushToTalkKey = VoiceControl.HudKeyPrefix + VoiceHudKeys.PushToTalkName;

        private static readonly Vector2 _screen = new Vector2(800f, 600f);
        private static readonly Cell _bridge = new Cell(10, 2);

        private readonly List<SubtitleSpeech> _spoken = new List<SubtitleSpeech>();

        private GameObject _host;
        private Camera _camera;
        private RenderTexture _target;
        private Bootstrap _bootstrap;
        private VoiceControl _voice;

        [SetUp]
        public void SetUp()
        {
            _spoken.Clear();
            SpeechFeed.Spoken += _spoken.Add;
            _target = new RenderTexture((int)_screen.x, (int)_screen.y, 16);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.targetTexture = _target;
            _host = new GameObject("Bootstrap");
            _bootstrap = _host.AddComponent<Bootstrap>();
            _bootstrap.Wire(_camera);
            _bootstrap.Begin(TestMatches.NewContent(new[]
            {
                new LandmarkSpec("north_bridge", _bridge, "きたのはし", new[] { "北の橋" }, "rts.landmark.north_bridge"),
            }));
            _voice = _host.AddComponent<VoiceControl>();
            _voice.Begin(_bootstrap, ShippedSpec(), new GameLanguage("ja"));
        }

        [TearDown]
        public void TearDown()
        {
            _voice.End();
            SpeechFeed.ClearSubscribers();
            if (_bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
            }

            _bootstrap.Minimap?.Dispose();
            Object.DestroyImmediate(_host);
            _camera.targetTexture = null;
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void TheStartingUnitsAreSplitIntoSquadsByTypeAndTheDigitsRecallThem()
        {
            var squads = _voice.Commander.Squads;

            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB }));
            Assert.That(squads.IdsOf(RtsVoiceSpec.BravoId), Is.EqualTo(new[] { TestMatches.BlueSoldier }));
            Assert.That(_bootstrap.Selection.GroupOf(1), Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB }));
            Assert.That(_bootstrap.Selection.GroupOf(2), Is.EqualTo(new[] { TestMatches.BlueSoldier }));
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
        }

        [Test]
        public void TheSquadNamesAndLandmarksAreTheVoiceCandidates()
        {
            var squads = _voice.Commander.Candidates.Get(VoiceSlots.Squad);
            var targets = _voice.Commander.Candidates.Get(VoiceSlots.Target);

            Assert.That(squads, Has.Some.Matches<VoiceCandidate>(c => c.Id == RtsVoiceSpec.BravoId));
            Assert.That(targets, Has.Some.Matches<VoiceCandidate>(c => c.Id == VoiceSlots.LandmarkPrefix + "north_bridge"));
        }

        [Test]
        public void ASpokenOrderMovesTheSquadToTheLandmarkAndShowsWhoGoesWhere()
        {
            var result = _voice.Hear("ブラボー、北の橋へ行け");

            Assert.That(result.IsAccepted, Is.True);
            Assert.That(result.SquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
            var view = (StandInVoiceView)_voice.View;
            Assert.That(view.Heard, Is.EqualTo("ブラボー、北の橋へ行け"));
            Assert.That(view.Line, Is.EqualTo(_orderKeyPrefix + VoiceSlots.MoveIntent));
            Assert.That(view.Refused, Is.False);

            _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);

            Assert.That(_bootstrap.Game.TryFindUnit(TestMatches.BlueSoldier, out var soldier), Is.True);
            Assert.That(soldier.CurrentOrder, Is.Not.Null);
            Assert.That(soldier.CurrentOrder.KindId, Is.EqualTo(BattleOrders.Move(default).KindId));
            Assert.That(soldier.CurrentOrder.Target.Point, Is.EqualTo(_bridge.Center));
        }

        [Test]
        public void TheOrderLineNamesTheSquadAndTheLandmarkFromTheStrings()
        {
            var table = new StringTable(new Dictionary<string, string>
            {
                { _orderKeyPrefix + VoiceSlots.MoveIntent, "{0} → {1}" },
                { "rts.squad.bravo", "ブラボー班" },
                { "rts.landmark.north_bridge", "北の橋" },
            });
            _bootstrap.Use(new TextLookup(() => table));

            _voice.Hear("ブラボー、北の橋へ行け");

            Assert.That(((StandInVoiceView)_voice.View).Line, Is.EqualTo("ブラボー班 → 北の橋"));
        }

        [Test]
        public void ADecidedOrderFlashesTheSquadAndTheLandmarkOnTheMapAndTheMinimap()
        {
            _voice.Hear("ブラボー、北の橋へ行け");

            Assert.That(_voice.Flash.IsActive, Is.True);
            Assert.That(_voice.Flash.Ids, Is.EqualTo(new[] { TestMatches.BlueSoldier }));
            Assert.That(_voice.Flash.Target, Is.EqualTo(_bridge.Center));
            Assert.That(_bootstrap.Stage.TryFindUnit(TestMatches.BlueSoldier, out var piece), Is.True);
            Assert.That(piece.Find(VoiceFlash.RingNamePrefix + TestMatches.BlueSoldier), Is.Not.Null);
            Assert.That(_voice.Flash.Mark, Is.Not.Null);

            _voice.Tick(0f);

            Assert.That(MinimapPixel(_bridge), Is.EqualTo((Color32)LookColors.DefaultVoiceFlash));
            Assert.That(_voice.Flash.Color, Is.EqualTo(_bootstrap.Look.Colors.VoiceFlash));

            _voice.Tick(VoiceControl.DefaultFlashSeconds + 0.1f);

            Assert.That(_voice.Flash.IsActive, Is.False);
            Assert.That(_voice.Flash.Mark, Is.Null);
            Assert.That(piece.Find(VoiceFlash.RingNamePrefix + TestMatches.BlueSoldier), Is.Null);
            Assert.That(MinimapPixel(_bridge), Is.EqualTo((Color32)LookColors.DefaultLandmark));
        }

        [Test]
        public void TheReplyIsSaidAsASubtitleAndShownInTheVoiceView()
        {
            _voice.Hear("ブラボー、北の橋へ行け");

            Assert.That(_spoken, Has.Count.EqualTo(1));
            Assert.That(_spoken[0].Speaker, Is.EqualTo("rts.squad.bravo"));
            Assert.That(_spoken[0].Text, Is.EqualTo(RtsVoiceSpec.DefaultAcceptedKey));
            Assert.That(((StandInVoiceView)_voice.View).Reply, Is.EqualTo(RtsVoiceSpec.DefaultAcceptedKey));
        }

        [Test]
        public void AnUnknownPhraseShowsTheReasonAndMovesNobody()
        {
            var result = _voice.Hear("今日の天気は");

            Assert.That(result.IsAccepted, Is.False);
            Assert.That(result.Refusal, Is.EqualTo(VoiceOrderRefusal.NotUnderstood));
            var view = (StandInVoiceView)_voice.View;
            Assert.That(view.Refused, Is.True);
            Assert.That(view.Line, Is.EqualTo(_refusedKeyPrefix + "notUnderstood"));
            Assert.That(_voice.Flash.IsActive, Is.False);
            Assert.That(_spoken[0].Text, Is.EqualTo(RtsVoiceSpec.DefaultRefusedKeyPrefix + "notUnderstood"));

            _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);

            foreach (var unit in _bootstrap.Game.Units)
            {
                Assert.That(unit.FactionId != FactionSpec.BlueId || unit.CurrentOrder == null, Is.True, "unit " + unit.Id);
            }
        }

        [TestCase(VoiceCommandOutcome.NoSpeech, "noSpeech")]
        [TestCase(VoiceCommandOutcome.NoGrammar, "noGrammar")]
        [TestCase(VoiceCommandOutcome.RecognizerUnavailable, "recognizerUnavailable")]
        [TestCase(VoiceCommandOutcome.RecognizerFailed, "recognizerFailed")]
        public void ASpeechThatNeverBecameAnOrderShowsWhy(VoiceCommandOutcome outcome, string reason)
        {
            var result = _voice.Handle(outcome, string.Empty, null);

            Assert.That(result, Is.Null);
            var view = (StandInVoiceView)_voice.View;
            Assert.That(view.Refused, Is.True);
            Assert.That(view.Line, Is.EqualTo(_heardKeyPrefix + reason));
        }

        [Test]
        public void ACancelledSpeechShowsNothing()
        {
            Assert.That(_voice.Handle(VoiceCommandOutcome.Cancelled, "x", null), Is.Null);
            Assert.That(((StandInVoiceView)_voice.View).Line, Is.Empty);
        }

        [Test]
        public void RegroupingWithCtrlAndADigitRegroupsTheSquad()
        {
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA }, false);
            var input = Idle();
            input.GroupModifier = true;
            input.Group = 2;
            _bootstrap.Tick(input, 0f);

            _voice.Tick(0f);

            var squads = _voice.Commander.Squads;
            Assert.That(squads.IdsOf(RtsVoiceSpec.BravoId), Is.EqualTo(new[] { TestMatches.BlueWorkerA }));
            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(new[] { TestMatches.BlueWorkerB }));
            Assert.That(_voice.Commander.LastSquadId, Is.EqualTo(RtsVoiceSpec.BravoId));
        }

        [Test]
        public void RegroupingADigitToTheSameUnitsAsBeforeStillBringsTheSquadBack()
        {
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA }, false);
            var input = Idle();
            input.GroupModifier = true;
            input.Group = 2;
            _bootstrap.Tick(input, 0f);
            _voice.Tick(0f);

            Assert.That(_bootstrap.Selection.GroupOf(1), Is.EqualTo(new[] { TestMatches.BlueWorkerB }));

            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB }, false);
            input = Idle();
            input.GroupModifier = true;
            input.Group = 1;
            _bootstrap.Tick(input, 0f);
            _voice.Tick(0f);

            var squads = _voice.Commander.Squads;
            Assert.That(squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB }));
            Assert.That(squads.IdsOf(RtsVoiceSpec.BravoId), Is.Empty);
        }

        [Test]
        public void SelectingASquadMakesItTheLastSquad()
        {
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);

            Assert.That(_voice.Commander.LastSquadId, Is.EqualTo(RtsVoiceSpec.BravoId));

            _bootstrap.Selection.SelectBuilding(TestMatches.BlueBaseId);

            Assert.That(_voice.Commander.LastBuildingId, Is.EqualTo(TestMatches.BlueBaseId));
        }

        [Test]
        public void ANewGameRegistersTheNewMatch()
        {
            var before = _voice.Commander;

            _bootstrap.NewGame();

            Assert.That(_voice.Commander, Is.Not.SameAs(before));
            Assert.That(_voice.Commander.Game, Is.SameAs(_bootstrap.Game));
            Assert.That(_voice.Commander.Squads.IdsOf(RtsVoiceSpec.BravoId), Is.EqualTo(new[] { TestMatches.BlueSoldier }));
            Assert.That(_voice.Hear("ブラボー、北の橋へ行け").IsAccepted, Is.True);
        }

        [Test]
        public void AnEndedMatchTakesNoOrders()
        {
            Assert.That(_bootstrap.Game.TryFindBuilding(TestMatches.RedBaseId, out var redBase), Is.True);
            _bootstrap.Game.Damage(redBase.Id, redBase.Spec.MaxHealth);
            _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);
            Assert.That(_bootstrap.Game.Ended, Is.True);

            var result = _voice.Hear("ブラボー、北の橋へ行け");

            Assert.That(result, Is.Null);
            Assert.That(((StandInVoiceView)_voice.View).Line, Is.EqualTo(_heardKeyPrefix + VoiceHeard.MatchEndedKey));
        }

        [Test]
        public void ThePushToTalkHintNamesTheKeyOfTheVoiceInput()
        {
            var input = _host.AddComponent<VoiceCommandInput>();
            input.Store = new VoiceCommandSettingsStore("Rts.Tests.VoiceControl." + System.Guid.NewGuid().ToString("N"));
            input.ApplySettings(VoiceCommandSettings.Default.WithLanguageCode("ja"));
            var table = new StringTable(new Dictionary<string, string>
            {
                { _pushToTalkKey, "{0} を押して話す" },
            });
            _bootstrap.Use(new TextLookup(() => table));
            _voice.End();

            _voice.Begin(_bootstrap, ShippedSpec(), new GameLanguage("ja"), input);
            _voice.Tick(0f);

            Assert.That(((StandInVoiceView)_voice.View).Hint, Is.EqualTo("V を押して話す"));
            Assert.That(_voice.Listening, Is.EqualTo(VoiceListening.Idle));
            Assert.That(((StandInVoiceView)_voice.View).Listening, Is.EqualTo(VoiceListening.Idle));
        }

        [Test]
        public void WithoutAVoiceInputNothingIsHeard()
        {
            _voice.Tick(0f);

            Assert.That(_voice.VoiceInput, Is.Null);
            Assert.That(_voice.Listening, Is.EqualTo(VoiceListening.Idle));
        }

        [Test]
        public void TheReplyClipsKeepTheFieldNameSavedInScenes()
        {
            var field = typeof(VoiceControl).GetField("_replyClips", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            Assert.That(field, Is.Not.Null);
            Assert.That(field.FieldType, Is.EqualTo(typeof(List<SpeechClip>)));
            Assert.That(field.IsDefined(typeof(SerializeField), false), Is.True);
        }

        [Test]
        public void AVoiceSpecWithoutThePlayersLanguageLeavesVoiceOff()
        {
            _voice.End();
            _voice.Begin(_bootstrap, RtsVoiceSpec.Default, new GameLanguage("ja"));

            Assert.That(_voice.Commander, Is.Null);
            Assert.That(_voice.Hear("ブラボー、北の橋へ行け"), Is.Null);
        }

        [Test]
        public void AProducedUnitJoinsTheSquadOfItsTypeAndItsDigit()
        {
            var game = _bootstrap.Game;
            Assert.That(
                _bootstrap.Match.Economy.Produce(game, FactionSpec.BlueId, TestMatches.BlueBaseId, UnitSpec.WorkerId),
                Is.EqualTo(EconomyRefusal.None));
            var before = game.Units.Count;
            _bootstrap.Selection.SelectBuilding(TestMatches.BlueBaseId);

            for (var i = 0; i < 2000 && game.Units.Count == before; i++)
            {
                _bootstrap.Tick(Idle(), game.TickSeconds);
            }

            Assert.That(game.Units.Count, Is.EqualTo(before + 1), "the worker was made");
            var made = game.Units[game.Units.Count - 1].Id;
            var alpha = new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB, made };
            Assert.That(_voice.Commander.Squads.IdsOf(RtsVoiceSpec.AlphaId), Is.EqualTo(alpha));
            Assert.That(_bootstrap.Selection.GroupOf(1), Is.EqualTo(alpha));
            Assert.That(_bootstrap.Selection.BuildingId, Is.EqualTo(TestMatches.BlueBaseId), "what the player had selected stays selected");
            Assert.That(_bootstrap.Selection.Units, Is.Empty);
            Assert.That(_voice.Commander.LastSquadId, Is.Null, "joining a squad is not choosing it");
        }

        [Test]
        public void AUnitOfANewTypeTakesTheFirstEmptySquad()
        {
            var game = _bootstrap.Game;
            var rider = game.SpawnUnit(UnitSpec.RiderId, FactionSpec.BlueId, new System.Numerics.Vector2(5.5f, 5.5f));
            var red = game.SpawnUnit(UnitSpec.SoldierId, FactionSpec.RedId, new System.Numerics.Vector2(12.5f, 5.5f));

            Assert.That(_voice.Groups.Enlist(game, rider.Id), Is.EqualTo(RtsVoiceSpec.CharlieId));
            Assert.That(_bootstrap.Selection.GroupOf(3), Is.EqualTo(new[] { rider.Id }));
            Assert.That(_voice.Groups.Enlist(game, rider.Id), Is.Null, "a unit already in a squad stays where it is");
            Assert.That(_voice.Groups.Enlist(game, red.Id), Is.Null, "the enemy's units are not the player's squads");
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
        }

        private static RtsVoiceSpec ShippedSpec()
        {
            var asset = Resources.Load<TextAsset>(KitDataPaths.PathIn(ResourcePaths.Folder, RtsVoiceJson.ResourceName));
            Assert.That(asset, Is.Not.Null, "Resources/Rts/voice");
            return VoiceControl.ReadSpec(asset, TestMatches.NewContent());
        }

        private Color32 MinimapPixel(Cell cell)
        {
            var texture = _bootstrap.Minimap.Texture;
            return texture.GetPixels32()[MinimapPaint.PixelIndex(texture.width, texture.height, cell)];
        }

        private FrameInput Idle()
        {
            return new FrameInput { ScreenSize = _screen, Pointer = new Vector2(400f, 300f) };
        }
    }
}
