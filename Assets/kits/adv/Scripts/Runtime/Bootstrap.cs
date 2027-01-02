using System;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;

namespace Adv.Runtime
{
    // ゲームは GameStarted で CaseProgress を受け取り、そのイベントと状態から自分の UI を足せる。
    // キットが見せるのはノベル・調査・対決・結末の段階で、台詞は core のメッセージ窓に、画面の部品は差し替えできる Prefab に出す。
    // 画面の文はキーで引き、進行 (Adv.Core) には表示の文と UI の型を持たせない。
    public sealed partial class Bootstrap : MonoBehaviour
    {
        [SerializeField]
        private AssetOverride<TextAsset> _characters;

        [SerializeField]
        private AssetOverride<TextAsset> _places;

        [SerializeField]
        private AssetOverride<TextAsset> _evidence;

        [SerializeField]
        private AssetOverride<TextAsset> _scripts;

        [SerializeField]
        private AssetOverride<TextAsset> _chapters;

        [SerializeField]
        private AssetOverride<TextAsset> _inputActions;

        [SerializeField, Tooltip("台詞・名前・画面の文の表 (キーと文の平たい JSON)。空なら Resources/" + ResourcePaths.StringsPath + " を読む")]
        private AssetOverride<TextAsset> _strings;

        [SerializeField, Tooltip("セーブスロットの数と名前の前置きの JSON。空なら Resources/" + ResourcePaths.SaveSlotsPath + " を読む")]
        private AssetOverride<TextAsset> _saveSlots;

        [SerializeField, Tooltip("効果音のキーごとのクリップ・音量・間引き・上限の JSON。空なら Resources/" + ResourcePaths.SoundsPath + " を読む")]
        private AssetOverride<TextAsset> _soundTuning;

        [SerializeField, Tooltip("突き付け・正解・間違いの振動と画面効果の JSON。空なら Resources/" + ResourcePaths.FeedbackPath + " を読む")]
        private AssetOverride<TextAsset> _feedback;

        [SerializeField, Tooltip("タッチ操作のボタンの並べ方の JSON。空なら Resources/" + ResourcePaths.TouchControlsPath + " を読む。Touchscreen の無い機器では出さない")]
        private AssetOverride<TextAsset> _touchControls;

        [SerializeField]
        private Look _look = new Look();

        [SerializeField]
        private ScreenKeys _keys = new ScreenKeys();

