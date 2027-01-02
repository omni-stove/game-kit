using System;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;
using NumericsVector3 = System.Numerics.Vector3;

namespace Rpg.Runtime
{
    // ゲームは GameStarted で Game を受け取り、そのイベントと状態から自分の UI を足せる。
    // キットが見せるのはフィールドで、台詞は core のメッセージ窓に出す。画面の文はキーで引き、進行 (Rpg.Core) には表示の文と UI の型を持たせない。
    public sealed class Bootstrap : MonoBehaviour
    {
        public const string DefaultBattleMusicArea = "rpg.battle";

        public const string DefaultSettingsKeyPrefix = "Rpg";

        // ヒットストップは使わない。コマンドを選んで進める戦闘で時間を遅くしても、当たりの重さにならないため。
        public const KitHostParts HostParts = KitHostParts.All & ~KitHostParts.HitStop;

        [SerializeField]
        private AssetOverride<TextAsset> _stats;

        [SerializeField]
        private AssetOverride<TextAsset> _levelCurve;

        [SerializeField]
        private AssetOverride<TextAsset> _members;

        [SerializeField]
        private AssetOverride<TextAsset> _enemies;

        [SerializeField]
        private AssetOverride<TextAsset> _skills;

        [SerializeField]
        private AssetOverride<TextAsset> _items;

        [SerializeField]
        private AssetOverride<TextAsset> _gear;

        [SerializeField]
        private AssetOverride<TextAsset> _maps;

        [SerializeField]
        private AssetOverride<TextAsset> _troops;

        [SerializeField]
        private AssetOverride<TextAsset> _rules;

        [SerializeField]
        private AssetOverride<TextAsset> _field;

        [SerializeField]
        private AssetOverride<TextAsset> _fieldScripts;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("効果音のキーごとのクリップ・音量・間引きの JSON。空なら Resources/" + DataFiles.Folder + "/" + DataFiles.SoundsFile + " を読む")]
        private AssetOverride<TextAsset> _soundsData;

        [SerializeField, Tooltip("戦闘の被弾・撃破とエンカウントの振動の JSON。空なら Resources/" + DataFiles.Folder + "/" + DataFiles.FeedbackFile + " を読む")]
        private AssetOverride<TextAsset> _feedbackData;

        [SerializeField, Tooltip("Touchscreen のある機器で出すタッチ操作の並べ方の JSON。空なら Resources/" + DataFiles.Folder + "/" + DataFiles.TouchControlsFile + " を読む")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField, Tooltip("クリップの Id (sounds.json の clips に書く値) ごとの効果音。空なら Resources のカタログを使い、それも無ければ効果音を鳴らさない")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("タイトル・遊んでいる間・勝ち・負け・クリアの曲と、マップの visualId をエリアの Id にした曲。空なら Resources のカタログを使い、それも無ければ無音")]
        private MusicCatalog _musicCatalog;

        [SerializeField, Tooltip("戦闘の間に流す曲の、MusicCatalog のエリアの Id。マップの visualId と重ならない Id にする")]
        private string _battleMusicArea = DefaultBattleMusicArea;

        [SerializeField, Tooltip("音量・操作・キーの割り当ての設定を保存するキーの頭")]
        private string _settingsKeyPrefix = DefaultSettingsKeyPrefix;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private MessageWindow _window;

