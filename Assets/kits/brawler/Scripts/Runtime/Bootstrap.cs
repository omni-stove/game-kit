using System;
using System.Collections.Generic;
using Brawler.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Brawler.Runtime
{
    // 画面の文 (HUD) を持たないのは、キットの進行から表示の文と UI の型を外すため。ゲームは GameStarted で Game を受け取り、
    // GameEventRaised と Game の状態 (Lives・Score・PlayerFighter など) から自分の UI を作る。
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField]
        private AssetOverride<TextAsset> _moves;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _stages;

        [SerializeField]
        private AssetOverride<TextAsset> _view;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("ヒットストップの強さの JSON。空なら Resources/" + HitStopJson.ResourcePath + " を読み、それも無ければ core の既定値を使う")]
        private AssetOverride<TextAsset> _hitStop;

        [SerializeField, Tooltip("遊ぶステージの Id (stages.json の id)。空なら最初のステージ")]
        private string _stageId;

        [SerializeField, Tooltip("当てたときに時間を遅くするか。Off ならフレームで二人だけを止める")]
        private SlowMotion _slowMotion = SlowMotion.On;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("当てたときの画面効果。空ならカメラに足す")]
        private ScreenEffects _screenEffects;

        private readonly TimeScaleArbitration _arbitration = new TimeScaleArbitration();
        private readonly List<GameEvent> _events = new List<GameEvent>();
        private readonly List<BrawlEvent> _brawlEvents = new List<BrawlEvent>();
        private readonly HashSet<string> _reportedStrengths = new HashSet<string>(StringComparer.Ordinal);
        private FixedStep _steps;
        private readonly ButtonLatch _presses = new ButtonLatch();
        private InputFrame _input;
        private Stage _stage;
        private CameraRig _rig;
        private AudioSource _audio;

        public event Action<Game> GameStarted;

        // Game が出した出来事。ゲームの UI や演出はこれを聞く。
        public event Action<GameEvent> GameEventRaised;

        public Content Content { get; private set; }

        public ViewSpec View { get; private set; }

        public HitStop HitStop { get; private set; }

        public Game Game { get; private set; }

        public Controls Controls { get; private set; }

        public Stage Stage => _stage;

        public Camera Camera => _camera;

        // 自機を追ってカメラを置く。Awake でカメラに付ける。
        public CameraRig Rig => _rig;

        public ScreenEffects ScreenEffects => _screenEffects;

        public Look Look => _look;

        public Sounds Sounds => _sounds;

        public string StageId => _stageId ?? string.Empty;

        public bool IsReady => Game != null && Controls != null && _stage != null;

        // 差し替えの欄に入っている JSON。空の欄は null で、Play ではキットの Resources/Brawler のファイルを読む。
        public DataFileSet Files => ResourcePaths.NewFiles()
            .Set(ResourcePaths.TuningFile, _tuning.Asset)
            .Set(ResourcePaths.MovesFile, _moves.Asset)
            .Set(ResourcePaths.EnemiesFile, _enemies.Asset)
            .Set(ResourcePaths.StagesFile, _stages.Asset)
            .Set(ResourcePaths.ViewFile, _view.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset);

        public void Wire(Camera camera)
        {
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
            _moves = files[ResourcePaths.MovesFile];
            _enemies = files[ResourcePaths.EnemiesFile];
            _stages = files[ResourcePaths.StagesFile];
            _view = files[ResourcePaths.ViewFile];
            _inputActions = files[ResourcePaths.InputActionsFile];
        }

        public void UseStage(string stageId)
        {
            _stageId = stageId;
        }

        // シーンの組み立てと Play で同じ読み方をするよう、読む元を差し替えの参照か Resources から決めるところまでをここに置く。
        public static Content LoadContent(TextAsset tuning, TextAsset moves, TextAsset enemies, TextAsset stages, ICollection<string> problems)
        {
            return ContentJson.Read(
                KitDataPaths.Source(tuning, ResourcePaths.TuningPath),
                KitDataPaths.Source(moves, ResourcePaths.MovesPath),
                KitDataPaths.Source(enemies, ResourcePaths.EnemiesPath),
                KitDataPaths.Source(stages, ResourcePaths.StagesPath),
                problems);
        }

        public static Content LoadContentFromResources(ICollection<string> problems)
        {
            return LoadContent(ResourcePaths.NewFiles(), problems);
        }

        // 空の欄はキットの Resources/Brawler のファイルで埋めて読む。
        public static Content LoadContent(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var resolved = files.WithResources(ResourcePaths.Folder);
            return ContentJson.Read(
                resolved.Source(ResourcePaths.TuningFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.MovesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.EnemiesFile, ResourcePaths.Folder),
                resolved.Source(ResourcePaths.StagesFile, ResourcePaths.Folder),
                problems);
        }

        public static ViewSpec LoadView(DataFileSet files, ICollection<string> problems)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var source = files.WithResources(ResourcePaths.Folder).Source(ResourcePaths.ViewFile, ResourcePaths.Folder);
            return ViewJson.Read(source.Text, source.Name, problems);
        }

        // Awake の外でも同じ読み方を確かめられるよう、差し替えの参照を先に見て空なら Resources を読むところを分ける。
        public Content ReadContent(ICollection<string> problems)
        {
            return LoadContent(Files, problems);
        }

        public ViewSpec ReadView(ICollection<string> problems)
        {
            return LoadView(Files, problems);
        }

        public HitStopSpec ReadHitStop(ICollection<string> problems)
        {
            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var asset = _hitStop.Resolve(() => Resources.Load<TextAsset>(HitStopJson.ResourcePath));
            if (asset == null)
            {
                return HitStopSpec.Default;
            }

            try
            {
                return HitStopJson.Parse(asset.text, asset.name);
            }
            catch (TuningJsonException e)
            {
                problems.Add(ContentLog.SourceRejected(Log.Tag, e.Message));
                return HitStopSpec.Default;
            }
        }

        public TextAsset ResolveInputActions()
        {
            return _inputActions.Resolve(() => Resources.Load<TextAsset>(ResourcePaths.InputActionsPath));
        }

        // 欄の Id のステージが無ければ、遊べないままにせず最初のステージで始め、その旨を problems に残す。
        public static StageSpec ChooseStage(Content content, string stageId, ICollection<string> problems)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var first = content.Stages.Stages[0];
            if (string.IsNullOrWhiteSpace(stageId))
            {
                return first;
            }

            var found = content.Stages.Find(stageId.Trim());
            if (found != null)
            {
                return found;
            }

            problems.Add(Log.StageMissing(stageId.Trim(), first.Id));
            return first;
        }

        public void NewGame()
        {
            if (Content == null || View == null || HitStop == null)
            {
                throw new InvalidOperationException("the content is read in Awake; call NewGame after it");
            }

            var problems = new List<string>();
            var stage = ChooseStage(Content, _stageId, problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem, this);
            }

            RestoreTime();
            Game = new Game(Content, stage.Id, HitStop, _slowMotion, false);
            _steps = new FixedStep(Content.Tuning.StepsPerSecond, Content.Tuning.MaxStepsPerFrame);
            _input = InputFrame.None;
            _presses.Clear();
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }

            _stage = Stage.Create(Game, _look, View);
            FollowPlayer();
            Debug.Log(Log.Started(stage.Id, stage.Sections.Count, Game.Lives), this);
            GameStarted?.Invoke(Game);
        }

        private void Awake()
        {
            var problems = new List<string>();
            Content = ReadContent(problems);
            View = ReadView(problems);
            HitStop = new HitStop(ReadHitStop(problems), _arbitration);
            foreach (var problem in problems)
            {
                Debug.LogError(problem, this);
            }

            var input = ResolveInputActions();
            if (input == null)
            {
                Debug.LogError(Log.NoInputActions(KitDataPaths.SourceName(ResourcePaths.InputActionsPath)), this);
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.InputActionsRejected(input.name, e.Message), this);
                enabled = false;
                return;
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

        // 止めている途中で無効にしたり Play を抜けたりしても、遅い時間を残さない。
        private void OnDisable()
        {
            Controls?.Disable();
            RestoreTime();
        }

        private void OnDestroy()
        {
            RestoreTime();
            Controls?.Dispose();
            Controls = null;
            if (_stage != null)
            {
                Destroy(_stage.gameObject);
            }
        }

        private void Update()
        {
            if (!IsReady)
            {
                return;
            }

            StepTime(Time.unscaledDeltaTime);
            if (Game.IsOver)
            {
                if (Controls.Restart.WasPressedThisFrame())
                {
                    NewGame();
                }

                return;
            }

            _input = Controls.Read();
            _presses.Add(_input.Presses);
            var steps = _steps.Advance(Time.deltaTime);
            for (var i = 0; i < steps && !Game.IsOver; i++)
            {
                _events.Clear();
                _brawlEvents.Clear();
                Game.Step(_input.WithPresses(_presses.TakePresses()), _events, _brawlEvents);
                Report();
            }

            _stage.Sync(Game);
        }

        // 置き場所は CameraRig が LateUpdate で決めるので、ここでは透視と描く奥行きだけを合わせる。
        private void LateUpdate()
        {
            if (!IsReady || _camera == null)
            {
                return;
            }

            BeltCamera.Lens(_camera, View);
        }

        // 区画の中で映す範囲の真ん中を追わせ、始めの位置へすぐ置く。Game を作り直したときに、新しい Game の自機へ付け直す。
        private void FollowPlayer()
        {
            if (_rig == null)
            {
                return;
            }

            // 帯を横から映すカメラを、速さで寄せたり傾けたりしないよう、手触りには止まっている入力を渡す。
            _rig.Follow(
                () => BeltCamera.Focus(BeltCamera.TargetX(Game, View, Aspect()), View, Content.Tuning.LaneDepth).ToNumerics(),
                () => default(CameraFeelInput));
            _rig.Snap();
        }

        private float Aspect()
        {
            return _camera != null && _camera.aspect > 0f ? _camera.aspect : 16f / 9f;
        }

        private void StepTime(float realDeltaSeconds)
        {
            if (_arbitration.Step(
                Mathf.Max(0f, realDeltaSeconds), false, Time.timeScale, Time.fixedDeltaTime, null, out var timeScale, out var fixedDeltaTime))
            {
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
            }
        }

        private void RestoreTime()
        {
            if (!_arbitration.HasRequests && !_arbitration.IsApplied)
            {
                return;
            }

            _arbitration.CancelAll();
            if (_arbitration.Step(0f, false, Time.timeScale, Time.fixedDeltaTime, null, out var timeScale, out var fixedDeltaTime))
            {
                Time.timeScale = timeScale;
                Time.fixedDeltaTime = fixedDeltaTime;
            }
        }

        private void EnsureCamera()
        {
            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_camera == null)
            {
                _camera = new GameObject("Camera").AddComponent<Camera>();
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Color.black;
            }

            _rig = _camera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _camera.gameObject.AddComponent<CameraRig>();
            }

            _rig.TargetCamera = _camera;
            _rig.UseFollow(View.CameraFollow);
            _rig.BaseFov = View.FieldOfView;
            _rig.Offset = BeltCamera.Offset(View);
            BeltCamera.Lens(_camera, View);

            if (_screenEffects == null)
            {
                _screenEffects = _camera.GetComponent<ScreenEffects>();
                if (_screenEffects == null)
                {
                    _screenEffects = _camera.gameObject.AddComponent<ScreenEffects>();
                }
            }
        }

        private void Report()
        {
            foreach (var e in _brawlEvents)
            {
                OnStruck(e);
            }

            foreach (var e in _events)
            {
                Debug.Log(Log.Line(e), this);
                OnHappened(e);
                GameEventRaised?.Invoke(e);
            }
        }

        private void OnStruck(BrawlEvent e)
        {
            var player = Game.Player;
            switch (e.Kind)
            {
                case BrawlEventKind.Hit:
                    Play(e.Target == player ? _sounds.PlayerHurt : _sounds.Hit);
                    Pulse(View.HitPulse);
                    ReportHitStop(e.HitStop);
                    break;
                case BrawlEventKind.Grabbed:
                    Play(_sounds.Grab);
                    break;
                case BrawlEventKind.SpecialPaid:
                    Play(_sounds.Special);
                    Pulse(View.SpecialPulse);
                    break;
            }
        }

        private void OnHappened(GameEvent e)
        {
            switch (e.Kind)
            {
                case GameEventKind.SectionLocked:
                    Play(_sounds.SectionLocked);
                    break;
                case GameEventKind.SectionCleared:
                    Play(_sounds.SectionCleared);
                    break;
                case GameEventKind.KnockedDown:
                    Play(_sounds.KnockDown);
                    break;
                case GameEventKind.Defeated:
                    Play(_sounds.Defeated);
                    break;
                case GameEventKind.PropBroken:
                    Play(_sounds.PropBroken);
                    break;
                case GameEventKind.PickedUp:
                    Play(_sounds.PickedUp);
                    break;
                case GameEventKind.LifeLost:
                    Play(_sounds.LifeLost);
                    break;
                case GameEventKind.Won:
                    Play(_sounds.Won);
                    break;
                case GameEventKind.Lost:
                    Play(_sounds.Lost);
                    break;
            }
        }

        // 技の JSON に書いた強さがヒットストップの JSON に無いと止まらないので、強さごとに 1 度だけ知らせる。
        private void ReportHitStop(HitStopResult result)
        {
            if (result.Outcome == HitStopOutcome.UnknownStrength && _reportedStrengths.Add(result.StrengthId ?? string.Empty))
            {
                Debug.LogWarning($"{HitStop.Format(result)}; add it to the strengths of the hit stop data", this);
            }
        }

        private void Pulse(string pulseId)
        {
            if (_screenEffects != null && !string.IsNullOrEmpty(pulseId))
            {
                _screenEffects.Pulse(pulseId);
            }
        }

        private void Play(AssetOverride<AudioClip> clip)
        {
            clip.Play(_audio);
        }
    }
}
