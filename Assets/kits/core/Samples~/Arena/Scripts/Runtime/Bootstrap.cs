using System;
using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Core.Net;
using GameKit.Core;
using GameKit.Net;
using GameKit.Runtime;
using UnityEngine;

namespace GameKit.Samples.Arena.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を、RoundDecided で
    // 勝ち抜き戦の結果を受け取り、そのイベントと状態から自分の UI を作る。組み替え画面は ArenaSignals.Loadout を購読する側が出す。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 止まった後の 1 フレームで弾が壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

        public const string RobotKind = "robot";

        public const string StageKind = "stage";

        // 音量や割り当ての設定を保存するキーの頭。同じプロジェクトのほかのキットと設定が混ざらないよう、sample の名前にする。
        public const string SettingsKeyPrefix = "Arena";

        // 曲・台詞・タッチ操作・ボタンの絵柄・シーンの切り替えは、この sample に鳴らす曲や出す絵柄や切り替えるシーンが無いので用意しない。
        public const KitHostParts DefaultKitParts = KitHostParts.Sounds | KitHostParts.Feedback | KitHostParts.ScreenEffects | KitHostParts.HitStop
            | KitHostParts.PauseMenu | KitHostParts.AutoPause | KitHostParts.PauseScreen | KitHostParts.Accessibility;

        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _parts;

        [SerializeField]
        private AssetOverride<TextAsset> _robots;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _behaviors;

        [SerializeField]
        private AssetOverride<TextAsset> _starter;

        [SerializeField]
        private AssetOverride<TextAsset> _tournament;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("出来事のキーごとの効果音の JSON。空ならサンプルの Resources/GameKitArena/sounds.json を読む")]
        private AssetOverride<TextAsset> _sounds;

        [SerializeField, Tooltip("大きな出来事に付ける手触り (ヒットストップ・振動) の JSON。空ならサンプルの Resources/GameKitArena/feedback.json を読む")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("効果音のクリップを Id (sounds.json の clips、無ければ key) で引くカタログ。空なら Resources のカタログを使い、それも無ければ鳴らさない")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("音量や割り当ての設定を保存するキーの頭")]
        private string _settingsKeyPrefix = SettingsKeyPrefix;

        [SerializeField, Tooltip("KitHost に用意させる部品")]
        private KitHostParts _kitParts = DefaultKitParts;

        [SerializeField, Tooltip("手元の機体の見た目と名前を引く robots.json の id。能力は所持パーツの組から作る。無ければ一覧の 1 番目を使う")]
        private string _firstRobotId = RobotCatalog.BastionId;

        [SerializeField, Tooltip("相手を動かす Brain の種。同じ種なら同じ試合で同じ動きになる")]
        private int _opponentSeed;

        // 同じプロジェクトの別のゲーム (キットと Demo など) が、パーツの一覧の違う所持を同じスロットに書き合わないよう、スロット名を分けられるようにする。
        [SerializeField]
        private string _partsSlot = HoldingsJson.DefaultSlot;

        [SerializeField]
        private string _progressSlot = ArenaTournamentJson.DefaultSlot;

        [SerializeField, Tooltip("対戦の部屋を立てる・入るポート。起動の引数 -port で替えられる")]
        private int _netPort = NetSettings.DefaultPort;

        [SerializeField, Tooltip("部屋を立てた側が 1 秒に送る試合の様子の数")]
        private int _netTickRate = NetSettings.DefaultTickRate;

        [SerializeField, Tooltip("入った側が表示を遅らせる tick の数。大きいほど揺れに強く、遅れて見える")]
        private float _netDelayTicks = NetSettings.DefaultDelayTicks;

        [SerializeField, Tooltip("対戦で使う stages.json の id。空か無ければ一覧の 1 番目を使う")]
        private string _netStageId;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private ArenaStage _stage;

        [SerializeField]
        private Camera _camera;

        private CameraRig _rig;
        private IOpponentDriver _opponent;
        private BrainOpponent _brain;
        private InputFrame[] _inputs;
        private KitHost _kit;
        private SoundPlayer _soundPlayer;
        private FeedbackPlayer _feedbackPlayer;
        private SettingsMenuHost _pauseMenu;
        private FeedbackSpec _offlineFeedback;
        private FeedbackSpec _onlineFeedback;
        private ISaveStorage _storage;
        private SaveBundle _partsSaves;
        private SaveBundle _progressSaves;
        private NetMatch _net;
        private MatchView _keptView;
        private int _keptRobotId;
        private int _onlineFrame;
        private bool _listening;
        private bool _returnPending;
        private bool _loadoutPending;

        public event Action<Game> GameStarted;

        // 試合の決着を勝ち抜き戦に数えたあと。所持と進み具合はもう書いてある。
        public event Action<TournamentResult> RoundDecided;

        // 対戦の決着。引き分けなら null。勝ち抜き戦には数えない。両方の画面が同じ値を受ける。
        public event Action<Side?> OnlineDecided;

        // 対戦の相手との接続が、決着の前に切れたか、つなげなかったとき。理由は NetReasons のキーか通信路の理由で、組み替え画面に戻る。
        public event Action<string> OnlineClosed;

        public Content Content { get; private set; }

        public Career Career { get; private set; }

        public ArenaPhase Phase { get; private set; } = ArenaPhase.Loadout;

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public ArenaStage Stage => _stage;

        public Camera Camera => _camera;

        // 試合を始めるまで無い。試合が始まると、Camera に置いたものか、無ければ足したものを使う。
        public CameraRig Rig => _rig;

        public Look Look => _look;

        // Awake で KitHost から受けるまで、または UsePresentation で渡すまで null。
        public KitHost Kit => _kit;

        public SoundPlayer Sounds => _soundPlayer;

        public FeedbackPlayer Feedback => _feedbackPlayer;

        public SettingsMenuHost PauseMenu => _pauseMenu;

        public SoundCatalog SoundCatalog => _soundCatalog;

        public string SettingsPrefix => _settingsKeyPrefix;

        public KitHostParts KitParts => _kitParts;

        // ポーズの画面か、フォーカスを失って止めた画面が開いている。
        public bool IsPaused => TimeScaleArbiter.IsPaused;

        public string FirstRobotId => _firstRobotId;

        public int OpponentSeed => _opponentSeed;

        public string PartsSlot => _partsSlot;

        public string ProgressSlot => _progressSlot;

        public ushort NetPort => (ushort)Mathf.Clamp(_netPort, 1, ushort.MaxValue);

        public string NetStageId => _netStageId;

        // 対戦の間 (部屋を立ててから組み替えへ戻るまで) だけある。
        public NetMatch Net => _net;

        // 入れておくと、組み替えで組を決めたときに勝ち抜き戦でなくこの対戦を始める。起動の引数 -mode server か -mode client から入る。
        public NetRequest OnlineRequest { get; set; }

        // OnlineRequest の対戦を始めるたびに通信路を作る。空なら UDP を使う。開けなかった通信路は閉じられるので、毎回新しいものを返す。
        public Func<IMatchTransport> OnlineTransport { get; set; }

        // 手元の機体。勝ち抜き戦では参加の一覧の 1 番目、対戦に入った側では NetSeats.GuestRobotId になる。
        public int LocalRobotId => _net != null ? _net.LocalRobotId : Career.PlayerRobotId;

        // 手元の機体のほか (相手と味方) を動かす差し込み口。空なら Brain が動かし、null を入れると Brain に戻る。
        public IOpponentDriver Opponent
        {
            get => _opponent ?? (_brain ??= new BrainOpponent(_opponentSeed));
            set => _opponent = value;
        }

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではサンプルの Resources/GameKitArena のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.PartsFile, _parts.Asset)
            .Set(ResourcePaths.RobotsFile, _robots.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.BehaviorsFile, _behaviors.Asset)
            .Set(ResourcePaths.StarterFile, _starter.Asset)
            .Set(ResourcePaths.TournamentFile, _tournament.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.SoundsFile, _sounds.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset);

        public void Wire(ArenaStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        // files は ResourcePaths.DataFiles の名前をすべて持つ組 (ResourcePaths.NewFiles か FilesIn で作る)。
        public void Use(DataFileSet files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            // 1 つでも名前が欠けていれば、どの欄も替えずに断る。
            foreach (var name in ResourcePaths.DataFiles)
            {
                _ = files[name];
            }

            _tuning = files[ResourcePaths.TuningFile];
            _parts = files[ResourcePaths.PartsFile];
            _robots = files[ResourcePaths.RobotsFile];
            _stages = files[ResourcePaths.StagesFile];
            _behaviors = files[ResourcePaths.BehaviorsFile];
            _starter = files[ResourcePaths.StarterFile];
            _tournament = files[ResourcePaths.TournamentFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
            _sounds = files[ResourcePaths.SoundsFile];
            _feedback = files[ResourcePaths.FeedbackFile];
        }

        // 次に Play したとき、Awake が足す SoundPlayer にこのカタログを入れる。null なら Resources のカタログを使う。
        public void UseSoundCatalog(SoundCatalog catalog)
        {
            _soundCatalog = catalog;
        }

        // 鳴らす・揺らす・ポーズの部品。Awake は KitHost が用意したものを渡す。ゲームやテストは自分で置いた部品を渡せ、null の部品は使わない。
        // feedback の今の Spec を 1 人用の手触りとして持ち、通信の対戦ではそこからヒットストップを外したものに替える。
        public void UsePresentation(SoundPlayer sounds, FeedbackPlayer feedback, SettingsMenuHost pauseMenu)
        {
            _soundPlayer = sounds;
            _feedbackPlayer = feedback;
            _pauseMenu = pauseMenu;
            _offlineFeedback = feedback != null ? feedback.Spec : null;
            _onlineFeedback = _offlineFeedback != null ? WithoutHitStop(_offlineFeedback) : null;
            ApplyMatchRules();
        }

        // 所持と進み具合を書く置き場。Awake より前に入れなければ、Play では FileSaveStorage を使う。
        public void UseSaves(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // 次の LoadCareer から使う。シーンを組むときに入れれば Play でもそのスロットを読み書きする。
        public void UseSaveSlots(string partsSlot, string progressSlot)
        {
            if (!SaveSlotInfoSlots.IsValidBodySlot(partsSlot))
            {
                throw new ArgumentException("'" + partsSlot + "' cannot be a save slot", nameof(partsSlot));
            }

            if (!SaveSlotInfoSlots.IsValidBodySlot(progressSlot))
            {
                throw new ArgumentException("'" + progressSlot + "' cannot be a save slot", nameof(progressSlot));
            }

            if (string.Equals(partsSlot, progressSlot, StringComparison.Ordinal))
            {
                throw new ArgumentException("the owned parts and the progress need their own slots", nameof(progressSlot));
            }

            _partsSlot = partsSlot;
            _progressSlot = progressSlot;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset parts, TextAsset robots, TextAsset stages, TextAsset behaviors, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(parts, ResourcePaths.PartsPath),
                KitDataPaths.Source(robots, ResourcePaths.RobotsPath),
                KitDataPaths.Source(stages, ResourcePaths.StagesPath),
                KitDataPaths.Source(behaviors, ResourcePaths.BehaviorsPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はサンプルの Resources/GameKitArena のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.PartsFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.RobotsFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.StagesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.BehaviorsFile, ResourcePaths.Folder),
                problems);
        }

        // 空の欄はサンプルの Resources/GameKitArena/sounds.json を読む。読めなければ problems に残し、行の無いまま (カタログの Id のとおりに) 鳴らす。
        public static SoundSpec LoadSounds(DataFileSet files, ICollection<string> problems)
        {
            return ReadKitFile(files, ResourcePaths.SoundsFile, SoundJson.Parse, SoundSpec.Default, problems);
        }

        // 空の欄はサンプルの Resources/GameKitArena/feedback.json を読む。読めなければ problems に残し、手触りを出さない。
        public static FeedbackSpec LoadFeedback(DataFileSet files, ICollection<string> problems)
        {
            return ReadKitFile(files, ResourcePaths.FeedbackFile, FeedbackJson.Parse, FeedbackSpec.Default, problems);
        }

        // 通信の対戦で使う手触り。ヒットストップは全員の時間を遅くし、相手の進行とずれるので外し、振動と画面効果と音は残す。
        public static FeedbackSpec WithoutHitStop(FeedbackSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var entries = new List<FeedbackEntry>(spec.Feedbacks.Count);
            foreach (var entry in spec.Feedbacks)
            {
                entries.Add(entry.HasHitStop ? new FeedbackEntry(entry.Key, null, entry.Rumble, entry.ScreenEffect, entry.Sound) : entry);
            }

            return new FeedbackSpec(entries);
        }

        public SoundSpec ReadSounds(ICollection<string> problems)
        {
            return LoadSounds(Files, problems);
        }

        public FeedbackSpec ReadFeedback(ICollection<string> problems)
        {
            return LoadFeedback(Files, problems);
        }

        private static T ReadKitFile<T>(DataFileSet files, string name, Func<string, string, T> parse, T fallback, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(name, ResourcePaths.Folder);
            return ContentSourceReader.ReadOr(source, parse, fallback, Log.Tag, problems);
        }

        // 選んだ id が読んだ JSON に無くても遊べるよう、一覧の fallbackIndex 番目 (数を超えれば最後) に替え、替えたことを problems に残す。
        public static string PickRobot(Content content, string robotId, int fallbackIndex, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (robotId != null && content.Robots.Contains(robotId))
            {
                return robotId;
            }

            var robots = content.Robots.Robots;
            var fallback = robots[Mathf.Clamp(fallbackIndex, 0, robots.Count - 1)].Id;
            problems.Add(Log.PickMissing(RobotKind, robotId, fallback));
            return fallback;
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public Tournament ReadTournament(Content content, ICollection<string> problems)
        {
            return Career.ReadTournament(Read(_tournament, ResourcePaths.TournamentPath), content, problems);
        }

        public Holdings ReadStarter(Content content, ICollection<string> problems)
        {
            return Career.ReadStarter(Read(_starter, ResourcePaths.StarterPath), content, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // 選んだ機体で round の試合を作る。シーンの組み立てで、Play の最初の試合と同じステージと機体 (味方と相手も) を置くために使う。
        public Game CreateGame(Content content, TournamentRound round, ICollection<string> problems)
        {
            if (round == null)
            {
                throw new ArgumentNullException(nameof(round));
            }

            return new Game(content, ArenaTournament.EntrantsOf(round, PickRobot(content, _firstRobotId, 0, problems), null), round.StageId);
        }

        // 所持と進み具合をセーブから読み、無いか読めなければ starter.json の所持と最初の回から始める。storage が null なら読み書きしない。
        public Career LoadCareer(Content content, ISaveStorage storage, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var tournament = ReadTournament(content, problems);
            var owned = ReadStarter(content, problems);
            TournamentProgress progress = null;
            _partsSaves = null;
            _progressSaves = null;
            if (storage == null)
            {
                return new Career(content, tournament, owned, progress);
            }

            _partsSaves = HoldingsJson.OpenSaves(storage, BackupSaveSpec.Default, content.Armory, LogSave);
            _progressSaves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, tournament, LogSave);

            // 保存先の例外の型は実装ごとに違うので絞らない。読めなくても最初から遊べるようにし、理由を残す。
            try
            {
                if (HoldingsJson.TryLoad(_partsSaves, content.Armory, out var saved, _partsSlot))
                {
                    owned = saved;
                }
            }
            catch (Exception e)
            {
                problems.Add(Log.SaveUnreadable(_partsSlot, e.Message));
            }

            try
            {
                if (TournamentJson.TryLoad(_progressSaves, tournament, out var savedProgress, _progressSlot))
                {
                    progress = savedProgress;
                }
            }
            catch (Exception e)
            {
                problems.Add(Log.SaveUnreadable(_progressSlot, e.Message));
            }

            return new Career(content, tournament, owned, progress);
        }

        // content と career で遊び始め、組み替え画面を出す。Awake が読んだものを渡す。ゲームやテストは自分で作ったものを渡せる。
        public void Open(Content content, Career career)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            Career = career ?? throw new ArgumentNullException(nameof(career));
            if (!ReferenceEquals(career.Content, content))
            {
                throw new ArgumentException("the career was made for other content", nameof(career));
            }

            if (!_listening)
            {
                ArenaSignals.LocalRobot.Changed += OnLocalRobot;
                _listening = true;
            }

            ShowLoadout();
        }

        // 組み替え画面を出す。試合の途中なら決着させずに抜け、進み具合は変えない。
        public void ShowLoadout()
        {
            RequireCareer();
            CloseOnline();
            if (Career.IsPlaying)
            {
                Career.Abandon();
            }

            _keptView = null;
            _returnPending = false;
            _loadoutPending = false;
            Phase = ArenaPhase.Loadout;
            ArenaSignals.LocalRobot.Clear();
            ArenaSignals.Loadout.Publish(Career);
        }

        // Career の今の所持の組で、勝ち抜き戦の次の相手と試合を始める。組み替え画面が Career.Equip で決めた組を ArenaSignals.LocalRobot に出すと呼ばれる。
        // 決めずに替えたパーツは Career に入っていないので使わない。
        public void StartMatch()
        {
            RequireCareer();
            if (Phase != ArenaPhase.Loadout)
            {
                throw new InvalidOperationException("a match starts from the loadout; call ShowLoadout first");
            }

            SaveOwned();
            ArenaSignals.Loadout.ClearIfCurrent(Career);

            if (Game != null)
            {
                Unsubscribe(Game);
            }

            var problems = new List<string>();
            Game = Career.StartRound(PickRobot(Content, _firstRobotId, 0, problems));
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem);
            }

            Phase = ArenaPhase.Match;
            if (!ArenaSignals.LocalRobot.HasValue)
            {
                ArenaSignals.LocalRobot.Publish(Game.RobotOf(Career.PlayerRobotId).Build);
            }

            SettleKit();
            ApplyMatchRules();
            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            FrameMatch();
            GameStarted?.Invoke(Game);
        }

        // 組み替えで決めた組で、request の対戦の部屋を立てるか入る。相手と組を送り合って試合が始まるまで Connecting になる。
        // 開けなければ理由をログに出して組み替え画面に戻り、false を返す。transport はテストが通信路を差し替えるときに渡す。
        public bool StartOnline(NetRequest request, IMatchTransport transport = null)
        {
            if (OpenOnline(request, transport))
            {
                return true;
            }

            ShowLoadout();
            return false;
        }

        // 開けなければ理由をログに出して false を返し、組み替え画面へ戻すのは呼ぶ側に任せる。
        private bool OpenOnline(NetRequest request, IMatchTransport transport)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            RequireCareer();
            if (Phase != ArenaPhase.Loadout)
            {
                throw new InvalidOperationException("an online match starts from the loadout; call ShowLoadout first");
            }

            SaveOwned();
            ArenaSignals.Loadout.ClearIfCurrent(Career);

            var problems = new List<string>();
            var robotId = PickRobot(Content, _firstRobotId, 0, problems);
            var stageId = PickNetStage(problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem);
            }

            NetMatch net;
            try
            {
                net = NetMatch.Open(request, Content, robotId, Career.Equipment.Equipped, stageId, new NetSettings(_netTickRate, _netDelayTicks), transport);
            }
            catch (Exception e) when (e is InvalidOperationException || e is ArgumentException || e is System.Net.Sockets.SocketException)
            {
                Debug.LogError(Log.NetOpenFailed(e.Message));
                return false;
            }

            _net = net;
            _net.Started += OnNetStarted;
            _net.Ended += OnNetEnded;
            _net.Closed += OnNetClosed;
            _net.Rejected += OnNetRejected;
            _onlineFrame = Time.frameCount;
            Phase = ArenaPhase.Connecting;
            ApplyMatchRules();
            Debug.Log(request.Role == NetRole.Host ? Log.NetHosting(request.Port) : Log.NetJoining(request.Address, request.Port));
            return true;
        }

        // 対戦をやめて接続を閉じる。組み替え画面へは戻さないので、戻すときは ShowLoadout を呼ぶ。
        public void CloseOnline()
        {
            if (_net == null)
            {
                return;
            }

            var net = _net;
            _net = null;
            // 入った側の Game は進めていない写しなので、決着の後に切れてもカメラは最後に届いた機体の位置から外さない。
            var keep = !net.IsHost && net.Game != null && ReferenceEquals(net.Game, Game) && Phase == ArenaPhase.Result;
            _keptView = keep ? net.View : null;
            _keptRobotId = keep ? net.LocalRobotId : 0;
            net.Started -= OnNetStarted;
            net.Ended -= OnNetEnded;
            net.Closed -= OnNetClosed;
            net.Rejected -= OnNetRejected;
            net.Dispose();
            ApplyMatchRules();
        }

        // stages.json に無い id を選んでいても遊べるよう、一覧の 1 番目に替え、替えたことを problems に残す。
        private string PickNetStage(ICollection<string> problems)
        {
            if (!string.IsNullOrEmpty(_netStageId) && Content.HasStage(_netStageId))
            {
                return _netStageId;
            }

            var fallback = Content.Stages[0].Id;
            if (!string.IsNullOrEmpty(_netStageId))
            {
                problems.Add(Log.PickMissing(StageKind, _netStageId, fallback));
            }

            return fallback;
        }

        private static ContentSource Read(AssetOverride<TextAsset> slot, string resourcePath)
        {
            return KitDataPaths.Source(slot.Resolve(() => Resources.Load<TextAsset>(resourcePath)), resourcePath);
        }

        private static void LogSave(string message)
        {
            Debug.LogWarning(message);
        }

        private void Awake()
        {
            var problems = new List<string>();
            var content = ReadContent(problems);
            var career = LoadCareer(content, _storage ?? FileSaveStorage.CreateDefault(), problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError($"{Log.Tag} no input actions at Resources/{ResourcePaths.InputActionsPath}.json; the game cannot be played");
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError($"{Log.Tag} the input actions '{input.name}' could not be used: {e.Message}");
                enabled = false;
                return;
            }

            // 差し込み口が空のままなら、同じ GameObject に置いた思考のコンポーネントを使う。
            var driver = GetComponent<IOpponentDriver>();
            if (_opponent == null && driver is UnityEngine.Object component && component != null)
            {
                _opponent = driver;
            }

            PrepareKit();
            EnsureCamera();
            ReadOnlineRequest(Environment.GetCommandLineArgs());
            Open(content, career);
        }

        // KitHost は置いてある部品をそのまま使うので、sample の JSON とカタログを入れた SoundPlayer と FeedbackPlayer を先に置いてから用意させる。
        // 置いてあった部品は作り手が決めたものなので、sample の JSON で上書きしない。
        private void PrepareKit()
        {
            var problems = new List<string>();
            SoundPlayer sounds = null;
            FeedbackPlayer feedback = null;
            if ((_kitParts & KitHostParts.Sounds) != 0)
            {
                sounds = Ensure<SoundPlayer>(out var added);
                if (added)
                {
                    sounds.Use(ReadSounds(problems));
                    if (_soundCatalog != null)
                    {
                        sounds.Catalog = _soundCatalog;
                    }
                }
            }

            if ((_kitParts & KitHostParts.Feedback) != 0)
            {
                feedback = Ensure<FeedbackPlayer>(out var added);
                if (added)
                {
                    feedback.Use(ReadFeedback(problems));
                }
            }

            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            _kit = GetComponent<KitHost>();
            if (_kit == null)
            {
                _kit = gameObject.AddComponent<KitHost>();
            }

            if (!_kit.IsPrepared)
            {
                // 保存先の頭が使えなくても試合は遊べるので、止めずにポーズと設定の無いまま続ける。
                try
                {
                    _kit.Prepare(new KitHostOptions(_settingsKeyPrefix, Controls.Actions, Controls.MapName, Controls.Pause, _kitParts));
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
                {
                    Debug.LogError(Log.KitHostFailed(e.Message), this);
                }
            }

            if (_kit.IsPrepared)
            {
                UsePresentation(_kit.Sounds, _kit.Feedback, _kit.PauseMenu);
            }
            else
            {
                UsePresentation(sounds, feedback, null);
            }
        }

        // KitHost と同じ順に探し、同じ部品を使わせる。
        private T Ensure<T>(out bool added)
            where T : Component
        {
            var found = GetComponent<T>();
            if (found == null)
            {
                found = FindAnyObjectByType<T>();
            }

            added = found == null;
            return added ? gameObject.AddComponent<T>() : found;
        }

        // 引数が読めなくても勝ち抜き戦は遊べるので、止めずにログで知らせる。
        private void ReadOnlineRequest(string[] args)
        {
            try
            {
                OnlineRequest = NetRequest.FromArgs(args, NetPort) ?? OnlineRequest;
            }
            catch (ArgumentException e)
            {
                Debug.LogError(Log.NetOpenFailed(e.Message));
            }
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
            CloseOnline();
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            // 消えた後も CameraRig が古い Game の位置を読みに来ないよう、追う先を外す。Rig が先に消えていれば外す先も無い。
            if (_rig != null)
            {
                _rig.Unfollow();
            }

            if (_listening)
            {
                ArenaSignals.LocalRobot.Changed -= OnLocalRobot;
                _listening = false;
            }

            if (Career != null)
            {
                ArenaSignals.Loadout.ClearIfCurrent(Career);
            }

            // ポーズが止めたアクションを戻すのは Controls の Input Actions なので、消す前に閉じる。
            if (_pauseMenu != null)
            {
                _pauseMenu.Close();
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (_loadoutPending)
            {
                ShowLoadout();
                return;
            }

            // 対戦の部屋を立てて待つ間は、まだ Game が無い。
            if (Controls == null || (Game == null && _net == null))
            {
                return;
            }

            // ポーズの間の押下は設定の画面への操作なので、組み替えへ戻るのに数えない。
            var paused = IsPaused;
            if (Phase == ArenaPhase.Result)
            {
                // 押したフレームに組み替え画面を出すと、同じ Enter を画面が決めるキーとして受け、そのまま次の試合に入るので、次のフレームで出す。
                if (_returnPending)
                {
                    ShowLoadout();
                    return;
                }

                if (!paused && Controls.Restart.WasPressedThisFrame())
                {
                    _returnPending = true;
                }
            }
            else if (Phase == ArenaPhase.Connecting)
            {
                // 組み替えを決めた Enter と同じフレームの押下で、待つのをすぐにやめないようにする。
                if (!paused && Time.frameCount > _onlineFrame && Controls.Restart.WasPressedThisFrame())
                {
                    ShowLoadout();
                    return;
                }
            }

            var local = Phase == ArenaPhase.Match && !paused ? Controls.Read() : InputFrame.None;

            // 通信の対戦はヒットストップやポーズで変わる時間の速さに左右されない秒で進め、相手の進行とずれないようにする。
            Advance(local, _net != null ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        // 1 フレーム分進める。Update が読んだ手元の入力と経った秒で呼ぶ。Edit Mode では Update が走らないので、テストは直に呼ぶ。
        // 1 人用の試合はポーズの間は進めない。通信の対戦は相手の進行とずれないよう、ポーズの間も進め、決着の後も届く最後の様子で表示を止めるまで読む。
        public void Advance(InputFrame local, float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            SyncPauseTimeMode();
            deltaSeconds = Mathf.Min(deltaSeconds, MaxStepSeconds);
            if (_net != null)
            {
                UpdateOnline(Phase == ArenaPhase.Match ? local : InputFrame.None, deltaSeconds);
                return;
            }

            if (Phase != ArenaPhase.Match || Game == null || IsPaused)
            {
                return;
            }

            var localId = LocalRobotId;
            var inputs = InputsFor(Game);
            for (var i = 0; i < inputs.Length; i++)
            {
                inputs[i] = i == localId ? local : Opponent.Drive(Game, i, deltaSeconds);
            }

            var released = ReleasesOf(localId);
            Game.Step(inputs, deltaSeconds);
            if (ReleasesOf(localId) > released)
            {
                Cue(ArenaCues.Fire);
            }

            _stage.Sync(Game, _camera);
        }

        // 毎フレーム作り直さないよう、機体の数が変わったときだけ作る。
        private InputFrame[] InputsFor(Game game)
        {
            if (_inputs == null || _inputs.Length != game.Robots.Count)
            {
                _inputs = new InputFrame[game.Robots.Count];
            }

            return _inputs;
        }

        // 部屋を立てた側は NetMatch の中で Game を進めるので、手元の機体が撃ったかは前後の数で見る。入った側は届いた様子で表示する。
        private void UpdateOnline(InputFrame local, float deltaSeconds)
        {
            if (_net == null)
            {
                return;
            }

            var net = _net;
            var host = net.IsHost && net.Game != null;
            var released = host ? ReleasesOf(net.LocalRobotId) : 0;
            net.Update(local, deltaSeconds);

            // 切れて組み替えへ戻ったなら、もう表示しない。
            if (_net != net || Game == null || _stage == null || (Phase != ArenaPhase.Match && Phase != ArenaPhase.Result))
            {
                return;
            }

            if (host)
            {
                if (ReleasesOf(net.LocalRobotId) > released)
                {
                    Cue(ArenaCues.Fire);
                }

                _stage.Sync(Game, _camera);
            }
            else if (net.View.HasPose)
            {
                _stage.Sync(net.View, _camera);
            }
        }

        // 入った側の Game は進まないので、届いた様子を返す。決着の後に切れたなら、最後に届いた様子を残す。それ以外は null で、Game から引かせる。
        private MatchView CameraView()
        {
            if (_net != null && !_net.IsHost && _net.Game != null && ReferenceEquals(_net.Game, Game))
            {
                return _net.View;
            }

            return _net == null && _keptView != null && Phase == ArenaPhase.Result ? _keptView : null;
        }

        private int CameraRobotId()
        {
            return _net == null && _keptView != null && Phase == ArenaPhase.Result ? _keptRobotId : LocalRobotId;
        }

        // 回ごとにステージの広さが替わるので、試合を始めるたびに収め直す。
        private void FrameMatch()
        {
            if (_camera == null || Game == null)
            {
                return;
            }

            if (_rig == null || _rig.gameObject != _camera.gameObject)
            {
                _rig = _camera.GetComponent<CameraRig>();
                if (_rig == null)
                {
                    _rig = _camera.gameObject.AddComponent<CameraRig>();
                }
            }

            _rig.TargetCamera = _camera;
            MatchFraming.Follow(_rig, Game, CameraView, CameraRobotId);
            _rig.Snap();
        }

        private void OnLocalRobot(RobotBuild build)
        {
            if (build == null || Phase != ArenaPhase.Loadout || Career == null || _loadoutPending)
            {
                return;
            }

            if (OnlineRequest != null)
            {
                // LocalRobot を知らせている途中で Clear すると、後の購読者が null の後に古い組を受けるので、組み替えへ戻すのは次の Update にする。
                if (!OpenOnline(OnlineRequest, OnlineTransport?.Invoke()))
                {
                    _loadoutPending = true;
                }

                return;
            }

            StartMatch();
        }

        private void OnNetStarted(Game game)
        {
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            Game = game;
            Phase = ArenaPhase.Match;
            _returnPending = false;
            if (!ArenaSignals.LocalRobot.HasValue)
            {
                ArenaSignals.LocalRobot.Publish(game.RobotOf(LocalRobotId).Build);
            }

            SettleKit();
            SyncPauseTimeMode();
            Subscribe(game);
            EnsureStage();
            _stage.Place(game);
            FrameMatch();
            GameStarted?.Invoke(game);
        }

        private void OnNetEnded(Side? winner)
        {
            Cue(ArenaCues.OfEnd(winner, Game.SideOf(LocalRobotId)));
            Debug.Log(Log.Ended(winner, _net != null ? _net.ElapsedSeconds : 0d));
            Phase = ArenaPhase.Result;
            OnlineDecided?.Invoke(winner);
        }

        private void OnNetClosed(string reason)
        {
            // 決着の後に相手が組み替えへ戻って切れたなら、結果を出したまま Enter を待つ。
            if (Phase == ArenaPhase.Result)
            {
                CloseOnline();
                return;
            }

            Debug.LogWarning(Log.NetClosed(reason));
            OnlineClosed?.Invoke(reason);
            ShowLoadout();
        }

        private static void OnNetRejected(string reason, string detail)
        {
            Debug.LogWarning(Log.NetRejected(reason, detail));
        }

        private void RequireCareer()
        {
            if (Career == null)
            {
                throw new InvalidOperationException("open the bootstrap with the content and the career first");
            }
        }

        // 書けなくても決めた組は手元に残るので、遊びを止めずにログで知らせる。保存先の例外の型は実装ごとに違うので絞らない。
        private void SaveOwned()
        {
            if (_partsSaves == null)
            {
                return;
            }

            try
            {
                HoldingsJson.Save(_partsSaves, Career.Owned, _partsSlot);
            }
            catch (Exception e)
            {
                Debug.LogError(Log.SaveFailed(_partsSlot, e.Message));
                Debug.LogException(e);
            }
        }

        private void SaveResult(TournamentResult result)
        {
            if (_partsSaves == null || _progressSaves == null)
            {
                return;
            }

            try
            {
                ArenaTournamentJson.SaveResult(_partsSaves, _progressSaves, Career.Owned, result.Progress, _partsSlot, _progressSlot);
            }
            catch (Exception e)
            {
                Debug.LogError(Log.ProgressSaveFailed(_progressSlot, e.Message));
                Debug.LogException(e);
            }
        }

        // Game は弾を出したことをイベントで知らせず、出したその刻みで消えた弾は一覧にも残らないので、撃つ枠の出した回数の合計の増えで見る。
        private int ReleasesOf(int robotId)
        {
            return Game.ReleaseCountOf(robotId);
        }

        private void EnsureStage()
        {
            if (_stage != null && _stage.Fits(Game))
            {
                return;
            }

            // 勝ち抜き戦は回ごとにステージと相手が替わるので、シーンに組んだ最初の回と違えばその回の見た目を作り直す。
            if (_stage != null)
            {
                UnityObjects.DestroySafely(_stage.gameObject);
            }

            _stage = ArenaStage.Create(Game, _look);
        }

        private void EnsureCamera()
        {
            _camera = SceneCamera.Ensure(_camera, withListener: true);
        }

        private void Subscribe(Game game)
        {
            game.ShotLanded += OnShotLanded;
            game.ShotBlocked += OnShotBlocked;

            // 対戦の決着は両方の側へ NetMatch.Ended で届くので、勝ち抜き戦に数える OnEnded を通さない。
            if (_net == null)
            {
                game.Ended += OnEnded;
            }
        }

        private void Unsubscribe(Game game)
        {
            game.ShotLanded -= OnShotLanded;
            game.ShotBlocked -= OnShotBlocked;
            game.Ended -= OnEnded;
        }

        private void OnShotLanded(ShotHit hit, DownHit down) => Cue(ArenaCues.OfShot(hit, down, LocalRobotId));

        private void OnShotBlocked(Projectile projectile) => Cue(ArenaCues.Blocked);

        // 効果音は同じキーで鳴らし、feedback.json に同じキーの行があれば手触りも出す。どの出来事に手触りを付けるかをデータだけで決められるようにするため。
        private void Cue(string key)
        {
            if (key == null)
            {
                return;
            }

            if (_soundPlayer != null)
            {
                _soundPlayer.Play(key);
            }

            if (_feedbackPlayer != null && _feedbackPlayer.Spec.Find(key) != null)
            {
                _feedbackPlayer.Play(key);
            }
        }

        // 1 人用の試合はヒットストップを付け、ポーズで時間を止める。通信の対戦はどちらも相手の進行とずれるので外す。
        private void ApplyMatchRules()
        {
            if (_feedbackPlayer != null && _offlineFeedback != null)
            {
                var spec = _net != null ? _onlineFeedback : _offlineFeedback;
                if (!ReferenceEquals(_feedbackPlayer.Spec, spec))
                {
                    _feedbackPlayer.Use(spec);
                }

                if (_net != null)
                {
                    TimeScaleArbiter.Cancel(_feedbackPlayer.HitStopSpec.Reason);
                }
            }

            SyncPauseTimeMode();
        }

        // 開いている間は止め方を替えられないので、閉じているときに合わせる。1 人用の止め方は設定の画面のデータのものを使う。
        private void SyncPauseTimeMode()
        {
            var state = _pauseMenu != null ? _pauseMenu.State : null;
            if (state == null || state.IsOpen)
            {
                return;
            }

            state.TimeMode = _net != null ? PauseTimeMode.KeepRunning : _pauseMenu.Spec.TimeMode;
        }

        // 前の試合のポーズで止めた時間・ヒットストップ・振動を次の試合に持ち越さない。
        private void SettleKit()
        {
            if (_kit != null)
            {
                _kit.Settle();
            }
        }

        private void OnEnded(Side? winner)
        {
            Cue(ArenaCues.OfEnd(winner, Career.PlayerSide));
            Debug.Log(Log.Ended(winner, Game.ElapsedSeconds));

            var result = Career.Finish(winner);
            SaveResult(result);
            Phase = ArenaPhase.Result;
            Debug.Log(Log.RoundDecided(result.Outcome, result.Progress.Cleared, Career.Tournament.Rounds.Count, result.RewardItemId));
            RoundDecided?.Invoke(result);
        }
    }
}
