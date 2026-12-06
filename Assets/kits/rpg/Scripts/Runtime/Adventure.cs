using System;
using GameKit.Core;
using GameKit.Runtime;
using Rpg.Core;
using UnityEngine;

namespace Rpg.Runtime
{
    // ブートストラップのフィールドに戦闘とメニューの画面をつなぎ、タイトル・セーブとロード・全滅・クリアを足して、最初から最後まで遊べるようにする。
    // フィールドのイベントの店・宿・戦闘・セーブ・クリアの命令 (FieldCommands) を受けて画面を開き、閉じたらイベントを続けさせる。
    // 毎フレーム、今のモードの画面にだけ操作を渡し、同じキーで別の画面を動かさない。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Bootstrap))]
    public sealed partial class Adventure : MonoBehaviour
    {
        [SerializeField, Tooltip("店・宿・道具の効き目の JSON。空なら Resources/Rpg/menu を読む")]
        private AssetOverride<TextAsset> _menu;

        [SerializeField, Tooltip("一覧を選ぶ入力の定義 (Input Actions の JSON)。空なら Resources/Rpg/screen-input を読む")]
        private AssetOverride<TextAsset> _screenInput;

        [SerializeField, Tooltip("台詞・名前・画面の文の表 (キーと文の平たい JSON)。空なら Resources/" + ResourcePaths.StringsPath + " を読む")]
        private AssetOverride<TextAsset> _strings;

        [SerializeField, Tooltip("セーブスロットの数と名前の前置きの JSON。空なら Resources/" + ResourcePaths.SaveSlotsPath + " を読む")]
        private AssetOverride<TextAsset> _saveSlots;

        [SerializeField]
        private AdventureKeys _keys = new AdventureKeys();

        [SerializeField]
        private ScreenSounds _sounds = new ScreenSounds();

        [SerializeField, Tooltip("タイトルとセーブの一覧の部品の Prefab (SystemView を持つ)。空ならキットの仮の部品を OnGUI で描く")]
        private AssetOverride<SystemView> _viewPrefab;

        [SerializeField]
        private BattleScreen _battle;

        [SerializeField]
        private MenuScreen _menuScreen;

        [SerializeField, Tooltip("戦闘の乱数の種。同じ種と同じ指示なら同じ流れになる")]
        private int _seed;

        private Bootstrap _bootstrap;
        private AudioSource _audio;
        private TextLookup _text = new TextLookup(null);

        // 今つないでいるゲームとフィールド。新しいゲームに替わったら知らせを付け替える。
        private Game _game;
        private Field _field;

        public event Action<Game> Attached;

        public Bootstrap Bootstrap => _bootstrap != null ? _bootstrap : _bootstrap = GetComponent<Bootstrap>();

        public BattleScreen Battle => _battle;

        public MenuScreen Menu => _menuScreen;

        public MenuSpec MenuSpec { get; private set; }

        public BattleMode BattleMode { get; private set; }

        public MenuMode MenuMode { get; private set; }

        public ScreenControls Controls { get; private set; }

        public AdventureKeys Keys => _keys;

        public ScreenSounds Sounds => _sounds;

        public TextLookup Text => _text;

        public bool IsReady => MenuSpec != null && _game != null;

        // 欄に入れた JSON。空の欄は Play の始めに Resources/Rpg のファイルで埋める。
        public DataFiles Data => new DataFiles
        {
            Menu = _menu.Asset,
            ScreenInput = _screenInput.Asset,
            Strings = _strings.Asset,
            SaveSlots = _saveSlots.Asset,
        };

        public void Wire(BattleScreen battle, MenuScreen menu)
        {
            _battle = battle;
            _menuScreen = menu;
        }

        // シーンビルダーがキットの外の JSON を欄に入れる口。内容とフィールドと歩く入力はブートストラップの欄に入れる。
        public void UseData(DataFiles data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _menu = data.Menu;
            _screenInput = data.ScreenInput;
            _strings = data.Strings;
            _saveSlots = data.SaveSlots;
        }

        // 台詞・名前・画面の文をこれで引く。フィールド・戦闘・メニューの画面にも同じ表を渡す。
        public void Use(TextLookup text)
        {
            _text = text ?? throw new ArgumentNullException(nameof(text));
            Bootstrap.Use(text);
            if (_battle != null)
            {
                _battle.Use(text);
            }

            if (_menuScreen != null)
            {
                _menuScreen.Use(text);
            }

            ShowSystem();
        }