        [SerializeField, Tooltip("イベントの選択肢を出す部品の Prefab (ChoiceView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<ChoiceView> _choicePrefab;

        [SerializeField]
        private FieldView _view;

        [SerializeField]
        private Camera _camera;

        [SerializeField, Tooltip("出会いの乱数の種。同じ種なら同じ歩き方で同じ歩数に出会う")]
        private int _seed;

        private SoundPlayer _soundPlayer;
        private FeedbackPlayer _feedback;
        private MusicPlayback _music;
        private KitHost _host;
        private SettingsMenuHost _pauseMenu;

        // ポーズの間に Tick を受けたか。閉じた後の最初の Tick では押下を捨て、ポーズを閉じた押下を遊びに持ち込まない。
        private bool _pausedLastTick;
        private CameraRig _rig;
        private TextLookup _text = new TextLookup(null);
        private StoryScriptRunner _event;

        // 並べているマップの Id。移った先が別のマップかを見分けるのに使う。
        private string _shownMapId;

        // 壁に向かって押し続けている間、当たる音を 1 度だけ鳴らすため。
        private FieldDirection? _bumpedToward;

        private StoryChoicePresenter _choices;

        // イベントの間に前のフレームで押していた向き。押し続けても選択肢を 1 つずつしか動かさないため。
        private FieldDirection? _heldInEvent;

        public event Action<Game> GameStarted;

        public Content Content { get; private set; }

        public FieldContent FieldContent { get; private set; }

        // GameStarted の前に新しいゲームのものに替わる。
        public Game Game { get; private set; }

        public Field Field { get; private set; }

        public Controls Controls { get; private set; }

        public MessageWindow Window => _window;

        public FieldView View => _view;

        public Camera Camera => _camera;

        public CameraRig Rig => _rig;

        public Look Look => _look;

        // フィールド・メニュー・戦闘で 1 つを使う。Begin の前は null。
        public SoundPlayer Sounds => _soundPlayer;

        public FeedbackPlayer Feedback => _feedback;

        public MusicPlayback Music => _music;

        // Play の Awake で用意する。EditMode では Use(KitHost) で渡すまで null。
        public KitHost Host => _host;

        public bool IsPaused => _host != null && _host.IsPaused;

        public bool CanOpenSettings => _pauseMenu != null && _pauseMenu.IsConfigured;

        public string BattleMusicArea => string.IsNullOrWhiteSpace(_battleMusicArea) ? DefaultBattleMusicArea : _battleMusicArea.Trim();

        public string SettingsKeyPrefix => string.IsNullOrWhiteSpace(_settingsKeyPrefix) ? DefaultSettingsKeyPrefix : _settingsKeyPrefix.Trim();

        // Begin より前に入れる。後から入れると、作った SoundPlayer と MusicPlayback には入らない。
        public SoundCatalog SoundCatalog
        {
            get => _soundCatalog;
            set => _soundCatalog = value;
        }

        public MusicCatalog MusicCatalog
        {
            get => _musicCatalog;
            set => _musicCatalog = value;
        }

        public TextLookup Text => _text;

        public bool IsReady => Game != null && Controls != null;

        // イベントが選択肢を出して選ぶのを待っているか
        public bool IsChoosing => _event != null && ChoicePresenter.IsChoosing;

        // イベントの選択肢 (StoryScriptRunner.Options) の中の今指している番号
        public int SelectedOption => ChoicePresenter.Selected;

        public ChoiceView Choices => ChoicePresenter.View;

        // イベントの選択肢を見せて選ばせるつなぎ。
        public StoryChoicePresenter ChoicePresenter
        {
            get
            {
                if (_choices == null)
                {
                    _choices = new StoryChoicePresenter(() => StandIns.CreateOrPrefab<ChoiceView, StandInChoiceView>(_choicePrefab, transform, "Choices (stand-in)"));
                    _choices.Use(_text);
                    _choices.Moved += OnChoiceMoved;
                    _choices.Choosing += OnChoosing;
                }

                return _choices;
            }
        }

        // false なら Update で自分の操作を読まず、Tick を呼ぶ側 (Adventure) に任せる。戦闘やメニューの間に同じキーでフィールドを動かさないため。
        public bool TicksItself { get; set; } = true;

        // 欄に入れた JSON。空の欄は Play の始めに Resources/Rpg のファイルで埋める。
        public DataFileSet Data
        {
            get
            {
                var files = DataFiles.Create()
                    .Set(DataFiles.InputActionsFile, _inputActions.Asset)
                    .Set(DataFiles.SoundsFile, _soundsData.Asset)
                    .Set(DataFiles.FeedbackFile, _feedbackData.Asset)
                    .Set(DataFiles.TouchControlsFile, _touchControls.Asset);
                foreach (var file in ContentFiles.All)
                {
                    files.Set(file, Slot(file).Asset);
                }

                foreach (var file in FieldFiles.All)
                {
                    files.Set(file, Slot(file).Asset);
                }

                return files;
            }
        }

        public void Wire(MessageWindow window, FieldView view, Camera camera)
        {
            _window = window;
            _view = view;
            _camera = camera;
        }

        // シーンビルダーがキットの外の JSON を欄に入れる口。Play の Awake はここで入れたファイルを読む。
        public void UseData(DataFileSet data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            foreach (var file in ContentFiles.All)
            {
                Slot(file) = data.Get(file);
            }

            foreach (var file in FieldFiles.All)
            {
                Slot(file) = data.Get(file);
            }

            _inputActions = data[DataFiles.InputActionsFile];
            _soundsData = data[DataFiles.SoundsFile];
            _feedbackData = data[DataFiles.FeedbackFile];
            _touchControls = data[DataFiles.TouchControlsFile];
        }

        // 台詞・話者・選択肢の文をこれで引く。渡さなければキーをそのまま見せる。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            if (_window != null)
            {
                _window.Use(text);
            }

            ChoicePresenter.Use(text);
        }

        // 次にマップを並べるときから効く。
        public void Use(Look look)
        {
            _look = look ?? throw new ArgumentNullException(nameof(look));
            if (_view != null)
            {
                _view.Use(look);
                if (_camera != null)
                {
                    _view.Aim(_camera);
                }
            }

            if (_rig != null)
            {
                _rig.Offset = new Vector3(0f, 0f, -_look.CameraDistance);
                _rig.Snap();
            }
        }

        // Prepare した KitHost を渡す。ポーズの間は Tick で進めず、メニューの「設定」からその設定の画面を開く。
        public void Use(KitHost host)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            if (!host.IsPrepared)
            {
                throw new ArgumentException("prepare the kit host before handing it to the bootstrap", nameof(host));
            }

            ReleaseHost();
            _host = host;
            _pauseMenu = host.PauseMenu;
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened += OnPauseOpened;
                _pauseMenu.Closed += OnPauseClosed;
            }