        [SerializeField, Tooltip("選択肢を出す部品の Prefab (ChoiceView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<ChoiceView> _choicePrefab;

        [SerializeField, Tooltip("バックログを出す部品の Prefab (BacklogView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<BacklogView> _backlogPrefab;

        [SerializeField, Tooltip("調査の画面の部品の Prefab (InvestigationView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<InvestigationView> _investigationPrefab;

        [SerializeField, Tooltip("対決の画面の部品の Prefab (ConfrontationView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<ConfrontationView> _confrontationPrefab;

        [SerializeField, Tooltip("移動先・話題・証拠品・推理の候補・タイトルとセーブの一覧を出す部品の Prefab (ListMenuView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<ListMenuView> _menuPrefab;

        [SerializeField]
        private MessageWindow _window;

        [SerializeField]
        private NovelStageView _stage;

        [SerializeField]
        private Camera _camera;

        private StoryChoicePresenter _choices;
        private BacklogView _backlog;
        private TextLookup _text = new TextLookup(null);

        // 見せている段階。段階の知らせを外すのに使う。
        private IStageRun _run;

        // バックログの部品に今見せているか。毎フレーム同じ物を渡し直さず、変わったときだけ渡すため。
        private bool _backlogShown;

        // 調査・対決・一覧の部品に渡す物が変わったか。Tick の終わりに 1 度だけ渡し直す。
        private bool _screensDirty;

        public event Action<CaseProgress> GameStarted;

        // キットが見せる段階の種類。ゲームが自分で事件を読むときも、この組を CaseContentJson.Read に渡せば Begin で遊べる。
        public static StoryTypeSet<IStageType> StageTypes { get; } = ConfrontationStageTypes.AddTo(StageTypeSets.Default.With(new InvestigationStageType()));

        public CaseContent Content { get; private set; }

        // GameStarted の前に新しい事件のものに替わる。
        public CaseProgress Progress { get; private set; }

        public NovelCast Cast { get; private set; }

        public Controls Controls { get; private set; }

        // 今のノベルの段階。ノベルでない段階や、事件を終えた後は null
        public NovelStageRun Novel { get; private set; }

        // 窓につないで流しているスクリプト。ノベルの段階の台詞、調べた・聞いた・揺さぶったときの台詞、結末の台詞のどれか。流していなければ null
        public StoryScriptRunner Script { get; private set; }

        public MessageWindow Window => _window;

        public NovelStageView Stage => _stage;

        public Camera Camera => _camera;

        public Look Look => _look;

        public ScreenKeys Keys => _keys;

        public TextLookup Text => _text;

        public bool IsReady => Content != null && Controls != null;

        public bool IsChoosing => Script != null && ChoicePresenter.IsChoosing;

        // Script.Options の中の番号
        public int SelectedOption => ChoicePresenter.Selected;

        public bool IsBacklogOpen { get; private set; }

        // MessageWindow.Backlog の中の番号。0 が最も新しい。
        public int BacklogSelected { get; private set; }

        public ChoiceView Choices => ChoicePresenter.View;

        // 窓につないだスクリプトの選択肢を見せて選ばせるつなぎ。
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

        public BacklogView Backlog
        {
            get
            {
                if (_backlog == null)
                {
                    _backlog = StandIns.CreateOrPrefab<BacklogView, StandInBacklogView>(_backlogPrefab, transform, "Backlog (stand-in)");
                    _backlog.Hide();
                }

                return _backlog;
            }
        }

        // 欄に入れた JSON。名前は ResourcePaths.DataFileNames で、空の欄は Play の始めに Resources/Adv のファイルで埋める。
        public DataFileSet Data => new DataFileSet(ResourcePaths.DataFileNames)
            .Set(CaseFiles.CharactersFile, _characters.Asset)
            .Set(CaseFiles.PlacesFile, _places.Asset)
            .Set(CaseFiles.EvidenceFile, _evidence.Asset)
            .Set(CaseFiles.ScriptsFile, _scripts.Asset)
            .Set(CaseFiles.ChaptersFile, _chapters.Asset)
            .Set(ResourcePaths.InputActionsFile, _inputActions.Asset)
            .Set(ResourcePaths.StringsFile, _strings.Asset)
            .Set(ResourcePaths.SaveSlotsFile, _saveSlots.Asset)
            .Set(ResourcePaths.SoundsFile, _soundTuning.Asset)
            .Set(ResourcePaths.FeedbackFile, _feedback.Asset)
            .Set(ResourcePaths.TouchControlsFile, _touchControls.Asset);

        public void Wire(MessageWindow window, NovelStageView stage, Camera camera)
        {
            _window = window;
            _stage = stage;
            _camera = camera;
        }

        // シーンビルダーがキットの外の JSON を欄に入れる口。Play の Awake はここで入れたファイルを読む。
        // data が null か、data に無い名前の欄は空にし、Resources/Adv のファイルを読ませる。
        public void UseData(DataFileSet data)
        {
            _characters = FileIn(data, CaseFiles.CharactersFile);
            _places = FileIn(data, CaseFiles.PlacesFile);
            _evidence = FileIn(data, CaseFiles.EvidenceFile);
            _scripts = FileIn(data, CaseFiles.ScriptsFile);
            _chapters = FileIn(data, CaseFiles.ChaptersFile);
            _inputActions = FileIn(data, ResourcePaths.InputActionsFile);
            _strings = FileIn(data, ResourcePaths.StringsFile);
            _saveSlots = FileIn(data, ResourcePaths.SaveSlotsFile);
            _soundTuning = FileIn(data, ResourcePaths.SoundsFile);
            _feedback = FileIn(data, ResourcePaths.FeedbackFile);
            _touchControls = FileIn(data, ResourcePaths.TouchControlsFile);
        }

        // 台詞・話者・選択肢・バックログ・調査と対決の画面の文をこれで引く。渡さなければキーをそのまま見せる。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            if (_window != null)
            {
                _window.Use(text);
            }

            _backlogShown = false;
            ChoicePresenter.Use(text);
            ShowBacklog();
            _screensDirty = true;
            ShowScreens();
        }

        public void Use(ScreenKeys keys)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _screensDirty = true;
            ShowScreens();
        }

        // 事件には既定の中身が無いので、読めなければ TuningJsonException か ArgumentException で断る。
        // data は事件の 5 つのファイルの名前を持つ組。
        public static CaseContent LoadContent(DataFileSet data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return CaseContentJson.Read(
                file =>
                {
                    var asset = data.Get(file);
                    return new ContentSource(asset != null ? asset.text : null, ResourcePaths.CaseSourceName(file));
                },
                stageTypes: StageTypes);
        }

        // Awake を通さずに内容を渡して始める。EditMode では Awake が呼ばれないので、テストはここから始める。
        public void Begin(CaseContent content)
        {
            Prepare(content);
            NewGame();
        }

        // 内容を渡してタイトルを出す。Play の Awake はこちらを使う。
        public void Open(CaseContent content)
        {
            Prepare(content);
            ShowTitle();
        }

        // 事件を最初から遊び直す。既読とバックログは遊び直しても残す。
        public void NewGame()
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin with the content before starting a case");
            }

            Play(new CaseProgress(Content), progress => progress.Start());
        }

        private void Prepare(CaseContent content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            EnsureCamera();
            EnsureWindow();
            EnsureStage();
            _stage.Aim(_camera);
        }

        // 前の事件を外して progress に替え、begin で最初の段階に入れる。
        private void Play(CaseProgress progress, Action<CaseProgress> begin)
        {
            if (Progress != null)
            {
                Unsubscribe(Progress);
            }

            LeaveStage();
            CloseBacklog();
            SettlePresentation();
            Progress = progress;
            Cast = new NovelCast(Content.Catalog);
            Subscribe(Progress);
            PlayMusic(MusicCue.Match);

            // 始める前に渡すのは、ゲームの UI が最初の段階の StageStarted から受け取れるようにするため。
            GameStarted?.Invoke(Progress);
            begin(Progress);
            _screensDirty = true;
            ShowScreens();
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        public void Tick(NovelCommand? command, float deltaSeconds)
        {
            if (Content == null)
            {
                throw new InvalidOperationException("Begin or Open with the content before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (_camera != null)
            {
                _stage.Fit(_camera.aspect);
            }

            // ポーズの間は進めず、その間の押下も溜めない。閉じたフレームの押下は閉じるのに押したものなので、それも捨てる。
            if (HeldByPause())
            {
                if (IsPaused)
                {
                    return;
                }

                command = null;
            }

            if (command.HasValue)
            {
                Command(command.Value);
                _screensDirty = true;
            }

            _stage.Animate(deltaSeconds);
            ShowScreens();
        }

        // 台詞を流している間は台詞の操作だけを受け、調査と対決の操作は流し終えてから受ける。
        private void Command(NovelCommand command)
        {
            if (IsBacklogOpen)
            {
                BacklogCommand(command);
                return;
            }

            if (command == NovelCommand.System)
            {
                ToggleSystemMenu();
                return;
            }

            if (IsMenuOpen)
            {
                MenuCommand(command);
                return;
            }

            if (command == NovelCommand.Backlog)
            {
                OpenBacklog();
                return;
            }

            if (Script != null || command == NovelCommand.Auto || command == NovelCommand.Skip)
            {
                ScriptCommand(command);
            }
            else if (Investigation != null)
            {
                InvestigationCommand(command);
            }
            else if (Confrontation != null)
            {
                ConfrontationCommand(command);
            }
        }

        private void ScriptCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Auto:
                    _window.Auto = !_window.Auto;
                    Debug.Log(Log.Auto(_window.Auto), this);
                    break;
                case NovelCommand.Skip:
                    _window.Skip = _window.Flow.IsSkipping ? MessageSkipMode.Off : MessageSkipMode.ReadOnly;
                    Debug.Log(Log.Skip(_window.Flow.IsSkipping), this);
                    break;
                case NovelCommand.Up:
                    ChoicePresenter.Move(-1);
                    break;
                case NovelCommand.Down:
                    ChoicePresenter.Move(1);
                    break;
                case NovelCommand.Advance:
                    if (IsChoosing)
                    {
                        ChoicePresenter.Choose();
                    }
                    else if (Script != null && _window.Press() == MessagePress.Advance)
                    {
                        Cue(SoundKeys.Advance);
                    }

                    break;
            }
        }

        private void BacklogCommand(NovelCommand command)
        {
            switch (command)
            {
                case NovelCommand.Backlog:
                case NovelCommand.Cancel:
                    CloseBacklog();
                    break;
                case NovelCommand.Up:
                    MoveBacklog(1);
                    break;
                case NovelCommand.Down:
                    MoveBacklog(-1);
                    break;
            }
        }

        private void OnChoiceMoved()
        {
            Cue(SoundKeys.Cursor);
        }

        private void OnChoosing(int index, StoryOption option)
        {
            var stageId = _run != null ? _run.Stage.Id : string.Empty;
            Cue(SoundKeys.Choose);
            Debug.Log(Log.Chose(stageId, index, option.LineKey), this);
        }

        private void OpenBacklog()
        {
            if (_window.Backlog.Count == 0)
            {
                return;
            }

            // 読んでいる間に台詞が先へ進まないよう、窓の文字送り・オート・スキップを止める。
            _window.Flow.StopSkipping();
            _window.enabled = false;
            IsBacklogOpen = true;
            BacklogSelected = 0;
            _backlogShown = false;
            ShowBacklog();
        }

        private void CloseBacklog()
        {
            if (!IsBacklogOpen)
            {
                return;
            }

            IsBacklogOpen = false;
            _backlogShown = false;
            if (_backlog != null)
            {
                _backlog.Hide();
            }

            HoldWindow();
        }

        // バックログやセーブの一覧を開いている間と、ポーズ (ウィンドウを離れた自動のポーズも) の間は、台詞が先へ進まないよう窓の文字送り・オートを止める。
        private void HoldWindow()
        {
            if (_window != null)
            {
                _window.enabled = !IsBacklogOpen && !IsSystemMenuOpen && !IsPaused;
            }
        }

        private void MoveBacklog(int step)
        {
            var next = Mathf.Clamp(BacklogSelected + step, 0, _window.Backlog.Count - 1);
            if (next == BacklogSelected)
            {
                return;
            }

            BacklogSelected = next;
            Cue(SoundKeys.Cursor);
            _backlogShown = false;
            ShowBacklog();
        }

        private void ShowBacklog()
        {
            if (!IsBacklogOpen || _backlogShown)
            {
                return;
            }

            Backlog.Show(BacklogLine.Of(_window.Backlog.Entries, _text), BacklogSelected);
            _backlogShown = true;
        }

        private void ShowScreens()
        {
            if (!_screensDirty)
            {
                return;
            }

            _screensDirty = false;
            ShowInvestigation();
            ShowConfrontation();
            ShowMenu();
        }

        private void Awake()
        {
            var data = ResourcePaths.WithKitFiles(Data);
            CaseContent content;
            try
            {
                content = LoadContent(data);
            }
            catch (Exception e) when (e is TuningJsonException || e is ArgumentException)
            {
                Debug.LogError(Log.ContentRejected(e.Message), this);
                enabled = false;
                return;
            }

            var input = data.Get(ResourcePaths.InputActionsFile);
            if (input == null)
            {
                Debug.LogError(KitLog.InputMissing(Log.Tag, ResourcePaths.InputActionsPath), this);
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

            // ゲームが表を渡していなければ、欄か Resources/Adv の表で引く。
            if (_text.Source == null)
            {
                var table = TextTableLoader.LoadSingle(data.Get(ResourcePaths.StringsFile), Log.Tag);
                if (table != null)
                {
                    Use(new TextLookup(() => table));
                }
            }

            if (Saves == null)
            {
                UseSaves(StorySaveSlotFiles.CreateDefault(data.Get(ResourcePaths.SaveSlotsFile)));
            }

            PrepareHost(data);
            Open(content);
        }

        private void OnEnable()
        {
            Controls?.Enable();
            EnableSettingsInput(true);
        }

        private void OnDisable()
        {
            Controls?.Disable();
            EnableSettingsInput(false);
        }

        private void OnDestroy()
        {
            if (Progress != null)
            {
                Unsubscribe(Progress);
            }

            // 窓を Unbind しないのは、子の窓も一緒に壊れている最中で、Unbind が窓の部品を作り直してしまうため。
            DetachRun();
            _choices?.Forget();
            Script = null;

            if (_window != null)
            {
                _window.LineStarted -= OnLineStarted;
            }

            ReleaseSettings();
            DisposeSettingsInput();
            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            HandleSettingsInput();
            if (!IsReady)
            {
                return;
            }

            if (IsPaused || _pauseHeld)
            {
                Tick(null, Time.deltaTime);
                return;
            }

            var command = Controls.Read();
            if (command == NovelCommand.Advance && _camera != null && Controls.AdvancedByPointer(out var pixel))
            {
                // 背景はカメラの映す範囲いっぱいに広がるので、カメラの割合を背景の割合として渡す。割合は左上が原点。
                var viewport = _camera.ScreenToViewportPoint(pixel);
                TickPressAt(viewport.x, 1f - viewport.y, Time.deltaTime);
                return;
            }

            Tick(command, Time.deltaTime);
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
            _window.LineStarted -= OnLineStarted;
            _window.LineStarted += OnLineStarted;

            // 窓を後から作ったときも、保存した見やすさの設定 (台詞の文字の大きさ) を渡す。
            if (_host != null && _host.IsPrepared)
            {
                _host.RefreshAccessibility();
            }
        }

        private void EnsureStage()
        {
            if (_stage == null)
            {
                _stage = NovelStageView.Create(transform, _look);
                return;
            }

            _stage.Use(_look);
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

        private static TextAsset FileIn(DataFileSet data, string name)
        {
            return data != null && data.Contains(name) ? data.Get(name) : null;
        }

        private void Subscribe(CaseProgress progress)
        {
            progress.StageStarted += OnStageStarted;
            progress.StageFinished += OnStageFinished;
            progress.ChapterFinished += OnChapterFinished;
            progress.Finished += OnFinished;
            progress.Evidence.Added += OnEvidenceAdded;
        }

        private void Unsubscribe(CaseProgress progress)
        {
            progress.StageStarted -= OnStageStarted;
            progress.StageFinished -= OnStageFinished;
            progress.ChapterFinished -= OnChapterFinished;
            progress.Finished -= OnFinished;
            progress.Evidence.Added -= OnEvidenceAdded;
        }

        private void BindScript(StoryScriptRunner runner)
        {
            ReleaseScript();
            Script = runner;
            ChoicePresenter.Attach(runner);
            _window.Bind(runner);
            _screensDirty = true;
        }

        private void ReleaseScript()
        {
            if (Script != null)
            {
                Script = null;

                // 窓より先に段階が Finished を受けて外すと、窓は自分でスキップを止めないので、ここで止める。
                if (_window != null)
                {
                    _window.Flow.StopSkipping();
                }
            }

            if (_window != null)
            {
                _window.Unbind();
            }

            ChoicePresenter.Release();
            _screensDirty = true;
        }

        private void LeaveStage()
        {
            DetachRun();
            ReleaseScript();
            CloseMenus();
        }

        private void DetachRun()
        {
            switch (_run)
            {
                case InvestigationRun investigation:
                    DetachInvestigation(investigation);
                    break;
                case ConfrontationStageRun confrontation:
                    DetachConfrontation(confrontation);
                    break;
                case EndingStageRun ending:
                    ending.ScriptStarted -= OnStageScriptStarted;
                    break;
            }

            _run = null;
            Novel = null;
        }

        private void OnStageStarted(IStageRun run)
        {
            var stage = run.Stage;
            Debug.Log(Log.StageStarted(Progress.Chapter.Id, stage.Id, stage.Type), this);
            LeaveStage();
            Cast.Enter(stage);
            _stage.ShowPlace(Cast.PlaceId);
            _stage.HidePortrait();
            _run = run;
            PlayMusic(run is EndingStageRun ? MusicCue.MatchEnd : MusicCue.Match);
            switch (run)
            {
                case NovelStageRun novel:
                    Novel = novel;
                    BindScript(novel.Runner);
                    break;
                case InvestigationRun investigation:
                    AttachInvestigation(investigation);
                    break;
                case ConfrontationStageRun confrontation:
                    AttachConfrontation(confrontation);
                    break;
                case EndingStageRun ending:
                    ending.ScriptStarted += OnStageScriptStarted;
                    break;
                default:
                    _run = null;
                    Debug.Log(Log.StageNotShown(stage.Id, stage.Type), this);
                    break;
            }
        }

        private void OnStageFinished(StageSpec stage)
        {
            Debug.Log(Log.StageFinished(stage.Id), this);
            LeaveStage();
            _stage.ShowPortrait(Cast.Clear(), Cast.CharacterId, Cast.ExpressionId);
        }

        private void OnChapterFinished(ChapterSpec chapter)
        {
            Debug.Log(Log.ChapterFinished(chapter.Id), this);
        }

        // 結末の台詞を読み終えたらタイトルへ戻し、続きや別のスロットから遊び直せるようにする。
        private void OnFinished()
        {
            Debug.Log(Log.CaseFinished(), this);
            ShowTitle();
        }

        // 段階の中で流すスクリプト (調べた・聞いた・揺さぶった・結末) を、流し始める前に窓へつなぐ。
        private void OnStageScriptStarted(StoryScriptRunner runner)
        {
            CloseMenus();
            BindScript(runner);
        }

        private void OnStageScriptFinished(StoryScriptRunner runner)
        {
            if (!ReferenceEquals(Script, runner))
            {
                return;
            }

            ReleaseScript();
            _stage.ShowPortrait(Cast.Clear(), Cast.CharacterId, Cast.ExpressionId);
        }

        private void OnLineStarted(StoryLine line)
        {
            if (Cast == null)
            {
                return;
            }

            var speaker = Cast.FindSpeaker(line.SpeakerId);
            if (speaker != null && speaker.ExpressionIds.Count > 0 && line.ExpressionId.Length > 0 && !speaker.HasExpression(line.ExpressionId))
            {
                Debug.LogWarning(Log.UnknownExpression(speaker.Id, line.ExpressionId), this);
            }

            _stage.ShowPortrait(Cast.Show(line), Cast.CharacterId, Cast.ExpressionId);
        }

        private void OnEvidenceAdded(string evidenceId)
        {
            Debug.Log(Log.EvidenceAdded(evidenceId), this);
            Cue(SoundKeys.Evidence);
            _stage.ShowEvidence(evidenceId);
            _screensDirty = true;
        }
    }
}