        // 読めなければ TuningJsonException か ArgumentException で断る。見つからないファイルは店も宿も無いものとする。
        public static MenuSpec LoadMenu(Content content, FieldContent field, DataFiles data)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var menu = MenuJson.Read(content, data.MenuSource());
            FieldContentJson.CheckFacilities(field, menu, data.Source(FieldFile.Scripts).Name);
            return menu;
        }

        // 文の表を読む。読めなければ誤りをログに出して null を返し、キーをそのまま見せる。
        public static StringTable LoadStrings(TextAsset strings)
        {
            if (strings == null)
            {
                return null;
            }

            if (StringTable.TryParse(strings.text, message => Debug.LogWarning(Log.Tag + " " + message), out var table, out var error))
            {
                return table;
            }

            Debug.LogError(Log.StringsRejected(strings.name, error));
            return null;
        }

        // Awake と Start を通さずに始める。ブートストラップを Begin した後に呼び、タイトルを出す。EditMode のテストはここから始める。
        public void Begin(MenuSpec menu)
        {
            MenuSpec = menu ?? throw new ArgumentNullException(nameof(menu));
            var bootstrap = Bootstrap;
            if (bootstrap.Game == null)
            {
                throw new InvalidOperationException("Begin the bootstrap with the content before the adventure");
            }

            bootstrap.TicksItself = false;
            EnsureAudio();
            EnsureScreens();
            _battle.Closed -= OnBattleClosed;
            _battle.Closed += OnBattleClosed;
            _menuScreen.Closed -= OnMenuClosed;
            _menuScreen.Closed += OnMenuClosed;
            bootstrap.GameStarted -= Attach;
            bootstrap.GameStarted += Attach;
            Attach(bootstrap.Game);
            ShowTitle();
        }

        // 1 フレーム分を進める。入力機器を読まずに操作と経過秒を受けるのは、EditMode のテストからも Play と同じ手順で進めるため。
        // field はフィールドを歩く操作、screen は一覧を選ぶ操作。フレームの始めのモードの画面にだけ渡し、閉じた画面の決定で次の画面を動かさない。
        public void Tick(FieldInput field, ScreenCommand? screen, float deltaSeconds)
        {
            if (!IsReady)
            {
                throw new InvalidOperationException("Begin with the menu before ticking");
            }

            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (Page != SystemPage.Closed)
            {
                SystemCommand(screen);
                Bootstrap.Tick(FieldInput.None, deltaSeconds);
                return;
            }

            switch (_game.Modes.Current)
            {
                case ModeKind.Field:
                    if (screen == ScreenCommand.Cancel && CanOpenMenu)
                    {
                        MenuMode.Open();
                        Bootstrap.Tick(FieldInput.None, deltaSeconds);
                    }
                    else
                    {
                        Bootstrap.Tick(field, deltaSeconds);
                    }

                    break;
                case ModeKind.Battle:
                    Bootstrap.Tick(FieldInput.None, deltaSeconds);
                    _battle.Tick(screen, deltaSeconds);
                    break;
                case ModeKind.Menu:
                    Bootstrap.Tick(FieldInput.None, deltaSeconds);
                    _menuScreen.Tick(screen, deltaSeconds);
                    break;
            }
        }

        // 歩いている途中やイベントの間に開くと、歩き終わりやイベントの続きと食い違うので、立ち止まっているときだけ開く。
        private bool CanOpenMenu => _field != null && _field.RunningEvent == null && !Bootstrap.View.IsPlayerWalking;

        private void Awake()
        {
            // ブートストラップが自分で操作を読むと、戦闘やメニューの間にも同じキーでフィールドを歩くので、最初の Update の前に止める。
            Bootstrap.TicksItself = false;
        }

