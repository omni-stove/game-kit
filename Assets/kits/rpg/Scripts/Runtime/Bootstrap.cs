using System;
using System.Collections.Generic;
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

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private Sounds _sounds = new Sounds();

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

        private AudioSource _audio;
        private AudioSource _music;
        private CameraRig _rig;
        private TextLookup _text = new TextLookup(null);
        private StoryScriptRunner _event;

        // 並べているマップの Id。移った先が別のマップかを見分けるのに使う。
        private string _shownMapId;

        // 壁に向かって押し続けている間、当たる音を 1 度だけ鳴らすため。
        private FieldDirection? _bumpedToward;

        private ChoiceView _choices;

        // 選択肢の部品に今見せているか。閉じているのに Hide を呼び直さないため。
        private bool _choicesShown;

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

        public Sounds Sounds => _sounds;

        public TextLookup Text => _text;

        public bool IsReady => Game != null && Controls != null;

        // イベントが選択肢を出して選ぶのを待っているか
        public bool IsChoosing => _event != null && _event.State == StoryRunnerState.Choice;

        // イベントの選択肢 (StoryScriptRunner.Options) の中の今指している番号
        public int SelectedOption { get; private set; }

        public ChoiceView Choices
        {
            get
            {
                if (_choices == null)
                {
                    _choices = StandIns.CreateOrPrefab<ChoiceView, StandInChoiceView>(_choicePrefab, transform, "Choices (stand-in)");
                    _choices.Hide();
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
                var files = DataFiles.Create().Set(DataFiles.InputActionsFile, _inputActions.Asset);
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
        }

        // 台詞・話者・選択肢の文をこれで引く。渡さなければキーをそのまま見せる。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            if (_window != null)
            {
                _window.Use(text);
            }

            ShowChoices();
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
        }

        public void Use(Sounds sounds)
        {
            _sounds = sounds ?? throw new ArgumentNullException(nameof(sounds));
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

            EnsureAudio();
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

            // 窓を Unbind しないのは、子の窓も一緒に壊れている最中で、Unbind が窓の部品を作り直してしまうため。
            if (_event != null)
            {
                _event.ChoicesShown -= OnChoicesShown;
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
                        _sounds.Bump.Play(_audio);
                    }

                    _bumpedToward = direction;
                    break;
                case FieldActionResult.Moved:
                case FieldActionResult.EventStarted:
                case FieldActionResult.Transferred:
                case FieldActionResult.Encounter:
                    _bumpedToward = null;
                    _sounds.Footstep.Play(_audio);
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
                ChoiceInput(runner, pressed, input.Confirm);
                return;
            }

            if (!input.Confirm)
            {
                return;
            }

            if (_window.Press() == MessagePress.Advance)
            {
                _sounds.Advance.Play(_audio);
            }
        }

        // 上下で選び、決定で選んだ分岐へ進める。端で止めずに反対の端へ回すのは、選択肢が少なく、戻るより回る方が早いため。
        private void ChoiceInput(StoryScriptRunner runner, FieldDirection? pressed, bool confirm)
        {
            var count = runner.Options.Count;
            if (count == 0)
            {
                return;
            }

            if (confirm)
            {
                Choose(runner, Mathf.Clamp(SelectedOption, 0, count - 1));
                return;
            }

            if (pressed == FieldDirection.Up || pressed == FieldDirection.Down)
            {
                SelectedOption = MenuFocus.Move(SelectedOption, pressed == FieldDirection.Up ? -1 : 1, count);
                _sounds.Cursor.Play(_audio);
                ShowChoices();
            }
        }

        private void Choose(StoryScriptRunner runner, int index)
        {
            var option = runner.Options[index];

            // 選んだ先ですぐに次の選択肢やイベントの終わりが来てもよいよう、選ぶ前に閉じてログを出す。
            HideChoices();
            _sounds.Choose.Play(_audio);
            Debug.Log(Log.Chose(runner.Script.Id, index, option.LineKey), this);
            runner.Choose(index);
        }

        private void ShowChoices()
        {
            if (!IsChoosing)
            {
                HideChoices();
                return;
            }

            Choices.Show(ChoiceView.TextsOf(_event.Options, _text), SelectedOption);
            _choicesShown = true;
        }

        private void HideChoices()
        {
            if (_choicesShown && _choices != null)
            {
                _choices.Hide();
            }

            _choicesShown = false;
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

            var spec = Game.Map;
            _sounds.MusicFor(spec != null ? spec.VisualId : string.Empty).Loop(_music);
            _rig.Snap();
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

            _rig.Offset = new Vector3(0f, 0f, -FieldView.CameraDistance);
            _rig.Follow(PlayerFocus, Still);
        }

        // 効果音と BGM を分けるのは、BGM の止めや差し替えで鳴っている効果音を切らないため。
        private void EnsureAudio()
        {
            if (_audio == null)
            {
                _audio = NewSource();
            }

            if (_music == null)
            {
                _music = NewSource();
            }
        }

        private AudioSource NewSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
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
                _event.ChoicesShown -= OnChoicesShown;
                _event.Suspended -= OnSuspended;
                _event = null;
            }

            if (_window != null)
            {
                _window.Unbind();
            }

            SelectedOption = 0;
            _heldInEvent = null;
            HideChoices();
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
                return;
            }

            var troopId = Game.Encounter != null ? Game.Encounter.Id : string.Empty;
            Debug.Log(Log.Encounter(Game.MapId, Game.X, Game.Y, troopId, Field.StepsSinceEncounter), this);
            _sounds.Encounter.Play(_audio);
        }

        // 最初の台詞より先に窓へつなぐので、Field は走らせる前にこれを呼ぶ。
        private void OnEventStarted(StoryScriptRunner runner)
        {
            ReleaseEvent();
            _event = runner;
            runner.ChoicesShown += OnChoicesShown;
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

        private void OnChoicesShown(IReadOnlyList<StoryOption> options)
        {
            SelectedOption = 0;
            ShowChoices();
        }

        private void OnChestOpened(FieldChestSpec chest)
        {
            _view.ShowChest(chest, true);
            _sounds.Chest.Play(_audio);
            Debug.Log(Log.ChestOpened(Game.MapId, chest.Id, chest.Money), this);
        }
    }
}
