using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Rpg.Tests
{
    // キットの Resources/Rpg の冒険を Play と同じ Tick で進め、出来事ごとに鳴るキー・場面ごとの曲・ポーズの間の進みを確かめる。
    // EditMode では Awake が呼ばれず KitHost も用意されないので、ポーズを見るテストだけテストの中で KitHost を Prepare して渡す。
    public sealed class PresentationTests
    {
        private const string Prefix = "Rpg.Tests.Presentation";

        // 1 マスを歩き終えるのに足りる秒数
        private const float LongSeconds = 100f;

        // 戦闘の出来事を 1 つずつ見せる細かさ。1 つの Tick で 2 つの出来事を始めないよう、出来事の間の秒数より短くする。
        private const float FineSeconds = 0.02f;
        private const int MaxSteps = 20000;

        // 洞くつで戦ってきた分の経験値。番人に勝てるレベルまで上げる。
        private const long CaveExperience = 300;

        private readonly List<Object> _objects = new List<Object>();
        private readonly List<string> _played = new List<string>();
        private DataFileSet _data;
        private Camera _camera;
        private Bootstrap _bootstrap;
        private Adventure _adventure;
        private Controls _controls;
        private KitHost _host;
        private int _lastVoice;
        private double _clock;

        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _data = DataFiles.Create().WithResources();
            _camera = New("Camera").AddComponent<Camera>();
            _played.Clear();
            _lastVoice = SoundPlay.NoVoice;
            _clock = 0.0;
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                _host.Settle();
            }

            for (var i = _objects.Count - 1; i >= 0; i--)
            {
                if (_objects[i] != null)
                {
                    Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
            _controls?.Dispose();
            _controls = null;
            _host = null;
            DeleteSaved();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheShippedSoundsHoldEveryKeyWithTheClipOfTheSameId()
        {
            var sounds = _data[DataFiles.SoundsFile];
            Assert.That(sounds, Is.Not.Null);
            var spec = SoundJson.Parse(sounds.text, sounds.name);

            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            foreach (var entry in spec.Sounds)
            {
                Assert.That(entry.Clips, Is.EqualTo(new[] { entry.Key }), entry.Key);
            }

            foreach (var repeated in new[] { SoundKeys.Footstep, SoundKeys.Cursor, SoundKeys.Hit })
            {
                var entry = spec.Find(repeated);
                Assert.That(entry.HasVoiceLimit, Is.True, repeated + " is capped");
                Assert.That(entry.MinIntervalSeconds, Is.GreaterThan(0f), repeated + " is thinned");
            }
        }

        [Test]
        public void TheShippedFeedbackOnlyRumblesOnHitsDefeatsAndEncounters()
        {
            var feedback = _data[DataFiles.FeedbackFile];
            Assert.That(feedback, Is.Not.Null);

            var spec = FeedbackJson.Parse(feedback.text, feedback.name);

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(FeedbackKeys.All));
            foreach (var entry in spec.Feedbacks)
            {
                Assert.That(entry.HasRumble, Is.True, entry.Key);
                Assert.That(entry.HasHitStop, Is.False, entry.Key + " has no hit stop");
                Assert.That(entry.HasSound, Is.False, entry.Key + " leaves the sound to the sound keys");
            }

            Assert.That((Bootstrap.HostParts & KitHostParts.HitStop) == 0, Is.True, "the kit host does not allow hit stops");
        }

        [Test]
        public void TheTouchControlsDriveTheWalkAndTheListActions()
        {
            var touch = _data[DataFiles.TouchControlsFile];
            Assert.That(touch, Is.Not.Null);
            var spec = TouchControlsJson.Parse(touch.text, touch.name);
            _controls = Controls.Load(_data[DataFiles.InputActionsFile].text);

            Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { Controls.MoveAction }));
            Assert.That(spec.Buttons.Select(b => b.Action), Is.EquivalentTo(new[]
            {
                Controls.ConfirmAction, ScreenControls.CancelAction, ScreenControls.UpAction, ScreenControls.DownAction,
            }));

            // 歩く入力に無いアクションは、一覧を選ぶ入力と同じパッドのボタンを直に指す。
            foreach (var stick in spec.Sticks)
            {
                Assert.That(stick.ControlPath != null || _controls.Actions.FindAction(stick.Action) != null, Is.True, stick.Id);
            }

            foreach (var button in spec.Buttons)
            {
                Assert.That(button.ControlPath != null || _controls.Actions.FindAction(button.Action) != null, Is.True, button.Id);
            }
        }

        [Test]
        public void EachEventPlaysItsKey()
        {
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _objects.Add(catalog);
            var clips = new List<LookEntry<AudioClip>>();
            foreach (var key in SoundKeys.All)
            {
                var clip = AudioClip.Create(key, 441, 1, 44100, false);
                _objects.Add(clip);
                clips.Add(new LookEntry<AudioClip>(key, clip));
            }

            catalog.Clips = clips;
            NewSession(null, catalog);
            Assert.That(_adventure.Battle.Sounds, Is.SameAs(_bootstrap.Sounds), "the field, the menu and the battle share one player");
            Assert.That(_adventure.Menu.Sounds, Is.SameAs(_bootstrap.Sounds));

            Screen(ScreenCommand.Confirm);
            AssertLast(SoundKeys.Confirm);

            Walk(FieldDirection.Up);
            AssertLast(SoundKeys.Footstep);

            Screen(ScreenCommand.Cancel);
            Screen(ScreenCommand.Down);
            AssertLast(SoundKeys.Cursor);
            Screen(ScreenCommand.Cancel);
            AssertLast(SoundKeys.Cancel);

            // (3, 3) から (1, 2) へ歩き、上の宝箱に当たってから開ける。
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Left);
            Walk(FieldDirection.Left);
            Walk(FieldDirection.Up);
            AssertLast(SoundKeys.Bump);
            Press();
            AssertLast(SoundKeys.Chest);

            GoBeforeTheGuardian();
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.AddExperience(CaveExperience);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);
            AssertLast(SoundKeys.Encounter);

            var screen = _adventure.Battle;
            for (var step = 0; step < MaxSteps && screen.Phase != BattlePhase.Result; step++)
            {
                Tick(FieldInput.None, screen.Phase == BattlePhase.Playing ? (ScreenCommand?)null : ScreenCommand.Confirm, FineSeconds);
            }

            Assert.That(screen.Phase, Is.EqualTo(BattlePhase.Result));
            Assert.That(_played, Does.Contain(SoundKeys.Attack));
            Assert.That(_played, Does.Contain(SoundKeys.Hit));
            Assert.That(_played, Does.Contain(SoundKeys.Defeat));
            Assert.That(_played, Does.Contain(SoundKeys.Victory));

            Screen(ScreenCommand.Confirm);
            AssertLast(SoundKeys.Confirm);

            // 勝った後の台詞を送り終えるとクリアの画面が開く。開くときには鳴らさないので、最後は台詞を送った音になる。
            PressUntil(() => _adventure.Page == SystemPage.Cleared);
            AssertLast(SoundKeys.Advance);
        }

        [Test]
        public void WithoutClipsTheKeysAreKnownAndNothingIsPlayed()
        {
            NewSession(null, null);

            Screen(ScreenCommand.Confirm);
            Walk(FieldDirection.Up);

            var last = _bootstrap.Sounds.LastPlay;
            Assert.That(last.Key, Is.EqualTo(SoundKeys.Footstep));
            Assert.That(last.Outcome, Is.EqualTo(SoundOutcome.NoClip), "a known key without a clip is skipped without a warning");
        }

        [Test]
        public void TheMusicFollowsTheTitleTheMapsTheBattleAndTheEnd()
        {
            NewSession(null, null);
            var music = _bootstrap.Music;
            Assert.That(music, Is.Not.Null);
            Assert.That(_adventure.Battle.Music, Is.SameAs(music));
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Menu), "the title");

            Screen(ScreenCommand.Confirm);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Match));
            Assert.That(music.Area, Is.EqualTo("rpg.map.village"), "the map's visualId is the area");

            // (3, 4) から東の出口 (9, 4) まで歩き、草原へ移る。
            for (var i = 0; i < 6; i++)
            {
                Walk(FieldDirection.Right);
            }

            Assert.That(_bootstrap.Game.MapId, Is.EqualTo("meadow"));
            Assert.That(music.Area, Is.EqualTo("rpg.map.meadow"));

            GoBeforeTheGuardian();
            Assert.That(music.Area, Is.EqualTo("rpg.map.depths"));
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.AddExperience(CaveExperience);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Match));
            Assert.That(music.Area, Is.EqualTo(Bootstrap.DefaultBattleMusicArea));

            PlayToTheResult();
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Victory));

            Screen(ScreenCommand.Confirm);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Match));
            Assert.That(music.Area, Is.EqualTo("rpg.map.depths"), "back to the map's music after the battle");

            PressUntil(() => _adventure.Page == SystemPage.Cleared);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.MatchEnd));

            Screen(ScreenCommand.Confirm);
            Assert.That(music.Cue, Is.EqualTo(MusicCue.Menu));
        }

        [Test]
        public void AWipedOutPartyPlaysTheDefeatMusic()
        {
            NewSession(null, null);
            Screen(ScreenCommand.Confirm);
            GoBeforeTheGuardian();
            foreach (var member in _bootstrap.Game.Party.Members)
            {
                member.SetHp(1);
            }

            Press();
            PressUntil(() => _bootstrap.Game.Modes.Current == ModeKind.Battle);
            PlayToTheResult();
            Screen(ScreenCommand.Confirm);

            Assert.That(_adventure.Page, Is.EqualTo(SystemPage.GameOver));
            Assert.That(_bootstrap.Music.Cue, Is.EqualTo(MusicCue.Defeat));
        }

        [Test]
        public void WhilePausedTheFieldStandsStillAndThePressThatClosedItIsDropped()
        {
            NewSession(PrepareHost(), null);
            Screen(ScreenCommand.Confirm);
            Assert.That(_host.PauseMenu.Open(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.True);

            _adventure.Tick(FieldInput.Walk(FieldDirection.Up), ScreenCommand.Cancel, LongSeconds);
            _bootstrap.View.Animate(LongSeconds);

            Assert.That(_bootstrap.Game.Y, Is.EqualTo(4), "the player does not walk while paused");
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field), "Esc does not open the menu under the pause");

            Assert.That(_host.PauseMenu.Close(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);

            Screen(ScreenCommand.Cancel);
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field), "the Esc that closed the pause is not carried over");

            Screen(ScreenCommand.Cancel);
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Menu));
        }

        [Test]
        public void WhilePausedTheBattleDoesNotPlayOn()
        {
            NewSession(PrepareHost(), null);
            Screen(ScreenCommand.Confirm);
            Assert.That(_bootstrap.Game.StartBattle("slimes"), Is.EqualTo(ModeSwitchResult.Switched));
            var screen = _adventure.Battle;
            for (var step = 0; step < 50 && screen.Phase != BattlePhase.Playing; step++)
            {
                Screen(ScreenCommand.Confirm);
            }

            Assert.That(screen.Phase, Is.EqualTo(BattlePhase.Playing));
            var current = screen.Playback.Current;
            var pending = screen.Playback.Pending;
            Assert.That(_host.PauseMenu.Open(), Is.True);

            for (var i = 0; i < 10; i++)
            {
                _adventure.Tick(FieldInput.None, ScreenCommand.Confirm, LongSeconds);
            }

            Assert.That(screen.Phase, Is.EqualTo(BattlePhase.Playing));
            Assert.That(screen.Playback.Current, Is.SameAs(current));
            Assert.That(screen.Playback.Pending, Is.EqualTo(pending));

            _host.PauseMenu.Close();
            _adventure.Tick(FieldInput.None, null, LongSeconds);

            Assert.That(screen.Playback.Current != current || screen.Playback.Pending != pending || screen.Phase != BattlePhase.Playing, Is.True, "it plays on after the pause");
        }

        [Test]
        public void TheMenuOpensTheSettingsAndComesBackToTheSameRow()
        {
            NewSession(PrepareHost(), null);
            Screen(ScreenCommand.Confirm);
            Screen(ScreenCommand.Cancel);

            var menu = _adventure.Menu;
            Assert.That(menu.RowIds, Is.EqualTo(new[] { MenuScreen.StatusRow, MenuScreen.GearRow, MenuScreen.ItemsRow, MenuScreen.SettingsRow, MenuScreen.CloseRow }));

            Pick(MenuScreen.SettingsRow);

            Assert.That(_host.IsPaused, Is.True);
            Assert.That(menu.Page, Is.EqualTo(MenuPage.Top));

            _host.PauseMenu.Close();
            Screen(ScreenCommand.Confirm);
            Assert.That(_host.IsPaused, Is.False, "the press that closed the settings does not open them again");
            Assert.That(menu.SelectedId, Is.EqualTo(MenuScreen.SettingsRow));

            Screen(ScreenCommand.Cancel);
            Assert.That(_bootstrap.Game.Modes.Current, Is.EqualTo(ModeKind.Field));
        }

        [Test]
        public void WithoutAKitHostTheMenuHasNoSettingsRow()
        {
            NewSession(null, null);
            Screen(ScreenCommand.Confirm);
            Screen(ScreenCommand.Cancel);

            Assert.That(_adventure.Menu.RowIds, Does.Not.Contain(MenuScreen.SettingsRow));
            Assert.That(_bootstrap.OpenSettings(), Is.False);
            Assert.That(_bootstrap.IsPaused, Is.False);
        }

        [Test]
        public void ANewGameClosesThePause()
        {
            NewSession(PrepareHost(), null);
            Screen(ScreenCommand.Confirm);
            Assert.That(_host.PauseMenu.Open(), Is.True);

            _bootstrap.NewGame();

            Assert.That(_host.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(_timeScaleBefore), "time does not stay stopped");
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        private GameObject New(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }

        private KitHost PrepareHost()
        {
            _controls = Controls.Load(_data[DataFiles.InputActionsFile].text);
            var host = New("Rpg").AddComponent<KitHost>();
            host.HasTouchscreen = () => false;
            host.ResourceReader = _ => null;
            host.Prepare(new KitHostOptions(Prefix, _controls.Actions, Controls.MapName, parts: KitHostParts.PauseMenu | KitHostParts.AutoPause));
            _host = host;
            return host;
        }

        // Awake の後と同じく、ブートストラップを Begin し、KitHost を渡してから冒険を Begin してタイトルを出す。
        private void NewSession(KitHost host, SoundCatalog catalog)
        {
            var go = host != null ? host.gameObject : New("Rpg");
            _bootstrap = go.AddComponent<Bootstrap>();
            _adventure = go.AddComponent<Adventure>();
            _bootstrap.Wire(null, null, _camera);
            _bootstrap.SoundCatalog = catalog;
            var content = Bootstrap.LoadContent(_data);
            var field = Bootstrap.LoadField(content, _data);
            _bootstrap.Begin(content, field);

            // 止まらない時間は EditMode で進まないので、呼ぶたびに進め、間引きで音を落とさない。
            _bootstrap.Sounds.Clock = () => _clock += 1.0;
            if (host != null)
            {
                _bootstrap.Use(host);
            }

            _adventure.UseSaves(new StorySaveSlots(new MemoryStorage(), StorySaveSlotFiles.ReadSpec(_data[DataFiles.SaveSlotsFile].text, _data[DataFiles.SaveSlotsFile].name)));
            _adventure.Begin(Adventure.LoadMenu(content, field, _data));
        }

        private void Tick(FieldInput field, ScreenCommand? screen, float deltaSeconds)
        {
            _adventure.Tick(field, screen, deltaSeconds);
            var last = _bootstrap.Sounds.LastPlay;
            if (last.Played && last.Voice != _lastVoice)
            {
                _lastVoice = last.Voice;
                _played.Add(last.Key);
            }
        }

        private void AssertLast(string key)
        {
            Assert.That(_played, Is.Not.Empty);
            Assert.That(_played[_played.Count - 1], Is.EqualTo(key));
        }

        private void Walk(FieldDirection direction)
        {
            Tick(FieldInput.Walk(direction), null, 0f);
            _bootstrap.View.Animate(LongSeconds);
        }

        private void Press()
        {
            Tick(FieldInput.Press(), null, 0f);
        }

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
            Tick(FieldInput.None, command, 0f);
        }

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

        // 草原と洞くつは出会いがあるので飛ばし、最奥の入口から番人の前まで歩く。
        private void GoBeforeTheGuardian()
        {
            Assert.That(_bootstrap.Field.Warp("depths", "stairs"), Is.True);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Walk(FieldDirection.Up);
            Assert.That(_bootstrap.Game.MapId, Is.EqualTo("depths"));
        }

        private void PlayToTheResult()
        {
            var screen = _adventure.Battle;
            for (var step = 0; step < MaxSteps && screen.Phase != BattlePhase.Result; step++)
            {
                Tick(FieldInput.None, screen.Phase == BattlePhase.Playing ? (ScreenCommand?)null : ScreenCommand.Confirm, 1f);
            }

            Assert.That(screen.Phase, Is.EqualTo(BattlePhase.Result));
        }
    }
}
