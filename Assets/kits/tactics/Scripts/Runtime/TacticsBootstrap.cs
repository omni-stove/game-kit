using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Tactics.Core;
using UnityEngine;

namespace Tactics.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で TacticsGame を受け取り、
    // そのイベントと状態 (Commander を含む) から自分の UI を作る。
    public sealed class TacticsBootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _rules;

        [SerializeField]
        private AssetOverride<TextAsset> _terrain;

        [SerializeField]
        private AssetOverride<TextAsset> _units;

        [SerializeField]
        private AssetOverride<TextAsset> _ai;

        [SerializeField]
        private AssetOverride<TextAsset> _map;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField]
        private TacticsLook _look = new TacticsLook();

        [SerializeField]
        private TacticsSounds _sounds = new TacticsSounds();

        [SerializeField]
        private TacticsStage _stage;

        [SerializeField]
        private Camera _camera;

        private AudioSource _audio;
        private float _enemyWait;

        // 範囲とカーソルの出し直しを Tick の終わりにまとめる。TacticsCommander と自分のどちらが先に TacticsGame のイベントを受けても、
        // そろった後の Commander の状態を見て出すため。
        private bool _showDirty;

        public event Action<TacticsGame> GameStarted;

        public TacticsContent Content { get; private set; }

        public TacticsGame Game { get; private set; }

        // GameStarted の前に新しい試合のものに替わる。
        public TacticsCommander Commander { get; private set; }

        public TacticsControls Controls { get; private set; }

        public TacticsStage Stage => _stage;

        public Camera Camera => _camera;

        public TacticsLook Look => _look;

        public TacticsSounds Sounds => _sounds;

        public bool IsReady => Game != null && Controls != null;

        public void Wire(TacticsStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static TacticsContent LoadContent(
            TextAsset rules, TextAsset terrain, TextAsset units, TextAsset ai, TextAsset map, ICollection<string> problems)
        {
            return TacticsContentJson.Read(
                Source(rules, TacticsResources.RulesPath),
                Source(terrain, TacticsResources.TerrainPath),
                Source(units, TacticsResources.UnitsPath),
                Source(ai, TacticsResources.AiPath),
                Source(map, TacticsResources.MapPath),
                problems);
        }

        public static TacticsContent LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(
                Resources.Load<TextAsset>(TacticsResources.RulesPath),
                Resources.Load<TextAsset>(TacticsResources.TerrainPath),
                Resources.Load<TextAsset>(TacticsResources.UnitsPath),
                Resources.Load<TextAsset>(TacticsResources.AiPath),
                Resources.Load<TextAsset>(TacticsResources.MapPath),
                problems);
        }

        // 盤の中心 (center) から rules の cameraOffset だけ離して置き、中心を向かせる。シーンの組み立てと Play で同じ置き方にするため。
        public static void Aim(Camera camera, Vector3 center, TacticsRulesSpec rules)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var offset = rules.CameraOffset;
            camera.transform.position = center + new Vector3(offset.X, offset.Y, offset.Z);
            camera.transform.LookAt(center, Vector3.up);
        }

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        public void Begin(TacticsContent content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            EnsureAudio();
            EnsureCamera();
            NewGame();
        }

        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before starting a game");
            }

            if (Game != null)
            {
                Unsubscribe(Game, Commander);
            }

            Game = new TacticsGame(Content, new TacticsUtilityAi());

            // 自分より先に Commander を TacticsGame のイベントにつなぐ。フェーズの始まりで Commander が Browse に戻ってから、こちらが出し直すため。
            Commander = new TacticsCommander(Game);
            Subscribe(Game, Commander);
            EnsureStage();
            _stage.Place(Game);
            if (_camera != null)
            {
                Aim(_camera, _stage.transform.position, Content.Rules);
            }

            _enemyWait = Content.Rules.EnemyStepSeconds;
            Game.Start();
            ShowCommander();
            GameStarted?.Invoke(Game);
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(TacticsCommand? command, bool restart, float deltaSeconds)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            // 決着を見てから操作を読む。決着させた決定 (Enter) と同じフレームの押下で、遊び直してしまわないようにするため。
            if (Game.Phase == TacticsPhase.Ended)
            {
                if (restart)
                {
                    NewGame();
                    return;
                }

                _stage.Animate(deltaSeconds);
                _stage.Sync(Game);
                return;
            }

            var animating = _stage.Animate(deltaSeconds);
            switch (Game.Phase)
            {
                case TacticsPhase.Player:
                    if (command.HasValue)
                    {
                        Command(command.Value);
                    }

                    break;
                case TacticsPhase.Enemy:
                    StepEnemyWhenDue(animating, deltaSeconds);
                    break;
            }

            _stage.Sync(Game);
            if (_showDirty)
            {
                ShowCommander();
            }
        }

        private static TacticsSource Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new TacticsSource(asset.text, asset.name) : new TacticsSource(null, "Resources/" + resourcePath + ".json");
        }

        private void Command(TacticsCommand command)
        {
            if (!Commander.Handle(command))
            {
                return;
            }

            switch (command.Kind)
            {
                case TacticsCommandKind.Confirm:
                    TacticsSounds.Play(_audio, _sounds.Confirm);
                    break;
                case TacticsCommandKind.Cancel:
                    // 取り消しは UnitMoved を出さないので、歩きの途中なら打ち切り、Sync で元のマスへ置き直させる。
                    _stage.StopAnimating();
                    TacticsSounds.Play(_audio, _sounds.Cancel);
                    break;
            }
        }

        // 移動を見せている間は数えない。間隔は 1 体の歩きを見せ終えてからの待ちにするため。
        private void StepEnemyWhenDue(bool animating, float deltaSeconds)
        {
            if (animating)
            {
                return;
            }

            _enemyWait -= deltaSeconds;
            if (_enemyWait > 0f)
            {
                return;
            }

            _enemyWait = Content.Rules.EnemyStepSeconds;
            Game.StepEnemy();
        }

        private void ShowCommander()
        {
            _showDirty = false;
            if (!Commander.IsAccepting)
            {
                _stage.HideRanges();
                _stage.HideCursor();
                return;
            }

            // Browse で乗せた敵の脅威範囲も、ChooseTarget の届くマスも、攻撃の板で見せる。
            var kind = Commander.Mode == TacticsCommanderMode.ChooseMove ? TacticsHighlight.Move : TacticsHighlight.Attack;
            _stage.HideRange(kind == TacticsHighlight.Move ? TacticsHighlight.Attack : TacticsHighlight.Move);
            _stage.ShowRange(kind, Commander.Range);
            _stage.ShowCursor(Commander.Cursor);
        }

        private void Awake()
        {
            var problems = new List<string>();
            var content = LoadContent(
                _rules.Resolve(() => Resources.Load<TextAsset>(TacticsResources.RulesPath)),
                _terrain.Resolve(() => Resources.Load<TextAsset>(TacticsResources.TerrainPath)),
                _units.Resolve(() => Resources.Load<TextAsset>(TacticsResources.UnitsPath)),
                _ai.Resolve(() => Resources.Load<TextAsset>(TacticsResources.AiPath)),
                _map.Resolve(() => Resources.Load<TextAsset>(TacticsResources.MapPath)),
                problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = _inputActions.Resolve(() => Resources.Load<TextAsset>(TacticsResources.InputActionsPath));
            if (input == null)
            {
                Debug.LogError($"{TacticsLog.Tag} no input actions at Resources/{TacticsResources.InputActionsPath}.json; the game cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = TacticsControls.Load(input.text, content.Rules);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{TacticsLog.Tag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            Begin(content);
        }

        private void OnEnable()
        {
            Controls?.Enable();
        }

        private void OnDisable()
        {
            Controls?.Disable();
        }

        private void OnDestroy()
        {
            if (Game != null)
            {
                Unsubscribe(Game, Commander);
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            var delta = Time.deltaTime;
            Tick(Controls.Read(delta), Controls.ReadRestart(), delta);
        }

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Game))
            {
                return;
            }

            // 盤やユニットの数がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{TacticsLog.Tag} the stage in the scene does not match the map; rebuilding it for this play (rerun the scene builder to keep it)");

                // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
                if (Application.isPlaying)
                {
                    Destroy(_stage.gameObject);
                }
                else
                {
                    DestroyImmediate(_stage.gameObject);
                }
            }

            _stage = TacticsStage.Create(Game, _look);
        }

        private void EnsureCamera()
        {
            if (_camera != null)
            {
                return;
            }

            _camera = Camera.main;
            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
            }
        }

        private void EnsureAudio()
        {
            if (_audio != null)
            {
                return;
            }

            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
        }

        private void Subscribe(TacticsGame game, TacticsCommander commander)
        {
            game.PhaseStarted += OnPhaseStarted;
            game.UnitMoved += OnUnitMoved;
            game.UnitAttacked += OnUnitAttacked;
            game.UnitKilled += OnUnitKilled;
            game.Ended += OnEnded;
            commander.CursorMoved += OnCursorMoved;
            commander.ModeChanged += OnModeChanged;
            commander.RangeChanged += OnRangeChanged;
        }

        private void Unsubscribe(TacticsGame game, TacticsCommander commander)
        {
            game.PhaseStarted -= OnPhaseStarted;
            game.UnitMoved -= OnUnitMoved;
            game.UnitAttacked -= OnUnitAttacked;
            game.UnitKilled -= OnUnitKilled;
            game.Ended -= OnEnded;
            if (commander == null)
            {
                return;
            }

            commander.CursorMoved -= OnCursorMoved;
            commander.ModeChanged -= OnModeChanged;
            commander.RangeChanged -= OnRangeChanged;
        }

        private void OnPhaseStarted(TacticsPhase phase, int turn)
        {
            _showDirty = true;
            if (phase == TacticsPhase.Enemy)
            {
                _enemyWait = Content.Rules.EnemyStepSeconds;
            }

            TacticsSounds.Play(_audio, _sounds.TurnStarted);
            Debug.Log(TacticsLog.TurnStarted(turn, phase == TacticsPhase.Player ? TacticsTeam.Player : TacticsTeam.Enemy));
        }

        private void OnUnitMoved(TacticsUnit unit, IReadOnlyList<TacticsCell> path)
        {
            _stage.Walk(unit, path);
            TacticsSounds.Play(_audio, _sounds.Move);
        }

        private void OnUnitAttacked(TacticsStrike strike)
        {
            TacticsSounds.Play(_audio, _sounds.Attack);
            if (strike.Damage > 0)
            {
                TacticsSounds.Play(_audio, _sounds.Hit);
            }
        }

        private void OnUnitKilled(TacticsUnit unit)
        {
            TacticsSounds.Play(_audio, _sounds.Killed);
            Debug.Log(TacticsLog.UnitDefeated(Game.Turn, unit.Team, unit.Kind.Id, unit.Cell));
        }

        private void OnEnded(TacticsOutcome outcome)
        {
            _showDirty = true;
            TacticsSounds.Play(_audio, outcome == TacticsOutcome.Won ? _sounds.Won : _sounds.Lost);
            var winner = outcome == TacticsOutcome.Won ? TacticsTeam.Player : TacticsTeam.Enemy;
            Debug.Log(TacticsLog.Ended(Game.Turn, winner, outcome == TacticsOutcome.TurnLimit));
        }

        private void OnCursorMoved(TacticsCell cell)
        {
            _showDirty = true;
            TacticsSounds.Play(_audio, _sounds.Cursor);
        }

        private void OnModeChanged(TacticsCommanderMode mode)
        {
            _showDirty = true;
        }

        private void OnRangeChanged(IReadOnlyList<TacticsCell> range)
        {
            _showDirty = true;
        }
    }
}