        // ブートストラップの Awake で内容が読まれた後に始めるので、Awake でなく Start で読む。
        private void Start()
        {
            var bootstrap = Bootstrap;
            if (!bootstrap.IsReady)
            {
                // ブートストラップが内容か入力を読めなかった。理由はブートストラップがログに出している。
                enabled = false;
                return;
            }

            var data = Data.WithResources();
            MenuSpec menu;
            try
            {
                menu = LoadMenu(bootstrap.Content, bootstrap.FieldContent, data);
            }
            catch (Exception e) when (e is TuningJsonException || e is ArgumentException)
            {
                Debug.LogError(Log.ContentRejected(e.Message), this);
                bootstrap.TicksItself = true;
                enabled = false;
                return;
            }

            var input = data.ScreenInput;
            if (input == null)
            {
                Debug.LogError(Log.InputMissing(ScreenResources.InputPath), this);
                bootstrap.TicksItself = true;
                enabled = false;
                return;
            }

            try
            {
                Controls = ScreenControls.Load(input.text);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException)
            {
                Debug.LogError(Log.InputRejected(input.name, e.Message), this);
                bootstrap.TicksItself = true;
                enabled = false;
                return;
            }

            Controls.Enable();

            // ゲームが表を渡していなければ、欄か Resources/Rpg の表で引く。
            if (_text.Source == null)
            {
                var table = LoadStrings(data.Strings);
                if (table != null)
                {
                    Use(new TextLookup(() => table));
                }
            }

            if (Saves == null)
            {
                UseSaves(StorySaveSlotFiles.CreateDefault(data.SaveSlots));
            }

            Begin(menu);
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
            Detach();
            if (_bootstrap != null)
            {
                _bootstrap.GameStarted -= Attach;
            }

            if (_battle != null)
            {
                _battle.Closed -= OnBattleClosed;
            }

            if (_menuScreen != null)
            {
                _menuScreen.Closed -= OnMenuClosed;
            }

            Controls?.Dispose();
            Controls = null;
        }

        private void Update()
        {
            if (!IsReady || Controls == null || Bootstrap.Controls == null)
            {
                return;
            }

            Tick(Bootstrap.Controls.Read(), Controls.Read(), Time.deltaTime);
        }

        // 新しいゲームに戦闘とメニューのモードを差し込み、画面をつなぐ。ブートストラップが NewGame か Continue でゲームを替えるたびに呼ばれる。
        private void Attach(Game game)
        {
            Detach();
            _game = game;
            _field = Bootstrap.Field;
            BattleMode = new BattleMode(BattleSpec.Default, _seed);
            MenuMode = new MenuMode(game, MenuSpec);
            game.Modes.Register(BattleMode);
            game.Modes.Register(MenuMode);
            _battle.Begin(game, BattleMode);
            _menuScreen.Begin(game, MenuMode);
            game.Modes.Changed += OnModeChanged;
            _field.EventStarted += OnEventStarted;
            ShowField();
            Attached?.Invoke(game);
        }

        private void Detach()
        {
            DropEvent();
            if (_game != null)
            {
                _game.Modes.Changed -= OnModeChanged;
            }

            if (_field != null)
            {
                _field.EventStarted -= OnEventStarted;
            }

            if (_battle != null)
            {
                _battle.End();
            }

            if (_menuScreen != null)
            {
                _menuScreen.End();
            }

            _game = null;
            _field = null;
        }

        // 知らせの引数は使わず今のモードを見る。閉じた知らせの中で次の戦闘が始まると、後から届く古い知らせの to が今と違うため。
        private void OnModeChanged(ModeKind from, ModeKind to)
        {
            ShowField();
        }

        // 戦闘の間はフィールドを隠し、敵の姿の後ろにマップが透けないようにする。
        private void ShowField()
        {
            var view = Bootstrap.View;
            if (view != null && _game != null)
            {
                view.gameObject.SetActive(_game.Modes.Current != ModeKind.Battle);
            }
        }

        private void OnBattleClosed(Battle battle)
        {
            if (battle.Outcome == BattleOutcome.Lost)
            {
                Debug.Log(Log.GameOver(battle.Troop.Id), this);
                DropEvent();
                Open(SystemPage.GameOver);
                return;
            }

            EndBattleCommand(battle.Outcome);
        }

        private void OnMenuClosed()
        {
            EndFacilityCommand();
        }

        private void EnsureScreens()
        {
            if (_battle == null)
            {
                _battle = GetComponentInChildren<BattleScreen>();
            }

            if (_battle == null)
            {
                _battle = NewChild<BattleScreen>("BattleScreen");
            }

            if (_battle.Camera == null && Bootstrap.Camera != null)
            {
                _battle.Use(Bootstrap.Camera);
            }

            if (_menuScreen == null)
            {
                _menuScreen = GetComponentInChildren<MenuScreen>();
            }

            if (_menuScreen == null)
            {
                _menuScreen = NewChild<MenuScreen>("MenuScreen");
            }

            _battle.Use(_text);
            _menuScreen.Use(_text);
        }

        private void EnsureAudio()
        {
            if (_audio == null)
            {
                _audio = ScreenSounds.NewSource(gameObject);
            }
        }

        private T NewChild<T>(string name)
            where T : Component
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            return holder.AddComponent<T>();
        }

        private T CreateStandIn<T>(string name)
            where T : Component
        {
            var standIn = new GameObject(name);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<T>();
        }

        private static int Wrap(int index, int count)
        {
            return count <= 0 ? 0 : ((index % count) + count) % count;
        }
    }
}
