using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    // 本物の設定を書き換えないよう、KitHost はテスト用の保存先の頭で先に用意し、時間と音量と操作の設定は終わりに戻す。
    // EditMode では Awake が呼ばれないので、Begin に内容と入力を渡して始め、Tick に操作と経過秒を渡して進める。
    public sealed class BootstrapHostTests
    {
        private const string Prefix = "Tactics.Tests.BootstrapHost";

        // 歩きを 1 回で見せ終えるのに足りる秒数。
        private const float LongSeconds = 100f;

        private const string FighterId = "fighter";
        private const string FrailId = "frail";

        private const KitHostParts Parts = KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.Music | KitHostParts.PauseMenu;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<string> _cued = new List<string>();
        private Bootstrap _bootstrap;
        private KitHost _host;
        private Controls _controls;
        private float _timeScaleBefore;
        private float _fixedDeltaTimeBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _fixedDeltaTimeBefore = Time.fixedDeltaTime;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _bootstrap = new GameObject("Tactics").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, camera);
            _bootstrap.Cued += _cued.Add;

            _host = _bootstrap.GetComponent<KitHost>();
            _host.HasTouchscreen = () => false;

            // 空のカタログを渡し、プロジェクトの Resources に置かれたクリップを鳴らさずにキーだけを確かめる。
            var catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _made.Add(catalog);
            _bootstrap.UseCatalogs(catalog, null);

            _controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text, ShippedContent().Rules);
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
            }

            if (_bootstrap != null && _bootstrap.Stage != null)
            {
                _made.Add(_bootstrap.Stage.gameObject);
            }

            TestGames.Destroy(_made);
            _made.Clear();
            _cued.Clear();
            _controls.Dispose();
            DeleteSaved();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            Time.fixedDeltaTime = _fixedDeltaTimeBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void TheHostIsOnTheBootstrapAndUsesTheKitsNameForItsSettings()
        {
            Assert.That(_host, Is.Not.Null, "adding the bootstrap adds the kit host");

            var options = Bootstrap.HostOptions(_controls);

            Assert.That(Bootstrap.SettingsKeyPrefix, Is.EqualTo("Tactics"));
            Assert.That(options.KeyPrefix, Is.EqualTo(Bootstrap.SettingsKeyPrefix));
            Assert.That(options.Actions, Is.SameAs(_controls.Actions));
            Assert.That(options.MapName, Is.EqualTo(Controls.MapName));
            Assert.That(options.Pause, Is.SameAs(_controls.Pause));
            Assert.That(options.Parts, Is.EqualTo(KitHostParts.All));
            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.HostOptions(null));
        }

        [Test]
        public void BeginningHandsTheKitDataToThePreparedParts()
        {
            Prepare(Parts);

            _bootstrap.Begin(ShippedContent(), _controls);

            Assert.That(_bootstrap.Host, Is.SameAs(_host));
            Assert.That(_bootstrap.Controls, Is.SameAs(_controls));
            Assert.That(_host.enabled, Is.False, "the bootstrap decides when Escape and Start pause");
            Assert.That(_host.Sounds.Spec, Is.SameAs(_bootstrap.SoundSpec));
            Assert.That(_host.Sounds.Catalog, Is.SameAs(_bootstrap.SoundCatalog));
            Assert.That(_host.Feedback.Spec, Is.SameAs(_bootstrap.FeedbackSpec));
            Assert.That(_bootstrap.SoundSpec.Sounds.Select(s => s.Key), Is.EquivalentTo(SoundKeys.All));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void WithoutInputTheHostIsLeftAlone()
        {
            _bootstrap.Begin(ShippedContent());

            Assert.That(_host.IsPrepared, Is.False);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.TogglePause(), Is.False);
            Assert.That(_cued, Is.EqualTo(new[] { SoundKeys.TurnStarted }), "the keys are still cued for the game's own use");
        }

        [Test]
        public void EachEventCuesItsKey()
        {
            Prepare(Parts);
            _bootstrap.Begin(Duel(FighterId, FrailId), _controls);
            var sounds = _host.Sounds;
            Assert.That(_cued, Is.EqualTo(new[] { SoundKeys.TurnStarted }));
            Assert.That(sounds.LastPlay.Key, Is.EqualTo(SoundKeys.TurnStarted));

            _bootstrap.Tick(Command.Confirm, false, 0f);
            _bootstrap.Tick(Command.Move(1, 0), false, 0f);
            _bootstrap.Tick(Command.Move(1, 0), false, 0f);
            Assert.That(sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Cursor));

            // 歩いた先で攻撃の相手にカーソルが移る。決着までの攻撃・撃破・勝ちは、歩き終えてから鳴る。
            _bootstrap.Tick(Command.Confirm, false, 0f);
            _bootstrap.Tick(Command.Confirm, false, 0f);
            Assert.That(sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Confirm));
            _bootstrap.Tick(null, false, LongSeconds);

            Assert.That(_cued, Is.EqualTo(new[]
            {
                SoundKeys.TurnStarted,
                SoundKeys.Confirm,
                SoundKeys.Cursor,
                SoundKeys.Cursor,
                SoundKeys.Move,
                SoundKeys.Cursor,
                SoundKeys.Confirm,
                SoundKeys.Confirm,
                SoundKeys.Attack,
                SoundKeys.Hit,
                SoundKeys.Killed,
                SoundKeys.Won,
            }));

            // 勝ちは feedback.json の行の sound から鳴る。
            Assert.That(sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Won));
            Assert.That(sounds.LastPlay.Outcome, Is.EqualTo(SoundOutcome.NoClip), "an empty catalog plays nothing and warns of nothing");
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Victory));
        }

        [Test]
        public void CancellingCuesTheCancelKey()
        {
            Prepare(Parts);
            _bootstrap.Begin(ShippedContent(), _controls);
            _bootstrap.Tick(Command.Confirm, false, 0f);
            _cued.Clear();

            _bootstrap.Tick(Command.Cancel, false, 0f);

            Assert.That(_cued, Is.EqualTo(new[] { SoundKeys.Cancel }));
            Assert.That(_host.Sounds.LastPlay.Key, Is.EqualTo(SoundKeys.Cancel));

            _bootstrap.Tick(Command.Cancel, false, 0f);

            Assert.That(_cued, Is.EqualTo(new[] { SoundKeys.Cancel }), "nothing was cancelled, so nothing is cued");
        }

        [Test]
        public void EscapeCancelsAChosenUnitAndPausesWhenNothingIsChosen()
        {
            Prepare(Parts);
            _bootstrap.Begin(ShippedContent(), _controls);
            var commander = _bootstrap.Commander;
            _bootstrap.Tick(Command.Confirm, false, 0f);
            Assert.That(commander.Mode, Is.EqualTo(CommanderMode.ChooseMove));

            // Escape は Cancel と Pause の両方を押す。
            _bootstrap.Tick(Command.Cancel, false, true, 0f);

            Assert.That(commander.Mode, Is.EqualTo(CommanderMode.Browse));
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.Tick(Command.Cancel, false, true, 0f);

            Assert.That(_bootstrap.IsPaused, Is.True);
        }

        [Test]
        public void StartPausesDuringPlayAndRestartsAfterTheOutcome()
        {
            Prepare(Parts);

            // 1 ターンで時間切れにして、敵フェーズを回し切ると負けで決着するようにする。
            var shipped = ShippedContent();
            _bootstrap.Begin(WithRules(shipped, new RulesSpec(turnLimit: 1, enemyStepSeconds: 0f)), _controls);
            var first = _bootstrap.Game;

            // パッドの Start は Restart と Pause の両方を押す。
            _bootstrap.Tick(null, true, true, 0f);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Game, Is.SameAs(first));

            _bootstrap.Tick(null, true, true, 0f);
            Assert.That(_bootstrap.IsPaused, Is.False, "without a pause screen, Start closes it again");

            _bootstrap.Tick(Command.EndTurn, false, 0f);
            Assert.That(first.Phase, Is.EqualTo(Phase.Player), "the press right after closing is dropped");
            _bootstrap.Tick(Command.EndTurn, false, 0f);
            for (var i = 0; i < 100 && first.Phase != Phase.Ended; i++)
            {
                _bootstrap.Tick(null, false, LongSeconds);
            }

            // 決着は最後の敵の歩きを見せ終えてから鳴らすので、もう 1 フレーム進める。
            _bootstrap.Tick(null, false, LongSeconds);

            Assert.That(first.Phase, Is.EqualTo(Phase.Ended));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Defeat));
            Assert.That(_cued.Last(), Is.EqualTo(SoundKeys.Lost));

            _bootstrap.Tick(null, true, true, 0f);

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(_bootstrap.Game, Is.Not.SameAs(first));
            Assert.That(_host.Music.Cue, Is.EqualTo(MusicCue.Match));
        }

        [Test]
        public void EscapeAfterTheOutcomePauses()
        {
            Prepare(Parts);
            _bootstrap.Begin(Duel(FighterId, FrailId), _controls);
            _bootstrap.Tick(Command.Confirm, false, 0f);
            _bootstrap.Tick(Command.Move(1, 0), false, 0f);
            _bootstrap.Tick(Command.Move(1, 0), false, 0f);
            _bootstrap.Tick(Command.Confirm, false, 0f);
            _bootstrap.Tick(Command.Confirm, false, 0f);
            _bootstrap.Tick(null, false, LongSeconds);
            var ended = _bootstrap.Game;
            Assert.That(ended.Phase, Is.EqualTo(Phase.Ended));

            _bootstrap.Tick(Command.Cancel, false, true, 0f);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_bootstrap.Game, Is.SameAs(ended));
        }

        [Test]
        public void NothingMovesWhilePaused()
        {
            Prepare(Parts);
            var shipped = ShippedContent();
            var interval = shipped.Rules.EnemyStepSeconds;
            Assert.That(interval, Is.GreaterThan(0f), "the shipped rules wait between enemies");
            _bootstrap.Begin(shipped, _controls);
            var game = _bootstrap.Game;
            _bootstrap.Tick(Command.EndTurn, false, 0f);
            Assert.That(game.Phase, Is.EqualTo(Phase.Enemy));

            // 敵フェーズでは取り消すものが無いので、Escape はポーズを開く。
            _bootstrap.Tick(Command.Cancel, false, true, 0f);
            Assert.That(_bootstrap.IsPaused, Is.True);

            for (var i = 0; i < 5; i++)
            {
                _bootstrap.Tick(Command.EndTurn, true, false, LongSeconds);
            }

            Assert.That(ActedEnemies(game), Is.Zero, "no enemy moves while the game is paused");
            Assert.That(game.Phase, Is.EqualTo(Phase.Enemy));

            _bootstrap.Tick(null, false, true, 0f);
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.Tick(null, false, interval);

            Assert.That(ActedEnemies(game), Is.EqualTo(1), "the enemies go on once the pause is closed");
        }

        [Test]
        public void PressesMadeWhilePausedAreNotCarriedPastTheClose()
        {
            Prepare(Parts);
            _bootstrap.Begin(ShippedContent(), _controls);
            var commander = _bootstrap.Commander;
            var first = _bootstrap.Game;
            Controls.StepCursor(_controls.Repeat, Vector2.right, 0f);
            Assert.That(_controls.Repeat.IsHeld, Is.True);

            _bootstrap.Tick(null, false, true, 0f);

            Assert.That(_bootstrap.IsPaused, Is.True);
            Assert.That(_controls.Repeat.IsHeld, Is.False, "the held cursor is let go when the pause opens");

            _bootstrap.Tick(Command.Confirm, true, false, 0f);
            Assert.That(commander.Mode, Is.EqualTo(CommanderMode.Browse));

            _host.TogglePause();
            Assert.That(_bootstrap.IsPaused, Is.False);

            _bootstrap.Tick(Command.Confirm, false, 0f);
            Assert.That(commander.Mode, Is.EqualTo(CommanderMode.Browse), "the first frame after closing drops its presses");
            Assert.That(_bootstrap.Game, Is.SameAs(first));

            _bootstrap.Tick(Command.Confirm, false, 0f);
            Assert.That(commander.Mode, Is.EqualTo(CommanderMode.ChooseMove));
        }

        [Test]
        public void StartingAgainWhilePausedLeavesTimeRunning()
        {
            Prepare(Parts);
            _bootstrap.Begin(ShippedContent(), _controls);
            var scale = Time.timeScale;
            _bootstrap.Tick(null, false, true, 0f);
            Assert.That(_bootstrap.IsPaused, Is.True);

            _bootstrap.NewGame();

            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(scale));
            Assert.That(_bootstrap.Commander.IsAccepting, Is.True);
        }

        [Test]
        public void ThePauseScreenRunsOnlyWhileThePauseIsOpen()
        {
            Prepare(Parts | KitHostParts.PauseScreen);
            _bootstrap.Begin(ShippedContent(), _controls);
            var screen = _host.PauseScreen;
            Assert.That(screen, Is.Not.Null);

            Assert.That(screen.enabled, Is.False, "closed, the screen would open on Escape even while a unit is chosen");

            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(screen.enabled, Is.True);

            // 画面があれば、Escape と Start で閉じるのは画面に任せる。
            _bootstrap.Tick(null, false, true, 0f);
            Assert.That(_bootstrap.IsPaused, Is.True);

            Assert.That(_bootstrap.TogglePause(), Is.True);
            Assert.That(_bootstrap.IsPaused, Is.False);
            Assert.That(screen.enabled, Is.False);
        }

        private void Prepare(KitHostParts parts)
        {
            _host.Prepare(new KitHostOptions(Prefix, _controls.Actions, Controls.MapName, _controls.Pause, parts));
        }

        private static void DeleteSaved()
        {
            var keys = new SettingsMenuKeys(Prefix);
            PlayerPrefs.DeleteKey(keys.Volume);
            PlayerPrefs.DeleteKey(keys.Controls);
            PlayerPrefs.DeleteKey(keys.Bindings);
            PlayerPrefs.Save();
        }

        private static Content ShippedContent()
        {
            var problems = new List<string>();
            var content = Bootstrap.LoadContentFromResources(problems);
            Assert.That(problems, Is.Empty);
            return content;
        }

        private static Content WithRules(Content content, RulesSpec rules)
        {
            return new Content(rules, content.Terrain, content.Units, content.Ai, content.Map);
        }

        // 1 行の盤の左端に自軍、3 マス右に敵を置く。自軍は 2 マス歩いてから攻め、一撃で倒して勝つ。
        private static Content Duel(string playerKind, string enemyKind)
        {
            var terrain = new TerrainCatalog(new[]
            {
                new TerrainSpec(TestGames.PlainId, moveCost: 1, passable: true, defense: 0, visualId: TestGames.PlainVisual),
            });
            var kinds = new UnitCatalog(new[]
            {
                new UnitSpec(FighterId, visualId: TestGames.FighterVisual, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
                new UnitSpec(FrailId, visualId: TestGames.FighterVisual, maxHealth: 5, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            });
            var map = new MapSpec(new[] { "....." }, new Dictionary<char, string> { { '.', TestGames.PlainId } }, new[]
            {
                new Placement(playerKind, Faction.Player, new Cell(0, 0)),
                new Placement(enemyKind, Faction.Enemy, new Cell(3, 0)),
            });
            var rules = new RulesSpec(counterAttack: false, autoEndTurn: false, enemyStepSeconds: 0f);
            return new Content(rules, terrain, kinds, AiCatalog.Default, map);
        }

        private static int ActedEnemies(Game game)
        {
            return game.Units.Count(u => u.Team == Faction.Enemy && u.HasActed);
        }
    }
}
