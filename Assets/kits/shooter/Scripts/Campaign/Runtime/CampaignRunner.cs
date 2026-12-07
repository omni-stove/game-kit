using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.Runtime
{
    // トリガーより先にミッションを戻すため、既定の実行順より前に Start を走らせる。
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class CampaignRunner : MonoBehaviour, ICheckpointSaver, IWorldStateSource
    {
        public const string LogTag = "[Campaign]";

        // オートセーブを止める理由の Id。どれで止めるかはミッションの方針 (MissionDefinition.Autosave の blockingReasons) が決める。
        public const string CombatReason = "combat";

        public const string CutsceneReason = "cutscene";

        string ICheckpointSaver.LogTag => LogTag;

        [SerializeField, Tooltip("配置物 (扉・拾う物・敵) の状態を戻す WorldStateRestorer。空ならシーンから探し、無ければ配置物の状態は戻さない。シーン生成スクリプトが配線する")]
        private WorldStateRestorer _worldStateRestorer;

        [SerializeField, Tooltip("セーブするミッション。空ならシーンから探す")]
        private MissionRunner _missionRunner;

        [SerializeField, Tooltip("プレイヤーと HUD を作る GameBootstrap。空ならシーンから探す")]
        private GameBootstrap _bootstrap;

        [SerializeField, Tooltip("倒れてから読み直すまでとセーブの案内の秒数を読むミッションの一覧。空なら入口 (GameContent) の一覧、それも無ければ MissionCatalog の既定の秒数")]
        private MissionCatalog _missions;

        // 一覧 (共有アセット) の値を書き換えると他のミッションにも効くので、この CampaignRunner だけ変える値は別に持つ。
        private float? _reloadDelayOverride;

        [Header("ルール")]
        [SerializeField, Tooltip("難易度を選ばずに始めたときのルール。空なら入口 (GameContent) のルール、それも無ければ GameRules.Default を使い警告を出す。シーン生成スクリプトが CampaignNormal を配線する")]
        private GameRulesDefinition _rules;

        [SerializeField, Tooltip("Easy を選んだとき (メニューか -difficulty easy) のルール (CampaignEasy)")]
        private GameRulesDefinition _easyRules;

        [SerializeField, Tooltip("Normal を選んだとき (メニューか -difficulty normal) のルール (CampaignNormal)")]
        private GameRulesDefinition _normalRules;

        [SerializeField, Tooltip("Hard を選んだとき (メニューか -difficulty hard) のルール (CampaignHard)")]
        private GameRulesDefinition _hardRules;

        private IReadOnlyList<string> _launchArgs;
        private GameRules _activeRules;
        private ISaveStorage _storage;
        private Action _sceneReloader;
        private Mission _mission;
        private string _missionId;
        private string _saveSlot;
        private Damageable _player;
        private WeaponController _weapon;
        private string _lastCheckpointId = string.Empty;

        // シーンを読み直すと CheckpointTrigger は未通過に戻るので、通ったチェックポイントの Id は読み直しをまたいで覚えておく。
        // ミッションごとに分けるのは、チェックポイントの Id がシーン内でしか一意でなく、別のミッションと同じ Id を持てるため。
        // 集合でなく通った順の一覧にするのは、前の世代のセーブから戻ったときに、その世代より後に通った分だけを外すため。
        private static readonly Dictionary<string, List<string>> _passedCheckpointIdsByMission =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        private bool _reloadPending;
        private float _reloadRemaining;
        private bool _reloadsActiveScene;
        private readonly List<Behaviour> _stoppedControls = new List<Behaviour>();

        private readonly CampaignNotice _notice = new CampaignNotice();
        private HudDensity? _publishedDensity;

        private GameBootstrap _awaitedBootstrap;

        // 新しい台帳に差し替えず中身を入れ替えるのは、配置物が結び付いた台帳への参照をそのまま使わせるため。
        private readonly WorldStateLedger _worldState = new WorldStateLedger();
        private readonly List<EnemyAgent> _enemies = new List<EnemyAgent>();
        private readonly List<CutscenePlayer> _cutscenes = new List<CutscenePlayer>();
        private SaveBundle _saves;
        private WorldStateRestorer _boundRestorer;
        private PlayTimeClock _playTime = new PlayTimeClock();
        private AutosaveTimer _autosave;
        private string _locationKey = string.Empty;
        private SaveThumbnailCapture _thumbnails;

        // サムネイルは撮り終えるまでフレームをまたぐので、その間に次のセーブや削除があったら古い一覧情報で上書きしないよう数える。
        private int _infoSerial;

        public ISaveStorage Storage
        {
            get => _storage;
            set => _storage = value;
        }

        public WorldStateRestorer WorldStateRestorer
        {
            get => _worldStateRestorer;
            set => _worldStateRestorer = value;
        }

        public WorldStateLedger WorldState => _worldState;

        public SaveBundle Saves => _saves;

        public PlayTimeClock PlayTime => _playTime;

        // ミッションに方針が無ければ null で、チェックポイントでだけセーブする。
        public AutosaveTimer Autosave => _autosave;

        public string LocationKey => _locationKey;

        // テストやジャンルの違う敵を使う入口が、戦っているか・カット中かの判断を差し替えるための口。null ならシーンの敵とカットを見る。
        public Func<bool> CombatCheck { get; set; }

        public Func<bool> CutsceneCheck { get; set; }

        public WorldStateRestorer BoundWorldStateRestorer => _boundRestorer;

        public Action SceneReloader
        {
            get => _sceneReloader;
            set => _sceneReloader = value;
        }

        // 読み直す前に、読み直せるかを確かめる口。null なら、今のシーンを読み直すとき (SceneReloader を差し替えていないとき) だけ
        // Build Settings とシーンの表に入っているかを確かめる。
        public Func<bool> SceneReloadCheck { get; set; }

        public MissionRunner Runner
        {
            get => _missionRunner;
            set => _missionRunner = value;
        }

        public GameBootstrap Bootstrap
        {
            get => _bootstrap;
            set => _bootstrap = value;
        }

        public GameRulesDefinition RulesDefinition
        {
            get => _rules;
            set => _rules = value;
        }

        public GameRulesDefinition EasyRules
        {
            get => _easyRules;
            set => _easyRules = value;
        }

        public GameRulesDefinition NormalRules
        {
            get => _normalRules;
            set => _normalRules = value;
        }

        public GameRulesDefinition HardRules
        {
            get => _hardRules;
            set => _hardRules = value;
        }

        public IReadOnlyList<string> LaunchArgs
        {
            get => _launchArgs;
            set => _launchArgs = value != null ? new List<string>(value) : null;
        }

        public GameRules Rules => _activeRules;

        public GameRulesDefinition RulesFor(CampaignDifficulty difficulty)
        {
            switch (difficulty)
            {
                case CampaignDifficulty.Easy:
                    return _easyRules;
                case CampaignDifficulty.Normal:
                    return _normalRules;
                case CampaignDifficulty.Hard:
                    return _hardRules;
                default:
                    throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, "unknown difficulty");
            }
        }

        public CampaignNotice Notice => _notice;

        public HudDensity? PublishedHudDensity => _publishedDensity;

        public MissionCatalog Missions
        {
            get => _missions;
            set => _missions = value;
        }

        public MissionCatalog EffectiveMissions => GameContent.Pick(_missions, c => c.Missions as MissionCatalog);

        public float ReloadDelaySeconds
        {
            get
            {
                if (_reloadDelayOverride.HasValue)
                {
                    return _reloadDelayOverride.Value;
                }

                var missions = EffectiveMissions;
                return missions != null ? missions.ReloadDelaySeconds : MissionCatalog.DefaultReloadDelaySeconds;
            }
            set
            {
                if (!MissionCatalog.IsValidSeconds(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "ReloadDelaySeconds must be a non-negative finite number");
                }

                _reloadDelayOverride = value;
            }
        }

        public float SavedNoticeSeconds
        {
            get
            {
                var missions = EffectiveMissions;
                return missions != null ? missions.SavedNoticeSeconds : MissionCatalog.DefaultSavedNoticeSeconds;
            }
        }

        public bool IsStarted => _mission != null;

        public string MissionId => _missionId;

        public string SaveSlot => _saveSlot;

        public string LastCheckpointId => _lastCheckpointId;

        public bool IsReloadPending => _reloadPending;

        public bool IsWaitingForBootstrap => _awaitedBootstrap != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ForgetPassedCheckpoints()
        {
            _passedCheckpointIdsByMission.Clear();
        }

        private void Start()
        {
            if (!BeginFromSceneOrWait())
            {
                enabled = false;
            }
        }

        private void Update()
        {
            if (IsStarted)
            {
                // 遊んだ時間はスローモーションで遅れないよう、時間の倍率に左右されない経過で数える。
                _playTime.Advance(Time.unscaledDeltaTime);
                Tick(Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
            StopWaitingForBootstrap();
            Stop();
        }

        public bool BeginFromSceneOrWait()
        {
            if (IsStarted || IsWaitingForBootstrap)
            {
                return true;
            }

            var bootstrap = ResolveBootstrap();
            if (bootstrap == null)
            {
                return false;
            }

            if (bootstrap.World != null)
            {
                return TryBeginWith(bootstrap.World);
            }

            _awaitedBootstrap = bootstrap;
            bootstrap.Built += OnBootstrapBuilt;
            Debug.LogWarning(
                $"{LogTag} GameBootstrap '{bootstrap.name}' がまだプレイヤーを生成していないため、生成し終えてから始めます (生成に失敗していれば上のエラーを確認してください)。",
                this);
            return true;
        }

        public bool TryBeginFromScene()
        {
            if (IsStarted)
            {
                return true;
            }

            var bootstrap = ResolveBootstrap();
            if (bootstrap == null)
            {
                return false;
            }

            if (bootstrap.World == null)
            {
                Debug.LogError(
                    $"{LogTag} GameBootstrap '{bootstrap.name}' がプレイヤーを生成していません。上のエラーを確認してください。",
                    this);
                return false;
            }

            return TryBeginWith(bootstrap.World);
        }

        public bool TryBeginWith(BootstrapWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (IsStarted)
            {
                return true;
            }

            var runner = _missionRunner != null ? _missionRunner : FindAnyObjectByType<MissionRunner>();
            if (runner == null)
            {
                Debug.LogError($"{LogTag} シーンに MissionRunner がありません。", this);
                return false;
            }

            if (!TryResolveRules(runner.Definition != null ? runner.Definition.Id : string.Empty, out var rules)
                || !TryApplyMissionRules(runner.Definition, ref rules))
            {
                return false;
            }

            ISaveStorage storage;
            try
            {
                storage = _storage ?? CloudSaveBootstrap.Storage;
            }
            catch (ArgumentException e)
            {
                Debug.LogError($"{LogTag} セーブの置き場所を決められません: {e.Message}", this);
                return false;
            }

            var reloadsActiveScene = _sceneReloader == null;
            try
            {
                Begin(runner, world.PlayerDamageable, world.Weapon, storage, _sceneReloader ?? ReloadActiveScene, rules);
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                Debug.LogError($"{LogTag} キャンペーンを始められません: {e.Message}", this);
                return false;
            }

            _reloadsActiveScene = reloadsActiveScene;
            return true;
        }

        public bool TryResolveRules(string missionId, out GameRules rules)
        {
            CampaignDifficulty? difficulty = null;
            string difficultySource = null;

            var launch = CampaignLaunchSelection.Current;
            if (launch != null)
            {
                if (string.Equals(launch.MissionId, missionId, StringComparison.Ordinal))
                {
                    difficulty = launch.Difficulty;
                    difficultySource = "CampaignLaunch";
                    Debug.Log($"{LogTag} launch mission={launch.MissionId} difficulty={CampaignLaunchOptions.DifficultyName(launch.Difficulty)}", this);
                }
                else
                {
                    Debug.LogWarning(
                        $"{LogTag} メニューで選んだミッション '{launch.MissionId}' がこのシーンのミッション '{missionId}' と違うため、選んだ難易度を使いません。",
                        this);
                }
            }

            if (!difficulty.HasValue)
            {
                var args = _launchArgs ?? Environment.GetCommandLineArgs();
                if (!CampaignLaunchOptions.TryParse(args, out var options, out var parseError))
                {
                    Debug.LogWarning($"{LogTag} コマンドライン引数を無視します ({parseError})。シーンに配線したルールを使います。", this);
                    options = CampaignLaunchOptions.None;
                }

                difficulty = options.Difficulty;
                difficultySource = CampaignLaunchOptions.DifficultyFlag;
            }

            var definition = GameContent.Pick(_rules, c => c.Rules);
            if (difficulty.HasValue)
            {
                var chosen = RulesFor(difficulty.Value);
                if (chosen != null)
                {
                    definition = chosen;
                }
                else
                {
                    Debug.LogError(
                        $"{LogTag} {difficultySource} {CampaignLaunchOptions.DifficultyName(difficulty.Value)} のルールが '{name}' に配線されていないため、既定のルールを使います。シーン生成スクリプトで配線してください。",
                        this);
                }
            }

            var difficultyName = difficulty.HasValue ? CampaignLaunchOptions.DifficultyName(difficulty.Value) : "(none)";

            string source;
            if (definition == null)
            {
                Debug.LogWarning(
                    $"{LogTag} '{name}' に GameRulesDefinition が設定されていないため GameRules.Default を使います。シーン生成スクリプトでルールを配線してください。",
                    this);
                rules = GameRules.Default;
                source = "(default)";
            }
            else if (definition.TryToRules(out rules, out var ruleError))
            {
                source = definition.name;
            }
            else
            {
                Debug.LogError($"{LogTag} キャンペーンを始められません: {ruleError}", this);
                return false;
            }

            Debug.Log(
                $"{LogTag} rules={source} difficulty={difficultyName} regen={rules.RegenPerSecond.ToString("0.##", CultureInfo.InvariantCulture)}/s after {rules.RegenDelaySeconds.ToString("0.##", CultureInfo.InvariantCulture)}s reserve=x{rules.ReserveAmmoMultiplier.ToString("0.##", CultureInfo.InvariantCulture)} infinite={rules.InfiniteReserve}",
                this);
            return true;
        }

        public bool TryApplyMissionRules(MissionDefinition mission, ref GameRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (mission == null || string.IsNullOrWhiteSpace(mission.RulesOverride))
            {
                return true;
            }

            GameRules overridden;
            try
            {
                overridden = mission.ApplyRulesOverride(rules);
            }
            catch (MissionDefinitionException e)
            {
                Debug.LogError($"{LogTag} キャンペーンを始められません: {e.Message}", this);
                return false;
            }

            Debug.Log($"{LogTag} mission={mission.Id} rules override view={overridden.ViewMode}", this);
            rules = overridden;
            return true;
        }

        public void Begin(
            MissionRunner missionRunner,
            Damageable player,
            WeaponController weapon,
            ISaveStorage storage,
            Action sceneReloader)
        {
            Begin(missionRunner, player, weapon, storage, sceneReloader, null);
        }

        // rules を効かせてからセーブを戻すのは、満タンに作り直した弾数をセーブの弾数で上書きし、セーブの予備弾に倍率を掛け直さないため。
        public void Begin(
            MissionRunner missionRunner,
            Damageable player,
            WeaponController weapon,
            ISaveStorage storage,
            Action sceneReloader,
            GameRules rules)
        {
            if (missionRunner == null)
            {
                throw new ArgumentNullException(nameof(missionRunner));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (weapon == null)
            {
                throw new ArgumentNullException(nameof(weapon));
            }

            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            if (sceneReloader == null)
            {
                throw new ArgumentNullException(nameof(sceneReloader));
            }

            if (IsStarted)
            {
                throw new InvalidOperationException($"CampaignRunner '{name}' has already started");
            }

            if (!weapon.IsInitialized)
            {
                throw new ArgumentException($"WeaponController '{weapon.name}' is not initialized", nameof(weapon));
            }

            if (!missionRunner.IsStarted && !missionRunner.TryStart())
            {
                throw new ArgumentException($"MissionRunner '{missionRunner.name}' cannot start its mission", nameof(missionRunner));
            }

            var missionId = missionRunner.Definition != null ? missionRunner.Definition.Id : string.Empty;
            if (!CampaignLaunch.IsValidMissionId(missionId))
            {
                throw new ArgumentException(
                    $"MissionRunner '{missionRunner.name}' has mission id '{missionId}', which cannot name a save slot "
                    + $"(set the MissionDefinition's id to 1-{CampaignLaunch.MaxMissionIdLength} letters, digits, '_' or '-')",
                    nameof(missionRunner));
            }

            if (!CampaignSaveFiles.IsUsableMissionId(missionId))
            {
                throw new ArgumentException(
                    $"MissionRunner '{missionRunner.name}' has mission id '{missionId}', which ends like a backup generation of another save "
                    + $"(do not end the MissionDefinition's id with '{BackupSaveStorage.GenerationSeparator}' and a number)",
                    nameof(missionRunner));
            }

            AutosaveSpec autosave;
            try
            {
                autosave = missionRunner.Definition != null ? missionRunner.Definition.ReadAutosave() : null;
            }
            catch (MissionDefinitionException e)
            {
                throw new ArgumentException(e.Message, nameof(missionRunner), e);
            }

            if (rules != null)
            {
                ApplyRules(player, weapon, rules);
                ApplyDeathBody(rules);
            }

            _activeRules = rules;
            // 難易度のルールは GameBootstrap のルールと別のことがあるので、HUD の量も始めたときのルールで出し直す
            if (rules != null)
            {
                _publishedDensity = rules.HudDensity;
                GameSignals.HudDensity.Publish(_publishedDensity);
            }

            _mission = missionRunner.Mission;
            _missionId = missionId;
            _saveSlot = CampaignSaveSlots.For(missionId);
            _player = player;
            _weapon = weapon;
            _storage = storage;
            _saves = CampaignSaveFiles.Open(storage);
            _sceneReloader = sceneReloader;
            _lastCheckpointId = string.Empty;
            _reloadPending = false;
            _reloadRemaining = 0f;
            _reloadsActiveScene = false;
            _stoppedControls.Clear();
            _worldState.Clear();
            _playTime = new PlayTimeClock();
            _autosave = autosave != null ? new AutosaveTimer(autosave) : null;
            _locationKey = missionRunner.Definition != null && missionRunner.Definition.DisplayNameKey.Length > 0
                ? missionRunner.Definition.DisplayNameKey
                : MissionDefinition.NameKeyOf(missionId);
            _infoSerial++;
            _notice.Clear();
            CampaignSignals.Notice.Publish(_notice);

            _player.Died += OnPlayerDied;
            _mission.MissionCompleted += OnMissionCompleted;
            WatchCombatAndCutscenes();

            Debug.Log($"{LogTag} started mission={_missionId}", this);
            if (_autosave != null)
            {
                Debug.Log(AutosaveLog.Rule(_autosave.Spec), this);
            }

            if (CampaignLaunchSelection.IgnoresSaves)
            {
                Debug.Log($"{LogTag} not launched from the menu; ignoring the save and starting mission={_missionId} from the beginning", this);
                _passedCheckpointIdsByMission.Remove(_missionId);
            }
            else if (!TryRestore())
            {
                _passedCheckpointIdsByMission.Remove(_missionId);
            }

            // 戻すものが無くても結び付けるのは、このあと開けた扉や倒した敵を台帳に書かせるため。
            BindWorldState();
        }

        public bool SaveAt(string checkpointId)
        {
            if (!IsStarted)
            {
                Debug.LogError($"{LogTag} '{name}' がまだ始まっていないため、チェックポイント '{checkpointId}' でセーブできません。", this);
                return false;
            }

            if (string.IsNullOrWhiteSpace(checkpointId))
            {
                Debug.LogError($"{LogTag} チェックポイントの Id が空のためセーブできません。", this);
                return false;
            }

            if (_mission.IsFinished)
            {
                Debug.Log($"{LogTag} skipped save checkpoint={checkpointId} reason=mission {_mission.State}", this);
                return false;
            }

            if (_reloadPending || _player.IsDead)
            {
                Debug.Log($"{LogTag} skipped save checkpoint={checkpointId} reason=player dead", this);
                return false;
            }

            var save = Snapshot(checkpointId);
            if (!TryWrite(save, $"failed to save checkpoint={checkpointId}"))
            {
                return false;
            }

            _lastCheckpointId = checkpointId;
            MarkPassed(checkpointId);
            CampaignLaunchSelection.MarkSaved();

            // セーブにグレネードの数を持たせないのは、チェックポイントで満タンに戻すので、再開したときの数 (満タン) と食い違わないため。
            var grenades = _player.GetComponent<GrenadeThrower>();
            if (grenades != null)
            {
                grenades.Refill();
            }

            _notice.ShowSaved(SavedNoticeSeconds);
            Debug.Log(
                $"{LogTag} saved mission={_missionId} checkpoint={checkpointId} health={save.Health} equipped={save.Part.EquippedWeaponId} ammo={FormatAmmo(save.Part.Weapons)}",
                this);
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            _notice.Tick(deltaSeconds);
            if (!_reloadPending)
            {
                TickAutosave(deltaSeconds);
                return;
            }

            _reloadRemaining -= deltaSeconds;
            if (_reloadRemaining > 0f)
            {
                _notice.ShowRestartCountdown(_reloadRemaining);
                return;
            }

            _reloadPending = false;
            _reloadRemaining = 0f;
            _notice.Clear();
            if (!CanReloadScene())
            {
                ResumePlayerControl();
                return;
            }

            Debug.Log($"{LogTag} reloading scene", this);
            _sceneReloader();
        }

        // 読み直せないまま止めた操作を残すと遊べなくなるので、エラーを出して操作を戻す。
        private bool CanReloadScene()
        {
            string reason = null;
            if (SceneReloadCheck != null)
            {
                if (!SceneReloadCheck())
                {
                    reason = "読み直しの確認が通りませんでした";
                }
            }
            else if (_reloadsActiveScene)
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.buildIndex < 0)
                {
                    reason = $"シーン '{scene.path}' が Build Settings にありません";
                }
                else if (SceneTable.IdOfPath(Scenes.Table, scene.path) == null)
                {
                    reason = $"シーン '{scene.path}' がシーンの表にありません";
                }
            }

            if (reason == null)
            {
                return true;
            }

            Debug.LogError($"{LogTag} {reason}。再読み込みできないため、操作を戻します。", this);
            return false;
        }

        public void Stop()
        {
            if (_publishedDensity.HasValue)
            {
                GameSignals.HudDensity.ClearIfCurrent(_publishedDensity);
                _publishedDensity = null;
            }

            _notice.Clear();
            CampaignSignals.Notice.ClearIfCurrent(_notice);

            if (_player != null)
            {
                _player.Died -= OnPlayerDied;
            }

            if (_mission != null)
            {
                _mission.MissionCompleted -= OnMissionCompleted;
            }

            EnemyAgent.Initialized -= OnEnemyInitialized;
            _enemies.Clear();
            _cutscenes.Clear();
            _boundRestorer = null;
            _autosave = null;
            _infoSerial++;
            _mission = null;
            _missionId = null;
            _saveSlot = null;
            _player = null;
            _weapon = null;
            _activeRules = null;
            _reloadPending = false;
            _reloadRemaining = 0f;
        }

        private static void ApplyRules(Damageable player, WeaponController weapon, GameRules rules)
        {
            weapon.ApplyRules(rules);

            var regen = player.GetComponent<HealthRegen>();
            if (regen == null)
            {
                regen = player.gameObject.AddComponent<HealthRegen>();
            }

            regen.Bind(player, rules);
            PlayerActions.Attach(player.gameObject, rules);

            // Begin は Damageable しか求めていないので、PlayerController の無いプレイヤーも渡され得る
            var mover = player.GetComponent<PlayerController>();
            if (mover != null)
            {
                mover.ApplyRules(rules);
            }

            var rig = player.GetComponent<ViewRig>();
            if (rig != null)
            {
                ApplyView(rig, rules.ViewMode, rules.AdsEyeView);
            }

            var deathCamera = player.GetComponent<PlayerDeathCamera>();
            if (deathCamera == null)
            {
                deathCamera = player.gameObject.AddComponent<PlayerDeathCamera>();

                // プレハブに置いた部品はインスペクタの値を残し、ここで足したときだけ設定 (オンラインと同じ値) を読む
                deathCamera.KillCamSpeed = KitTuning.Replay.KillCamSpeed;
            }

            deathCamera.ApplyRules(rules);
            StreakController.Apply(player.gameObject, rules);
        }

        private static void ApplyView(ViewRig rig, ViewMode mode, AdsEyeView adsEyeView)
        {
            rig.Mode = mode;
            rig.AdsEyeView = adsEyeView;

            // Mode の setter は有効な間しかカメラと体を直さないので、Edit Mode やまだ有効になる前の rig でもここで揃える。
            if (rig.IsInitialized)
            {
                rig.ApplyBodyVisibility(rig.IsLocalView);
                rig.UpdateCameraPosition();
            }
        }

        // GameBootstrap が付けた標的ダミーの設定も、難易度のルールで上書きする。
        private void ApplyDeathBody(GameRules rules)
        {
            var targets = new List<Damageable>();
            foreach (var enemy in FindObjectsByType<EnemyAgent>(FindObjectsInactive.Include))
            {
                var damageable = enemy.GetComponent<Damageable>();
                if (damageable != null)
                {
                    targets.Add(damageable);
                }
            }

            foreach (var dummy in FindObjectsByType<TargetDummy>(FindObjectsInactive.Include))
            {
                if (dummy.Damageable != null)
                {
                    targets.Add(dummy.Damageable);
                }
            }

            var bound = DeathBodyPresenter.BindAll(targets, rules.DeathBody);
            Debug.Log($"{LogTag} deathBody={rules.DeathBody} targets={bound.ToString(CultureInfo.InvariantCulture)}", this);
        }

        private CampaignSave<CampaignLoadout> Snapshot(string checkpointId)
        {
            return new CampaignSave<CampaignLoadout>(
                _missionId,
                checkpointId,
                _player.Health.Current,
                _mission.Snapshot(),
                new CampaignLoadout(_weapon.SnapshotAmmo(), _weapon.Weapon.Spec.Id, _weapon.SnapshotAttachments()));
        }

        // 配置物の状態と本体は SaveBundle が組にして書く。一覧情報は書けなくても続きから遊べるので、失敗してもセーブは済んだものとする。
        private bool TryWrite(CampaignSave<CampaignLoadout> save, string failure)
        {
            try
            {
                _saves.Write(_saveSlot, save.ToJson(), _worldState);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"{LogTag} {failure}: {e.Message}", this);
                return false;
            }

            // 手で触れたチェックポイントのセーブも数え直さないと、その直後にオートセーブがもう一度走る。
            _autosave?.NoteSaved();
            WriteInfo();
            return true;
        }

        private void WriteInfo()
        {
            var info = new SaveSlotInfo(DateTime.UtcNow, _playTime.WholeSeconds, _locationKey);
            var serial = ++_infoSerial;
            if (!TryWriteInfo(info))
            {
                return;
            }

            // 描画の無いバッチ実行では読む画面が無いので撮らない。Edit Mode では回す部品が無いので撮らない。
            if (!Application.isPlaying || Application.isBatchMode || !isActiveAndEnabled)
            {
                return;
            }

            _thumbnails ??= new SaveThumbnailCapture(SaveThumbnailCapture.LoadSpec());
            WriteThumbnail(info, serial).LogExceptionsAndForget();
        }

        private async Awaitable WriteThumbnail(SaveSlotInfo info, int serial)
        {
            byte[] png;
            try
            {
                png = await _thumbnails.CaptureAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (serial != _infoSerial || !IsStarted || png.Length == 0)
            {
                return;
            }

            TryWriteInfo(new SaveSlotInfo(info.SavedAtUtc, info.PlayTimeSeconds, info.LocationKey, png));
        }

        private bool TryWriteInfo(SaveSlotInfo info)
        {
            try
            {
                _saves.WriteInfo(_saveSlot, info);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"{LogTag} failed to write the save info slot={_saveSlot}: {e.Message}", this);
                return false;
            }
        }

        private void TickAutosave(float deltaSeconds)
        {
            // 終えたミッションのセーブは消してあるので、時期が来ても書き直さない。
            if (_autosave == null || _mission == null || _mission.IsFinished)
            {
                return;
            }

            _autosave.SetHeld(CombatReason, CombatCheck != null ? CombatCheck() : IsInCombat());
            _autosave.SetHeld(CutsceneReason, CutsceneCheck != null ? CutsceneCheck() : IsInCutscene());
            var decision = _autosave.Tick(deltaSeconds);

            // 毎フレーム判断するので、変わったときだけ出す。まだ時期でないことは毎回の始まりに当たるので出さない。
            if (decision.Changed && decision.Verdict != AutosaveVerdict.NotDue)
            {
                Debug.Log(AutosaveLog.Decision(decision, _autosave.Spec), this);
            }

            if (decision.ShouldSave)
            {
                AutosaveNow();
            }
        }

        private void AutosaveNow()
        {
            if (_mission.IsFinished)
            {
                Debug.Log($"{LogTag} skipped autosave reason=mission {_mission.State}", this);
                return;
            }

            if (_player.IsDead)
            {
                Debug.Log($"{LogTag} skipped autosave reason=player dead", this);
                return;
            }

            // 再開する位置は最後に通ったチェックポイントのまま。オートセーブは進み具合と配置物の状態を残すためのもので、立っている場所は持たない。
            var save = Snapshot(_lastCheckpointId);
            if (!TryWrite(save, "failed to autosave"))
            {
                _autosave.Request();
                return;
            }

            CampaignLaunchSelection.MarkSaved();
            _notice.ShowSaved(SavedNoticeSeconds);
            Debug.Log(
                $"{LogTag} autosaved mission={_missionId} checkpoint={(_lastCheckpointId.Length > 0 ? _lastCheckpointId : "(start)")} health={save.Health} playTime={_playTime.WholeSeconds.ToString(CultureInfo.InvariantCulture)}s",
                this);
        }

        // 撃ち合っている間だけを戦闘とする。見失って探している (Search) 間まで止めると、撒いた後もしばらく保存できないため。
        private bool IsInCombat()
        {
            foreach (var enemy in _enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled)
                {
                    continue;
                }

                var state = enemy.State;
                if (state == EnemyState.Chase || state == EnemyState.Attack || state == EnemyState.TakeCover)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsInCutscene()
        {
            foreach (var cutscene in _cutscenes)
            {
                if (cutscene != null && cutscene.IsPlaying)
                {
                    return true;
                }
            }

            return false;
        }

        // 毎フレーム探し直さないよう始めたときに集め、後から現れる敵 (増援) は初期化の知らせで足す。
        private void WatchCombatAndCutscenes()
        {
            _enemies.Clear();
            _cutscenes.Clear();
            EnemyAgent.Initialized -= OnEnemyInitialized;
            if (_autosave == null)
            {
                return;
            }

            _enemies.AddRange(FindObjectsByType<EnemyAgent>(FindObjectsInactive.Include));
            _cutscenes.AddRange(FindObjectsByType<CutscenePlayer>(FindObjectsInactive.Include));
            EnemyAgent.Initialized += OnEnemyInitialized;
        }

        private void OnEnemyInitialized(EnemyAgent enemy)
        {
            if (enemy != null && !_enemies.Contains(enemy))
            {
                _enemies.Add(enemy);
            }
        }

        private void BindWorldState()
        {
            var restorer = _worldStateRestorer != null ? _worldStateRestorer : FindAnyObjectByType<WorldStateRestorer>(FindObjectsInactive.Include);
            if (restorer == null)
            {
                Debug.Log($"{LogTag} no WorldStateRestorer in the scene; placed objects are not saved", this);
                return;
            }

            if (!WorldStateLedger.IsValidId(restorer.SceneId))
            {
                Debug.LogError($"{LogTag} WorldStateRestorer '{restorer.name}' に SceneId が無いため、配置物の状態をセーブできません。シーン生成スクリプトで設定してください。", restorer);
                return;
            }

            _boundRestorer = restorer;
            restorer.Restore(_worldState);
        }

        private bool TryRestore()
        {
            if (!_saves.TryRead(_saveSlot, out var text, out var worldState))
            {
                Debug.Log($"{LogTag} no save; starting mission={_missionId} from the beginning", this);
                return false;
            }

            CampaignSave<CampaignLoadout> save;
            try
            {
                save = CampaignSave.FromJson(text, CampaignLoadout.Format);
            }
            catch (FormatException e)
            {
                Debug.LogWarning($"{LogTag} ignored a broken save; starting mission={_missionId} from the beginning: {e.Message}", this);
                return false;
            }

            if (!string.Equals(save.MissionId, _missionId, StringComparison.Ordinal))
            {
                Debug.LogWarning(
                    $"{LogTag} ignored the save of mission={save.MissionId}; starting mission={_missionId} from the beginning",
                    this);
                return false;
            }

            // 目標の定義が変わっていると戻せない。Restore は失敗したらミッションを変えないので、ここで止めれば最初から始められる。
            try
            {
                _mission.Restore(save.Objectives);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning(
                    $"{LogTag} ignored a save that does not match mission={_missionId}; starting from the beginning: {e.Message}",
                    this);
                return false;
            }

            var fromBackup = IsFromBackupGeneration(text);
            if (fromBackup)
            {
                ForgetCheckpointsPassedAfter(save.CheckpointId);
            }

            MovePlayerTo(save.CheckpointId);
            _player.RestoreHealth(save.Health);
            _weapon.RestoreLoadout(save.Part.Weapons, save.Part.EquippedWeaponId, save.Part.Attachments);
            _lastCheckpointId = save.CheckpointId;
            foreach (var entry in worldState.Entries)
            {
                _worldState.Set(entry.SceneId, entry.ObjectId, entry.State);
            }

            RestorePlayTime(fromBackup);

            Debug.Log(
                $"{LogTag} restored mission={_missionId} checkpoint={save.CheckpointId} health={_player.Health.Current} equipped={_weapon.Weapon.Spec.Id} ammo={FormatAmmo(_weapon.SnapshotAmmo())} state={_mission.State}",
                this);
            Debug.Log(
                $"{LogTag} restored mission={_missionId} placed={_worldState.Count.ToString(CultureInfo.InvariantCulture)} playTime={_playTime.WholeSeconds.ToString(CultureInfo.InvariantCulture)}s",
                this);

            // 達成したらセーブを消すので普通は起きないが、消す前に落ちたセーブから戻ったときはここで片付ける。
            if (_mission.State == MissionState.Completed)
            {
                DeleteSave();
            }

            return true;
        }

        // 一覧情報が読めなくても本体から続けられるので、遊んだ時間だけ 0 から数え直す。
        private void RestorePlayTime(bool fromBackup)
        {
            // 一覧情報は本体の印を持たないので、本体が前の世代から戻ったときは別の時点の値になる。そのときは当てずに 0 から数え直す。
            if (fromBackup)
            {
                Debug.LogWarning($"{LogTag} the save body came from a backup generation; counting the play time from 0", this);
                return;
            }

            var read = _saves.ReadInfo(_saveSlot);
            switch (read.Status)
            {
                case SaveSlotInfoReadStatus.Read:
                    _playTime.Restore(read.Info.PlayTimeSeconds);
                    break;
                case SaveSlotInfoReadStatus.Corrupt:
                    Debug.LogWarning($"{LogTag} ignored broken save info slot={_saveSlot}; counting the play time from 0: {read.Error}", this);
                    break;
            }
        }

        private static string FormatAmmo(System.Collections.Generic.IReadOnlyList<WeaponAmmo> weapons)
        {
            var parts = new string[weapons.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                var weapon = weapons[i];
                parts[i] = weapon.WeaponId + ":" + weapon.AmmoInMagazine.ToString(CultureInfo.InvariantCulture) + "/"
                    + weapon.ReserveAmmo.ToString(CultureInfo.InvariantCulture);
            }

            return string.Join(",", parts);
        }

        private bool IsFromBackupGeneration(string bodyText)
        {
            return !_saves.Inner.TryRead(_saveSlot, out var currentBody) || !string.Equals(currentBody, bodyText, StringComparison.Ordinal);
        }

        private List<string> PassedCheckpointIds()
        {
            if (!_passedCheckpointIdsByMission.TryGetValue(_missionId, out var ids))
            {
                ids = new List<string>();
                _passedCheckpointIdsByMission.Add(_missionId, ids);
            }

            return ids;
        }

        private void MarkPassed(string checkpointId)
        {
            var ids = PassedCheckpointIds();
            if (!ids.Contains(checkpointId))
            {
                ids.Add(checkpointId);
            }
        }

        // 戻った世代のチェックポイントを覚えていなければ、どこまで通ったかが分からないので、戻った世代のチェックポイントだけを残す。
        private void ForgetCheckpointsPassedAfter(string checkpointId)
        {
            var ids = PassedCheckpointIds();
            var index = string.IsNullOrEmpty(checkpointId) ? -1 : ids.IndexOf(checkpointId);
            if (index < 0)
            {
                ids.Clear();
                return;
            }

            ids.RemoveRange(index + 1, ids.Count - index - 1);
        }

        private void MovePlayerTo(string checkpointId)
        {
            if (string.IsNullOrEmpty(checkpointId))
            {
                return;
            }

            var checkpoint = CheckpointTrigger.Find(checkpointId);
            if (checkpoint == null)
            {
                Debug.LogWarning($"{LogTag} checkpoint={checkpointId} is not in the scene; the player stays at the spawn point", this);
                return;
            }

            checkpoint.MarkReached();
            MarkPassed(checkpointId);
            foreach (var passedId in PassedCheckpointIds())
            {
                CheckpointTrigger.Find(passedId)?.MarkReached();
            }

            // CharacterController は有効なままだと Transform の書き換えを次の移動で上書きするので、移す間だけ切る。
            var controller = _player.GetComponent<CharacterController>();
            var wasEnabled = controller != null && controller.enabled;
            if (wasEnabled)
            {
                controller.enabled = false;
            }

            _player.transform.position = checkpoint.RespawnPosition;

            if (wasEnabled)
            {
                controller.enabled = true;
            }
        }

        private void OnPlayerDied(Damageable _)
        {
            if (_reloadPending)
            {
                return;
            }

            var delay = ReloadDelaySeconds;
            _reloadPending = true;
            _reloadRemaining = delay;
            StopPlayerControl();
            _notice.ShowRestartCountdown(_reloadRemaining);
            Debug.Log(
                $"{LogTag} player died; reloading in {delay.ToString("0.##", CultureInfo.InvariantCulture)}s from checkpoint={(_lastCheckpointId.Length > 0 ? _lastCheckpointId : "(start)")}",
                this);
        }

        // FirstPersonLook は止めるとカーソルのロックが外れるので、視点だけは動かせるままにする (DominationRunner と同じ)。
        private void StopPlayerControl()
        {
            _stoppedControls.Clear();

            // 武器を先に止める。止めると Reload アクションが無効に戻ることがあるので、他の入力より前にする。
            StopControl(_weapon);
            StopControl(_player.GetComponent<PlayerController>());
            StopControl(_player.GetComponent<GrenadeThrower>());
        }

        private void StopControl(Behaviour control)
        {
            if (control != null && control.enabled)
            {
                control.enabled = false;
                _stoppedControls.Add(control);
            }
        }

        // 止めた物だけを戻すのは、死ぬ前から切れていた操作を勝手に有効にしないため。止めたのと逆の順に戻す。
        private void ResumePlayerControl()
        {
            for (var i = _stoppedControls.Count - 1; i >= 0; i--)
            {
                var control = _stoppedControls[i];
                if (control != null)
                {
                    control.enabled = true;
                }
            }

            _stoppedControls.Clear();
        }

        private GameBootstrap ResolveBootstrap()
        {
            var bootstrap = _bootstrap != null ? _bootstrap : FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null)
            {
                Debug.LogError($"{LogTag} シーンに GameBootstrap がありません。", this);
            }

            return bootstrap;
        }

        private void OnBootstrapBuilt(BootstrapWorld world)
        {
            StopWaitingForBootstrap();
            if (!TryBeginWith(world))
            {
                enabled = false;
            }
        }

        private void StopWaitingForBootstrap()
        {
            if (_awaitedBootstrap != null)
            {
                _awaitedBootstrap.Built -= OnBootstrapBuilt;
            }

            _awaitedBootstrap = null;
        }

        private void OnMissionCompleted()
        {
            Debug.Log($"{LogTag} mission={_missionId} completed", this);
            DeleteSave();
        }

        private void DeleteSave()
        {
            _passedCheckpointIdsByMission.Remove(_missionId);
            if (TryDeleteSlot(_saveSlot))
            {
                Debug.Log($"{LogTag} deleted save slot={_saveSlot}", this);
            }
        }

        // 一覧情報・配置物の状態・世代も消す。本体だけ消すと、ロード画面に一覧情報だけが残り、次に始めたときに前の配置物の状態が混ざる。
        private bool TryDeleteSlot(string slot)
        {
            _infoSerial++;
            try
            {
                _saves.Delete(slot);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"{LogTag} failed to delete save slot={slot}: {e.Message}", this);
                return false;
            }
        }

        private void ReloadActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex < 0)
            {
                Debug.LogError(
                    $"{LogTag} シーン '{scene.path}' が Build Settings にないため再読み込みできません。",
                    this);
                return;
            }

            Scenes.Reload(this);
        }
    }
}
