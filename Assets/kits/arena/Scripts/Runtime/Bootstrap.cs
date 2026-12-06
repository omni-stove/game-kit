using System;
using System.Collections.Generic;
using Arena.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Arena.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // そのイベントと状態から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        // 止まった後の 1 フレームで弾が壁を抜けないよう、1 回に進める時間を抑える。
        public const float MaxStepSeconds = 0.1f;

        public const string RobotKind = "robot";
        public const string StageKind = "stage";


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
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("手元で動かす 1 機目の robots.json の id。無ければ一覧の 1 番目を使う")]
        private string _firstRobotId = RobotCatalog.BastionId;

        [SerializeField, Tooltip("相手の 2 機目の robots.json の id。無ければ一覧の 2 番目 (1 機しか無ければ 1 番目) を使う")]
        private string _secondRobotId = RobotCatalog.SwiftId;

        [SerializeField, Tooltip("stages.json の id。無ければ一覧の 1 番目を使う")]
        private string _stageId = StageSpec.OpenId;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private ArenaStage _stage;

        [SerializeField]
        private Camera _camera;

        private IOpponentDriver _opponent = IdleOpponent.Instance;
        private AudioSource _audio;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public ArenaStage Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string FirstRobotId => _firstRobotId;

        public string SecondRobotId => _secondRobotId;

        public string StageId => _stageId;

        // 2 機目を動かす差し込み口。null を入れると何もしない相手に戻る。
        public IOpponentDriver Opponent
        {
            get => _opponent;
            set => _opponent = value ?? IdleOpponent.Instance;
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
            _inputActions = files.InputActions;
        }

        // 次の NewGame から使う。シーンを組むときに入れれば、Play でもその組み合わせで始まる。
        public void Choose(string firstRobotId, string secondRobotId, string stageId)
        {
            _firstRobotId = firstRobotId;
            _secondRobotId = secondRobotId;
            _stageId = stageId;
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
                new AssetOverride<TextAsset>(files.Tuning).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.TuningPath)),
                new AssetOverride<TextAsset>(files.Parts).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.PartsPath)),
                new AssetOverride<TextAsset>(files.Robots).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.RobotsPath)),
                new AssetOverride<TextAsset>(files.Stages).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.StagesPath)),
                new AssetOverride<TextAsset>(files.Behaviors).Resolve(() => Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)),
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

        public static string PickStage(Content content, string stageId, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            if (content.HasStage(stageId))
            {
                return stageId;
            }

            var fallback = content.Stages[0].Id;
            problems.Add(Log.PickMissing(StageKind, stageId, fallback));
            return fallback;
        }

        // 選んだ機体とステージで試合を作る。シーンの組み立てと Play で同じ組み合わせになるよう、ここ 1 か所で決める。
        public Game CreateGame(Content content, ICollection<string> problems)
        {
            return new Game(
                content,
                PickRobot(content, _firstRobotId, 0, problems),
                PickRobot(content, _secondRobotId, 1, problems),
                PickStage(content, _stageId, problems));
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        public void NewGame()
        {
            if (Game != null)
            {
                Unsubscribe(Game);
            }

            var problems = new List<string>();
            Game = CreateGame(Content, problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem);
            }

            Subscribe(Game);
            EnsureStage();
            _stage.Place(Game);
            Game.Start();
            GameStarted?.Invoke(Game);
        }

        private static Source Source(TextAsset asset, string resourcePath)
        {
            return asset != null ? new Source(asset.text, asset.name) : new Source(null, "Resources/" + resourcePath + ".json");
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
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
            if (_opponent is IdleOpponent && driver is UnityEngine.Object component && component != null)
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
            NewGame();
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

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            if (Game.State == GameModeState.Ended)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                return;
            }

            var deltaSeconds = Mathf.Min(Time.deltaTime, MaxStepSeconds);
            var first = Controls.Read();
            var second = _opponent.Drive(Game, Game.SecondId, deltaSeconds);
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

            // ステージや機体がシーンを組んだときと違えば、組み直さなくても遊べるよう Play の間だけ作り直す。
            if (_stage != null)
            {
                Debug.LogWarning($"{Log.Tag} the stage in the scene does not match the match; rebuilding it for this play (rerun the scene builder to keep it)");
                Destroy(_stage.gameObject);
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
        }
    }
}