            ShowPauseScreen(host.IsPaused);
        }

        // メニューの「設定」から呼ぶ。設定の画面が無いか、もう開いていれば false。
        public bool OpenSettings()
        {
            return CanOpenSettings && !_pauseMenu.IsOpen && _pauseMenu.Open();
        }

        // 読めなければ TuningJsonException か ArgumentException で断る。
        public static Content LoadContent(DataFileSet data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return ContentJson.Read(file => data.Source(file));
        }

        public static FieldContent LoadField(Content content, DataFileSet data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return FieldContentJson.Read(content, file => data.Source(file));
        }

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        public void Begin(Content content, FieldContent field)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            FieldContent = field ?? throw new ArgumentNullException(nameof(field));
            if (!ReferenceEquals(field.Content, content))
            {
                throw new ArgumentException("the field content was checked against another content", nameof(field));
            }

            if (Controls != null)
            {
                Controls.MoveDeadZone = field.Field.MoveDeadZone;
            }

            EnsurePresentation(Data.WithResources());
            EnsureCamera();
            EnsureWindow();
            EnsureView();
            EnsureRig();
            NewGame();
        }

        // 最初から遊び直す。
        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before starting a game");
            }

            Play(new Game(Content));
        }

        // 保存 (GameSaveJson) から続ける。読めないか今の内容に合わなければ FormatException で断り、遊んでいるゲームを変えない。
        public void Continue(string saveData, string sourceName)
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before continuing a game");
            }

            if (saveData == null)
            {
                throw new ArgumentNullException(nameof(saveData));
            }

            // フィールドを作る前に読み戻すのは、読み戻しの移動を歩きとして見せず、読み戻した場所から並べ直すため。
            var game = new Game(Content);
            GameSaveJson.Read(game, saveData, sourceName);
            Play(game);
        }

        private void Play(Game game)
        {
            if (Game != null)
            {
                Unsubscribe();
            }

            ReleaseEvent();
            _bumpedToward = null;
            _pausedLastTick = false;

            // 前の遊びのポーズで止めた時間・振動・下げた BGM を、新しい遊びに持ち越さない。
            if (_host != null)
            {
                _host.Settle();
            }

            Game = game;
            Field = new Field(Game, FieldContent, _seed);
            Game.Modes.Register(Field);
            Subscribe();
            _shownMapId = null;
            ShowMap();
            GameStarted?.Invoke(Game);
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(FieldInput input, float deltaSeconds)
        {
            if (Game == null)
            {
                throw new InvalidOperationException("Begin with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (HoldWhilePaused())
            {
                return;
            }

            if (_pausedLastTick)
            {
                _pausedLastTick = false;
                _heldInEvent = input.Move;
                input = new FieldInput(input.Move, false);
            }

            _view.Animate(deltaSeconds);

            // 戦闘の画面を差し込んでいないまま出会うと、戦闘のモードから出られずにフィールドが止まるので、すぐにフィールドへ戻す。
            if (Game.Modes.Current == ModeKind.Battle && Game.Modes.Find(ModeKind.Battle) == null)
            {
                Debug.LogWarning(Log.NoBattleMode(Game.Encounter != null ? Game.Encounter.Id : string.Empty), this);
                Game.EndBattle();
            }

            if (Field.RunningEvent != null)
            {
                EventInput(input);
                return;
            }

            // イベントの間は Game.Tick を呼ばない。イベントの待ちは窓が進めるので、Field の Tick でも進めると倍の速さで終わるため。
            Game.Tick(deltaSeconds);
            if (Field.RunningEvent == null && Game.Modes.Current == ModeKind.Field && !_view.IsPlayerWalking)
            {
                WalkInput(input);
            }
        }

        // ポーズの間 (設定の画面と、ウィンドウを離れたときの自動のポーズ) は true を返し、フィールドも戦闘もメニューも進めない。
        internal bool HoldWhilePaused()
        {
            if (!IsPaused)
            {
                return false;
            }

            _pausedLastTick = true;
            return true;
        }

        // ポーズを閉じた後の最初の Tick の前なら true。その Tick の押下は捨てる。
        internal bool IsResuming => _pausedLastTick;

        private static CameraFeelInput Still()
        {
            // 見下ろしの画面を傾けたり揺らしたりしないよう、カメラの手触りには止まっているものとして渡す。
            return new CameraFeelInput(0f, 0f, 0f, false, 0f);
        }

        private ref AssetOverride<TextAsset> Slot(ContentFile file)
        {
            switch (file)
            {
                case ContentFile.Stats:
                    return ref _stats;
                case ContentFile.LevelCurve:
                    return ref _levelCurve;
                case ContentFile.Members:
                    return ref _members;
                case ContentFile.Enemies:
                    return ref _enemies;
                case ContentFile.Skills:
                    return ref _skills;
                case ContentFile.Items:
                    return ref _items;
                case ContentFile.Gear:
                    return ref _gear;
                case ContentFile.Maps:
                    return ref _maps;
                case ContentFile.Troops:
                    return ref _troops;
                case ContentFile.Rules:
                    return ref _rules;
                default:
                    throw new ArgumentOutOfRangeException(nameof(file), file, "unknown content file");
            }
        }

        private ref AssetOverride<TextAsset> Slot(FieldFile file)
        {
            switch (file)
            {
                case FieldFile.Field:
                    return ref _field;
                case FieldFile.Scripts:
                    return ref _fieldScripts;
                default:
                    throw new ArgumentOutOfRangeException(nameof(file), file, "unknown field file");
            }
        }

        private void Awake()
        {
            var data = Data.WithResources();
            Content content;
            FieldContent field;
            try
            {
                content = LoadContent(data);
                field = LoadField(content, data);
            }
            catch (Exception e) when (e is TuningJsonException || e is ArgumentException)
            {
                Debug.LogError(Log.ContentRejected(e.Message), this);
                enabled = false;
                return;
            }

            var input = data[DataFiles.InputActionsFile];
            if (input == null)
            {
                Debug.LogError(KitLog.InputMissing(Log.Tag, DataFiles.ResourcePathOf(DataFiles.InputActionsFile)), this);
                enabled = false;
                return;
            }

            try
            {
                Controls = Controls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(KitLog.InputRejected(Log.Tag, input.name, e.Message), this);
                enabled = false;
                return;
            }

            try
            {
                Begin(content, field);
            }
            catch (ArgumentException e)
            {
                // 始めの持ち物が所持品に入りきらないなど、内容どうしは合っていても始められないとき。
                Debug.LogError(Log.ContentRejected(e.Message), this);
                Controls.Dispose();
                Controls = null;
                enabled = false;
                return;
            }

            PrepareHost(data);
        }

        // Begin の後に呼ぶのは、Begin が作った SoundPlayer・FeedbackPlayer・MusicPlayback を KitHost に作り直させず、そのまま使わせるため。
        private void PrepareHost(DataFileSet data)
        {
            var host = GetComponent<KitHost>();
            if (host == null)
            {
                host = gameObject.AddComponent<KitHost>();
            }

            if (!host.IsPrepared)
            {
                // タッチ操作の並べ方だけは core の Tuning でなくキットのフォルダのものを読ませる。ほかは Resources のまま読む。
                var touch = data[DataFiles.TouchControlsFile];
                host.ResourceReader = path => path == TouchControlsJson.ResourcePath && touch != null ? touch : Resources.Load<TextAsset>(path);
                try
                {
                    host.Prepare(new KitHostOptions(SettingsKeyPrefix, Controls.Actions, Controls.MapName, parts: HostParts));
                }
                catch (ArgumentException e)
                {
                    // 保存先の頭の誤りなど。設定の画面が無くても遊べるので、止めずにログに残す。
                    Debug.LogError(Log.Tag + " the settings menu and touch controls could not be prepared (" + e.Message + "); playing without them", this);
                    return;
                }
            }

            Use(host);
        }

        private void ReleaseHost()
        {
            if (_pauseMenu != null)
            {
                _pauseMenu.Opened -= OnPauseOpened;
                _pauseMenu.Closed -= OnPauseClosed;
            }

            _pauseMenu = null;
            _host = null;
        }

        private void OnPauseOpened()
        {
            ShowPauseScreen(true);
        }

        private void OnPauseClosed()
        {
            ShowPauseScreen(false);
        }

        // 閉じている間は設定の画面を止めておく。設定の画面は Esc で開くが、このキットの Esc は一覧の戻るとメニューを開くのに使うため。
        private void ShowPauseScreen(bool open)
        {
            var screen = _host != null ? _host.PauseScreen : null;
            if (screen != null)
            {
                screen.enabled = open;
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
            if (Game != null)
            {
                Unsubscribe();
            }

            ReleaseHost();

            // 窓を Unbind しないのは、子の窓も一緒に壊れている最中で、Unbind が窓の部品を作り直してしまうため。
            _choices?.Forget();
            if (_event != null)
            {
                _event.Suspended -= OnSuspended;
                _event = null;
            }

            // カメラは Bootstrap の外に残るため、壊れた表示を指す目標を外しておく。
            if (_rig != null)
            {
                _rig.Unfollow();
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady || !TicksItself)
            {
                return;
            }

            Tick(Controls.Read(), Time.deltaTime);
        }

        private void WalkInput(FieldInput input)
        {
            if (input.Confirm)
            {
                _bumpedToward = null;
                Check();
                return;
            }

            if (!input.Move.HasValue)
            {
                _bumpedToward = null;
                return;
            }

            var direction = input.Move.Value;
            switch (Field.Move(direction))
            {
                case FieldActionResult.Blocked:
                    if (_bumpedToward != direction)
                    {
                        SoundKeys.Play(_soundPlayer, SoundKeys.Bump);
                    }

                    _bumpedToward = direction;
                    break;
                case FieldActionResult.Moved:
                case FieldActionResult.EventStarted:
                case FieldActionResult.Transferred:
                case FieldActionResult.Encounter:
                    _bumpedToward = null;
                    SoundKeys.Play(_soundPlayer, SoundKeys.Footstep);
                    break;
            }
        }

        private void Check()
        {
            var map = Field.Map;
            var facing = Field.Facing;
            var x = Field.X + FieldDirections.Dx(facing);
            var y = Field.Y + FieldDirections.Dy(facing);
            var result = Field.Check();
            if (map == null)
            {
                return;
            }

            var chest = map.ChestAt(x, y);
            var chestId = chest != null ? chest.Id : string.Empty;
            if (result == FieldActionResult.NoRoom)
            {
                Debug.Log(Log.ChestNoRoom(map.Id, chestId), this);
            }
            else if (result == FieldActionResult.WalletFull)
            {
                Debug.Log(Log.ChestWalletFull(map.Id, chestId), this);
            }
        }

        private void EventInput(FieldInput input)
        {
            // 台詞を読んでいる間から押し続けていた向きでは、選択肢が出たとたんに動かないよう、押し始めたフレームだけを数える。
            var pressed = input.Move.HasValue && input.Move != _heldInEvent ? input.Move : null;
            _heldInEvent = input.Move;

            var runner = Field.RunningEvent;
            if (runner.State == StoryRunnerState.Choice)
            {
                // 上下で選び、決定で選んだ分岐へ進める。
                if (input.Confirm)
                {
                    ChoicePresenter.Choose();
                }
                else if (pressed == FieldDirection.Up || pressed == FieldDirection.Down)
                {
                    ChoicePresenter.Move(pressed == FieldDirection.Up ? -1 : 1);
                }

                return;
            }

            if (!input.Confirm)
            {
                return;
            }

            if (_window.Press() == MessagePress.Advance)
            {
                SoundKeys.Play(_soundPlayer, SoundKeys.Advance);
            }
        }

        private void OnChoiceMoved()
        {
            SoundKeys.Play(_soundPlayer, SoundKeys.Cursor);
        }

        private void OnChoosing(int index, StoryOption option)
        {
            var runner = ChoicePresenter.Runner;
            SoundKeys.Play(_soundPlayer, SoundKeys.Choose);
            Debug.Log(Log.Chose(runner != null ? runner.Script.Id : string.Empty, index, option.LineKey), this);
        }

        private void ShowMap()
        {
            _shownMapId = Game.MapId;
            var leader = Game.Party.Members.Count > 0 ? Game.Party.Members[0].Spec.VisualId : string.Empty;
            _view.Show(Field, leader);
            var map = Field.Map;
            if (map == null)
            {
                Debug.LogWarning(Log.NoFieldMap(Game.MapId), this);
            }
            else
            {
                Debug.Log(Log.MapEntered(map.Id, Game.X, Game.Y), this);
            }

            PlayMapMusic();
            _rig.Snap();
        }

        // マップの Id でなく visualId をエリアの Id にするのは、町どうしのように同じ曲を流すマップへ 1 つのエリアで当てられるようにするため。
        // visualId の無いマップと、カタログにエリアの無いマップでは、遊んでいる間の曲を流す。
        public void PlayMapMusic()
        {
            if (_music == null || Game == null)
            {
                return;
            }

            var spec = Game.Map;
            _music.SetArea(spec != null ? spec.VisualId : string.Empty);
            _music.Play(MusicCue.Match);
        }

        public void PlayMusic(MusicCue cue)
        {
            if (_music != null)
            {
                _music.Play(cue);
            }
        }

        private void EnsureWindow()
        {
            if (_window == null)
            {
                _window = GetComponentInChildren<MessageWindow>();
            }

            if (_window == null)
            {
                var holder = new GameObject("MessageWindow");
                holder.transform.SetParent(transform, false);
                _window = holder.AddComponent<MessageWindow>();
            }

            _window.Use(_text);
        }

        private void EnsureView()
        {
            if (_view == null)
            {
                _view = FieldView.Create(transform, _look);
            }
            else
            {
                _view.Use(_look);
            }

            _view.Aim(_camera);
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

        // 追従の速さとデッドゾーンは core の CameraRig が Resources/Tuning/camera-follow から読む。
        private void EnsureRig()
        {
            _rig = _camera.GetComponent<CameraRig>();
            if (_rig == null)
            {
                _rig = _camera.gameObject.AddComponent<CameraRig>();
            }

            _rig.Offset = new Vector3(0f, 0f, -_look.CameraDistance);
            _rig.Follow(PlayerFocus, Still);
        }

        // KitHost より先に作り、KitHost には置いてある部品として使わせる。EditMode のテストでも Begin だけで鳴らせるようにするため。
        // 置いてあった部品の欄は作り手が決めたものなので、JSON とカタログは作った部品にだけ入れる。
        private void EnsurePresentation(DataFileSet data)
        {
            if (_soundPlayer == null)
            {
                _soundPlayer = Ensure<SoundPlayer>(out var created);
                if (created)
                {
                    var sounds = data[DataFiles.SoundsFile];
                    if (sounds != null)
                    {
                        _soundPlayer.Use(SoundPlayer.ReadSpec(sounds.text, sounds.name));
                    }

                    if (_soundCatalog != null)
                    {
                        _soundPlayer.Catalog = _soundCatalog;
                    }
                }
            }

            if (_feedback == null)
            {
                _feedback = Ensure<FeedbackPlayer>(out var created);
                if (created)
                {
                    var feedback = data[DataFiles.FeedbackFile];
                    if (feedback != null)
                    {
                        _feedback.Use(FeedbackPlayer.ReadSpec(feedback.text, feedback.name));
                    }
                }
            }

            if (_music == null)
            {
                _music = Ensure<MusicPlayback>(out var created);
                if (created)
                {
                    _music.CatalogSource = () => MusicCatalog.Load(() => _musicCatalog);
                }
            }
        }

        private T Ensure<T>(out bool created)
            where T : Component
        {
            var found = GetComponent<T>();
            created = found == null;
            return created ? gameObject.AddComponent<T>() : found;
        }

        private NumericsVector3 PlayerFocus()
        {
            var position = _view.PlayerPosition;
            return new NumericsVector3(position.x, position.y, position.z);
        }

        private void Subscribe()
        {
            Game.Moved += OnMoved;
            Game.Modes.Changed += OnModeChanged;
            Field.Turned += OnTurned;
            Field.NpcChanged += OnNpcChanged;
            Field.EventStarted += OnEventStarted;
            Field.EventEnded += OnEventEnded;
            Field.ChestOpened += OnChestOpened;
        }

        private void Unsubscribe()
        {
            Game.Moved -= OnMoved;
            Game.Modes.Changed -= OnModeChanged;
            Field.Turned -= OnTurned;
            Field.NpcChanged -= OnNpcChanged;
            Field.EventStarted -= OnEventStarted;
            Field.EventEnded -= OnEventEnded;
            Field.ChestOpened -= OnChestOpened;
        }

        private void ReleaseEvent()
        {
            if (_event != null)
            {
                _event.Suspended -= OnSuspended;
                _event = null;
            }

            if (_window != null)
            {
                _window.Unbind();
            }

            _heldInEvent = null;
            ChoicePresenter.Release();
        }

        private void OnMoved()
        {
            if (!string.Equals(Game.MapId, _shownMapId, StringComparison.Ordinal))
            {
                ShowMap();
                return;
            }

            _view.WalkPlayer(Game.X, Game.Y);
        }

        private void OnTurned()
        {
            _view.FacePlayer(Field.Facing);
        }

        private void OnNpcChanged(FieldNpc npc)
        {
            _view.ShowNpc(npc);
        }

        private void OnModeChanged(ModeKind from, ModeKind to)
        {
            Debug.Log(Log.ModeChanged(from, to), this);
            if (to != ModeKind.Battle)
            {
                if (from == ModeKind.Battle)
                {
                    PlayMapMusic();
                }

                return;
            }

            if (_music != null)
            {
                _music.SetArea(BattleMusicArea);
                _music.Play(MusicCue.Match);
            }

            var troopId = Game.Encounter != null ? Game.Encounter.Id : string.Empty;
            Debug.Log(Log.Encounter(Game.MapId, Game.X, Game.Y, troopId, Field.StepsSinceEncounter), this);
            SoundKeys.Play(_soundPlayer, SoundKeys.Encounter);
            FeedbackKeys.Play(_feedback, FeedbackKeys.Encounter);
        }

        // 最初の台詞より先に窓へつなぐので、Field は走らせる前にこれを呼ぶ。
        private void OnEventStarted(StoryScriptRunner runner)
        {
            ReleaseEvent();
            _event = runner;
            ChoicePresenter.Attach(runner);
            runner.Suspended += OnSuspended;
            Debug.Log(Log.EventStarted(Game.MapId, runner.Script.Id), this);
            _window.Bind(runner);
        }

        // 店・宿・戦闘・セーブ・クリアの命令は Adventure が画面を開いて続けさせる。フィールドだけで遊んでいるときは開く画面が無く、
        // 止めたままだとイベントから出られないので、ログに残して次の命令へ進める。
        private void OnSuspended(StoryCommand command)
        {
            var runner = _event;
            if (!TicksItself || runner == null || runner.State != StoryRunnerState.Suspended)
            {
                return;
            }

            // ゲームが足した命令はゲームが Resume を呼ぶので、キットの 5 つ以外は触らない。
            switch (command.Type)
            {
                case FieldCommands.ShopId:
                case FieldCommands.InnId:
                case FieldCommands.BattleId:
                case FieldCommands.SaveId:
                case FieldCommands.ClearId:
                    break;
                default:
                    return;
            }

            Debug.LogWarning(Log.EventCommandRefused(runner.Script.Id, command.Type, "no Adventure opens its screen"), this);
            runner.Resume();
        }

        private void OnEventEnded()
        {
            if (_event != null)
            {
                Debug.Log(Log.EventEnded(_event.Script.Id), this);
            }

            ReleaseEvent();
        }

        private void OnChestOpened(FieldChestSpec chest)
        {
            _view.ShowChest(chest, true);
            SoundKeys.Play(_soundPlayer, SoundKeys.Chest);
            Debug.Log(Log.ChestOpened(Game.MapId, chest.Id, chest.Money), this);
        }
    }
}
