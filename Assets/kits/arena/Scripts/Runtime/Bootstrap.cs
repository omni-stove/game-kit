using System;
using System.Collections.Generic;
using Arena.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Arena.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を、RoundDecided で
    // 勝ち抜き戦の結果を受け取り、そのイベントと状態から自分の UI を作る。組み替え画面は ArenaSignals.Loadout を購読する側が出す。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 止まった後の 1 フレームで弾が壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

        public const string RobotKind = "robot";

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

        [SerializeField, Tooltip("手元の機体の見た目と名前を引く robots.json の id。能力は所持パーツの組から作る。無ければ一覧の 1 番目を使う")]
        private string _firstRobotId = RobotCatalog.BastionId;

        [SerializeField, Tooltip("相手を動かす Brain の種。同じ種なら同じ試合で同じ動きになる")]
        private int _opponentSeed;

        // 同じプロジェクトの別のゲーム (キットと Demo など) が、パーツの一覧の違う所持を同じスロットに書き合わないよう、スロット名を分けられるようにする。
        [SerializeField]
        private string _partsSlot = OwnedPartsJson.DefaultSlot;

        [SerializeField]
        private string _progressSlot = TournamentJson.DefaultSlot;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private ArenaStage _stage;

        [SerializeField]
        private Camera _camera;

        private IOpponentDriver _opponent;
        private BrainOpponent _brain;
        private AudioSource _audio;
        private ISaveStorage _storage;
        private SaveBundle _partsSaves;
        private SaveBundle _progressSaves;
        private LoadoutEditor _editor;
        private bool _listening;
        private bool _returnPending;

        public event Action<Game> GameStarted;

        // 試合の決着を勝ち抜き戦に数えたあと。所持と進み具合はもう書いてある。
        public event Action<TournamentResult> RoundDecided;

        public Content Content { get; private set; }

        public Career Career { get; private set; }

        public ArenaPhase Phase { get; private set; } = ArenaPhase.Loadout;

        // 組み替えの間だけある。
        public LoadoutEditor Editor => _editor;

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public ArenaStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string FirstRobotId => _firstRobotId;

        public int OpponentSeed => _opponentSeed;

        public string PartsSlot => _partsSlot;

        public string ProgressSlot => _progressSlot;

        // 2 機目を動かす差し込み口。空なら Brain が動かし、null を入れると Brain に戻る。
        public IOpponentDriver Opponent
        {
            get => _opponent ?? (_brain ??= new BrainOpponent(_opponentSeed));
            set => _opponent = value;
        }

        public bool IsReady => Game != null && Controls != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Arena のファイルを読む。
        public Files Files => new Files
        {
            Tuning = _tuning.Asset,
            Parts = _parts.Asset,
            Robots = _robots.Asset,
            Stages = _stages.Asset,
            Behaviors = _behaviors.Asset,
            Starter = _starter.Asset,
            Tournament = _tournament.Asset,
            InputActions = _inputActions.Asset,
        };

        public void Wire(ArenaStage stage, Camera camera)
        {
            _stage = stage;
            _camera = camera;
        }

        // 読むのは Awake の 1 度だけなので、シーンを組むときに入れる。Play の途中で入れても次に Play するまで使われない。
        public void Use(Files files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            _tuning = files.Tuning;
            _parts = files.Parts;
            _robots = files.Robots;
            _stages = files.Stages;
            _behaviors = files.Behaviors;
            _starter = files.Starter;
            _tournament = files.Tournament;
            _inputActions = files.InputActions;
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
                Source(tuning, ResourcePaths.TuningPath),
                Source(parts, ResourcePaths.PartsPath),
                Source(robots, ResourcePaths.RobotsPath),
                Source(stages, ResourcePaths.StagesPath),
                Source(behaviors, ResourcePaths.BehaviorsPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(new Files(), problems);
        }

        public static Content LoadContent(Files files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            return LoadContent(
                Resolve(files.Tuning, ResourcePaths.TuningPath),
                Resolve(files.Parts, ResourcePaths.PartsPath),
                Resolve(files.Robots, ResourcePaths.RobotsPath),
                Resolve(files.Stages, ResourcePaths.StagesPath),
                Resolve(files.Behaviors, ResourcePaths.BehaviorsPath),
                problems);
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
            return Career.ReadTournament(Source(Resolve(_tournament.Asset, ResourcePaths.TournamentPath), ResourcePaths.TournamentPath), content, problems);
        }

        public OwnedParts ReadStarter(Content content, ICollection<string> problems)
        {
            return Career.ReadStarter(Source(Resolve(_starter.Asset, ResourcePaths.StarterPath), ResourcePaths.StarterPath), content, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // 選んだ機体で round の試合を作る。シーンの組み立てで、Play の最初の試合と同じステージと機体を置くために使う。
        public Game CreateGame(Content content, TournamentRound round, ICollection<string> problems)
        {
            if (round == null)
            {
                throw new ArgumentNullException(nameof(round));
            }

            return new Game(content, PickRobot(content, _firstRobotId, 0, problems), round.RobotId, round.StageId);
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

            _partsSaves = OwnedPartsJson.OpenSaves(storage, BackupSaveSpec.Default, content.Parts, LogSave);
            _progressSaves = TournamentJson.OpenSaves(storage, BackupSaveSpec.Default, tournament, LogSave);

            // 保存先の例外の型は実装ごとに違うので絞らない。読めなくても最初から遊べるようにし、理由を残す。
            try
            {
                if (OwnedPartsJson.TryLoad(_partsSaves, content.Parts, out var saved, _partsSlot))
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
            if (Career.IsPlaying)
            {
                Career.Abandon();
            }

            _returnPending = false;
            _editor = Career.OpenLoadout();
            Phase = ArenaPhase.Loadout;
            ArenaSignals.LocalRobot.Clear();
            ArenaSignals.Loadout.Publish(_editor);
        }

        // 組み替えで決めた組で、勝ち抜き戦の次の相手と試合を始める。組み替え画面が決めた能力を ArenaSignals.LocalRobot に出すと呼ばれる。
        // 決めずに替えたパーツは使わない。
        public void StartMatch()
        {
            RequireCareer();
            if (Phase != ArenaPhase.Loadout || _editor == null)
            {
                throw new InvalidOperationException("a match starts from the loadout; call ShowLoadout first");
            }

            Career.Equip(_editor.Owned);
            SaveOwned();
            ArenaSignals.Loadout.ClearIfCurrent(_editor);
            _editor = null;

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
                ArenaSignals.LocalRobot.Publish(Game.First.Stats);
            }

            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            GameStarted?.Invoke(Game);
        }

        private static TextAsset Resolve(TextAsset asset, string resourcePath)
        {
            return new AssetOverride<TextAsset>(asset).Resolve(() => Resources.Load<TextAsset>(resourcePath));
        }

        private static Source Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new Source(asset.text, asset.name) : new Source(null, "Resources/" + resourcePath + ".json");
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

            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }

            EnsureCamera();
            Open(content, career);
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
                Unsubscribe(Game);
            }

            if (_listening)
            {
                ArenaSignals.LocalRobot.Changed -= OnLocalRobot;
                _listening = false;
            }

            ArenaSignals.Loadout.ClearIfCurrent(_editor);
            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Phase == ArenaPhase.Result)
            {
                // 押したフレームに組み替え画面を出すと、同じ Enter を画面が決めるキーとして受け、そのまま次の試合に入るので、次のフレームで出す。
                if (_returnPending)
                {
                    ShowLoadout();
                }
                else if (Controls.Restart.WasPressedThisFrame())
                {
                    _returnPending = true;
                }

                return;
            }

            if (Phase != ArenaPhase.Match)
            {
                return;
            }

            var deltaSeconds = Mathf.Min(Time.deltaTime, MaxStepSeconds);
            var first = Controls.Read();
            var second = Opponent.Drive(Game, Game.SecondId, deltaSeconds);
            var released = ReleasesOfFirst();
            Game.Step(first, second, deltaSeconds);
            if (ReleasesOfFirst() > released)
            {
                Play(_sounds.Fire);
            }

            _stage.Sync(Game, _camera);
        }

        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            CameraRig.Follow(_camera, Game, Game.FirstId);
        }

        private void OnLocalRobot(RobotStats stats)
        {
            if (stats == null || Phase != ArenaPhase.Loadout || _editor == null)
            {
                return;
            }

            StartMatch();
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
                OwnedPartsJson.Save(_partsSaves, Career.Owned, _partsSlot);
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
                TournamentJson.SaveResult(_partsSaves, _progressSaves, result, _partsSlot, _progressSlot);
            }
            catch (Exception e)
            {
                Debug.LogError(Log.ProgressSaveFailed(_progressSlot, e.Message));
                Debug.LogException(e);
            }
        }

        // Game は弾を出したことをイベントで知らせず、出したその刻みで消えた弾は一覧にも残らないので、銃・ボム・子機の出した回数の合計の増えで見る。
        private int ReleasesOfFirst()
        {
            return Game.EmitterOf(Game.FirstId, PartSlot.Gun).ReleaseCount
                + Game.EmitterOf(Game.FirstId, PartSlot.Bomb).ReleaseCount
                + Game.EmitterOf(Game.FirstId, PartSlot.Pod).ReleaseCount;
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
                if (Application.isPlaying)
                {
                    Destroy(_stage.gameObject);
                }
                else
                {
                    DestroyImmediate(_stage.gameObject);
                }
            }

            _stage = ArenaStage.Create(Game, _look);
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

            if (_camera.GetComponent<AudioListener>() == null)
            {
                _camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private void Subscribe(Game game)
        {
            game.ShotLanded += OnShotLanded;
            game.ShotBlocked += OnShotBlocked;
            game.Ended += OnEnded;
        }

        private void Unsubscribe(Game game)
        {
            game.ShotLanded -= OnShotLanded;
            game.ShotBlocked -= OnShotBlocked;
            game.Ended -= OnEnded;
        }

        private void Play(AssetOverride<AudioClip> clip)
        {
            if (_audio != null && clip.IsSet)
            {
                _audio.PlayOneShot(clip.Asset);
            }
        }

        private void OnShotLanded(ShotHit hit, DownHit down)
        {
            if (down == DownHit.Missed)
            {
                return;
            }

            if (down == DownHit.KnockedDown)
            {
                Play(_sounds.KnockedDown);
            }
            else if (hit.OwnerId == Game.FirstId)
            {
                Play(_sounds.Hit);
            }
            else if (hit.TargetId == Game.FirstId)
            {
                Play(_sounds.Hurt);
            }
        }

        private void OnShotBlocked(Projectile projectile) => Play(_sounds.Blocked);

        private void OnEnded(Side? winner)
        {
            Play(!winner.HasValue ? _sounds.Draw : winner.Value == Game.SideOf(Game.FirstId) ? _sounds.Won : _sounds.Lost);
            Debug.Log(Log.Ended(winner, Game.ElapsedSeconds));

            var result = Career.Finish(winner);
            SaveResult(result);
            Phase = ArenaPhase.Result;
            Debug.Log(Log.RoundDecided(result.Outcome, result.Progress.Cleared, Career.Tournament.Rounds.Count, result.RewardPartId));
            RoundDecided?.Invoke(result);
        }
    }
}
