using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // SettingsMenuHost と同じ GameObject (か Host の欄) に付けると、ポーズと設定の画面を出して操作を渡す。付けなければ SettingsMenuHost は今までどおり何も描かない。
    // 読むアクションの欄が空なら、キーボードとゲームパッドの決まったキーを読む自前のアクションを作る。自前のアクションはどのマップにも属さないので、メニューを開いている間も止まらない。
    [DisallowMultipleComponent]
    public sealed class SettingsMenuScreen : MonoBehaviour
    {
        public const string LogTag = SettingsMenuLog.Tag;
        public const string StandInName = "SettingsMenu (stand-in)";

        public static readonly IReadOnlyList<string> DefaultSubmitPaths = new[] { "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space", "<Gamepad>/buttonSouth" };

        public static readonly IReadOnlyList<string> DefaultCancelPaths = new[] { "<Keyboard>/escape", "<Keyboard>/backspace", "<Gamepad>/buttonEast" };

        public static readonly IReadOnlyList<string> DefaultPausePaths = new[] { "<Keyboard>/escape", "<Gamepad>/start" };

        public static readonly IReadOnlyList<string> DefaultNavigatePaths = new[] { "<Gamepad>/dpad", "<Gamepad>/leftStick" };

        [SerializeField, Tooltip("映す SettingsMenuHost。空なら同じ GameObject のものを使う")]
        private SettingsMenuHost _host;

        [SerializeField, Tooltip("ページ・項目・今の値を映す画面の Prefab (SettingsMenuView を持つ)。空ならキットの仮の画面を OnGUI で描く")]
        private AssetOverride<SettingsMenuView> _viewPrefab;

        [SerializeField, Tooltip("取り返しのつかない命令を確かめるダイアログの Prefab (ConfirmDialogView を持つ)。空ならキットの仮のダイアログを OnGUI で描く")]
        private AssetOverride<ConfirmDialogView> _confirmDialogPrefab;

        [SerializeField, Tooltip("上下で行を選び左右で値を変える Vector2 のアクション。空ならキーボードの矢印と WASD、ゲームパッドの十字キーと左スティックを読む。メニューを開いている間も止めないマップのアクションを渡す")]
        private InputActionReference _navigate;

        [SerializeField, Tooltip("決定のアクション。空なら Enter・Space・ゲームパッドの下のボタンを読む")]
        private InputActionReference _submit;

        [SerializeField, Tooltip("戻るのアクション。空なら Esc・BackSpace・ゲームパッドの右のボタンを読む")]
        private InputActionReference _cancel;

        [SerializeField, Tooltip("開く・閉じるのアクション。空なら Esc・ゲームパッドの Start を読む")]
        private InputActionReference _pause;

        [SerializeField, Tooltip("既定の文を出す言語のコード (ja・en など)。空なら OS の言語。ゲームの文の表は Use で渡す")]
        private string _language;

        [SerializeField, Min(0.01f), Tooltip("方向を倒し続けたとき、最初に繰り返すまでの秒")]
        private float _repeatDelay = SettingsMenuPresenter.DefaultRepeatDelay;

        [SerializeField, Min(0.01f), Tooltip("繰り返し始めた後、次に動かすまでの秒")]
        private float _repeatInterval = SettingsMenuPresenter.DefaultRepeatInterval;

        private readonly List<InputAction> _ownActions = new List<InputAction>();
        private SettingsMenuPresenter _presenter;
        private InputAction _navigateAction;
        private InputAction _submitAction;
        private InputAction _cancelAction;
        private InputAction _pauseAction;
        private Func<ITextSource> _gameText;
        private GameLanguage? _languageOverride;

        public SettingsMenuHost Host => _host;

        // Awake の後に使える。Host が見つからなければ null
        public SettingsMenuPresenter Presenter => _presenter;

        // 既定の文を出す言語。設定すると欄の言語より優先し、開いている画面も引き直す。
        public GameLanguage Language
        {
            get
            {
                if (_languageOverride.HasValue)
                {
                    return _languageOverride.Value;
                }

                var code = _language != null ? _language.Trim() : string.Empty;
                if (code.Length > 0 && GameLanguage.IsValidCode(code))
                {
                    return new GameLanguage(code);
                }

                return GameLanguages.Current.ForSystemLanguage(Application.systemLanguage.ToString());
            }

            set
            {
                _languageOverride = value;
                _presenter?.Refresh();
            }
        }

        public static InputAction CreateNavigateAction()
        {
            var action = new InputAction("Navigate", InputActionType.Value, expectedControlType: "Vector2");
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            action.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            foreach (var path in DefaultNavigatePaths)
            {
                action.AddBinding(path);
            }

            return action;
        }

        public static InputAction CreateButtonAction(string name, IReadOnlyList<string> paths)
        {
            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            var action = new InputAction(name, InputActionType.Button);
            foreach (var path in paths)
            {
                action.AddBinding(path);
            }

            return action;
        }

        // 先に見るゲームの文の表。言語を切り替えたら新しい表を返すよう関数で渡す。null なら core の既定の文だけを引く。
        public void Use(Func<ITextSource> gameText)
        {
            _gameText = gameText;
            _presenter?.Refresh();
        }

        public void Use(ITextSource gameText)
        {
            Use(gameText == null ? null : (Func<ITextSource>)(() => gameText));
        }

        private static bool Pressed(InputAction action)
        {
            return action != null && action.enabled && action.WasPressedThisFrame();
        }

        private void Awake()
        {
            if (_host == null)
            {
                _host = GetComponent<SettingsMenuHost>();
            }

            if (_host == null)
            {
                Debug.LogError($"{LogTag} no SettingsMenuHost to show; put one on '{name}' or set the Host field", this);
                enabled = false;
                return;
            }

            _presenter = new SettingsMenuPresenter(_host, CreateView, CreateConfirmView)
            {
                RepeatDelay = _repeatDelay,
                RepeatInterval = _repeatInterval,
            };
            _presenter.Use(() => _gameText?.Invoke(), () => Language);

            _navigateAction = Resolve(_navigate, CreateNavigateAction);
            _submitAction = Resolve(_submit, () => CreateButtonAction("Submit", DefaultSubmitPaths));
            _cancelAction = Resolve(_cancel, () => CreateButtonAction("Cancel", DefaultCancelPaths));
            _pauseAction = Resolve(_pause, () => CreateButtonAction("Pause", DefaultPausePaths));
        }

        private void OnEnable()
        {
            foreach (var action in _ownActions)
            {
                action.Enable();
            }

            _presenter?.Refresh();
        }

        private void OnDisable()
        {
            foreach (var action in _ownActions)
            {
                action.Disable();
            }
        }

        private void OnDestroy()
        {
            _presenter?.Dispose();
            _presenter = null;
            foreach (var action in _ownActions)
            {
                action.Dispose();
            }

            _ownActions.Clear();
        }

        private void Update()
        {
            if (_presenter == null)
            {
                return;
            }

            var navigate = _navigateAction != null && _navigateAction.enabled ? _navigateAction.ReadValue<Vector2>() : Vector2.zero;
            _presenter.Handle(new SettingsMenuInput(navigate, Pressed(_submitAction), Pressed(_cancelAction), Pressed(_pauseAction), Time.unscaledTime));
        }

        // 渡されたアクションは有効にも無効にもしない。ゲームのほかの画面と同じアクションを使うとき、こちらの都合で止めないため。
        private InputAction Resolve(InputActionReference reference, Func<InputAction> create)
        {
            if (reference != null && reference.action != null)
            {
                return reference.action;
            }

            var own = create();
            _ownActions.Add(own);
            return own;
        }

        private SettingsMenuView CreateView()
        {
            return _viewPrefab.Instantiate(transform, CreateStandIn);
        }

        private SettingsMenuView CreateStandIn()
        {
            var standIn = new GameObject(StandInName);
            standIn.transform.SetParent(transform, false);
            return standIn.AddComponent<StandInSettingsMenuView>();
        }

        private ConfirmDialogView CreateConfirmView()
        {
            return _confirmDialogPrefab.Instantiate(transform, () =>
            {
                var standIn = new GameObject(ConfirmDialogPresenter.StandInName);
                standIn.transform.SetParent(transform, false);
                return standIn.AddComponent<StandInConfirmDialogView>();
            });
        }
    }
}
