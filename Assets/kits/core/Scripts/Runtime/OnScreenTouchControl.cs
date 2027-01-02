using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;

namespace GameKit.Runtime
{
    // 置き場所・大きさ・つなぐアクションは JSON の Spec の Id で引き、部品には Id と差し替えの絵だけを持たせる。
    // uGUI の部品にしないのは、Canvas も EventSystem も無い空のシーンに置くだけで動かせるようにするため。指は Touchscreen から直に読み、絵は OnGUI で描く。
    public abstract class OnScreenTouchControl : OnScreenControl
    {
        [SerializeField, Tooltip("タッチの操作の置き場所の JSON。空なら Resources/" + TouchControlsJson.ResourcePath + " から読み、それも無ければキットの既定の並べ方を使う")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("Spec のアクション名を引く Input Actions。空ならプロジェクト全体の Input Actions (InputSystem.actions)")]
        private InputActionAsset _actions;

        [SerializeField, Tooltip("JSON の中で引く操作の id。空なら既定の id")]
        private string _controlId;

        private readonly TouchFinger _finger = new TouchFinger();
        private TouchControlsSpec _spec;
        private string _sourceName;
        private string _controlPath;
        private bool _live;

        public TouchControlsSpec Spec
        {
            get
            {
                if (_spec == null)
                {
                    var source = TuningAssets.Read(_tuning.Asset, TouchControlsJson.ResourcePath);
                    _sourceName = source.Name;
                    _spec = TouchControlsLoader.ReadSpec(source.Text, source.Name);
                }

                return _spec;
            }
        }

        public string ControlId
        {
            get => string.IsNullOrWhiteSpace(_controlId) ? DefaultControlId : _controlId.Trim();
            set => Reconnect(() => _controlId = value);
        }

        public InputActionAsset Actions
        {
            get => _actions;
            set => Reconnect(() => _actions = value);
        }

        // 画面上の機器のコントロールを動かせているか。Spec や割り当てに誤りがあれば false のまま、ログに理由を残す。
        public bool IsLive => _live;

        protected TouchFinger Finger => _finger;

        protected abstract string DefaultControlId { get; }

        protected abstract string Kind { get; }

        protected abstract string ControlLayout { get; }

        protected override string controlPathInternal
        {
            get => _controlPath;
            set => _controlPath = value;
        }

        public void Use(TouchControlsSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            Reconnect(() =>
            {
                _spec = spec;
                _sourceName = nameof(Use);
            });
        }

        // 選んだ項目の action と controlPath を返す。Id が Spec に無ければ false。
        protected abstract bool Select(TouchControlsSpec spec, string id, out string action, out string controlPath);

        // Spec の controlPath で直に指したときは null。
        protected InputAction BoundAction { get; private set; }

        // safeArea の内側を画面とみなして Spec の位置と大きさを測る。触れる範囲も絵も CenterPixels・RadiusPixels・Contains で測り、同じだけ動かす。
        protected abstract void Track(Touchscreen screen, ScreenSafeArea safeArea);

        protected abstract void Draw(ScreenSafeArea safeArea);

        // 画面上の機器のコントロールは止めるときに SentDefaultValueToControl で戻すので、ここでは部品が覚えている値と絵の状態だけを戻す。
        protected abstract void ResetState();

        // つなぐたびに呼ぶ。Use や Actions のつなぎ直しは OnEnable を通らないので、割り当てから引いた値を覚える派生はここで捨てる。
        protected virtual void OnBound()
        {
        }

        protected override void OnEnable()
        {
            Connect();
        }

        protected override void OnDisable()
        {
            Disconnect();
        }

        protected void Send<TValue>(TValue value)
            where TValue : struct
        {
            if (_live && control != null)
            {
                SendValueToControl(value);
            }
        }

        // 画面座標は左下が 0、OnGUI は左上が 0 なので、上下を返して描く場所にする。
        public static Rect GuiRect(Vector2 centerPixels, float radiusPixels, float screenHeight)
        {
            return new Rect(centerPixels.x - radiusPixels, screenHeight - centerPixels.y - radiusPixels, radiusPixels * 2f, radiusPixels * 2f);
        }

        // 画面座標 (左下が 0) での中心。余白の無い画面では、Spec の割合を画面の大きさに掛けた所になる。
        public static Vector2 CenterPixels(TouchArea area, ScreenSafeArea safeArea)
        {
            return safeArea.ToScreen(area.CenterPixels(safeArea.InnerWidth, safeArea.InnerHeight)).ToUnity();
        }

        public static float RadiusPixels(TouchArea area, ScreenSafeArea safeArea)
        {
            return area.RadiusPixels(safeArea.InnerWidth, safeArea.InnerHeight);
        }

        // screenPoint は画面座標 (左下が 0)。
        public static bool Contains(TouchArea area, ScreenSafeArea safeArea, Vector2 screenPoint)
        {
            return area.Contains(safeArea.ToInner(screenPoint.ToNumerics()), safeArea.InnerWidth, safeArea.InnerHeight);
        }

        protected static void DrawImage(Texture image, Rect rect, Color tint)
        {
            if (image == null)
            {
                return;
            }

            var previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        private void Update()
        {
            if (!_live)
            {
                return;
            }

            var safeArea = SafeAreaScreen.Current;
            if (HasRoom(safeArea))
            {
                Track(Touchscreen.current, safeArea);
            }
        }

        private void OnGUI()
        {
            if (!_live || Event.current.type != EventType.Repaint)
            {
                return;
            }

            var safeArea = SafeAreaScreen.Current;
            if (HasRoom(safeArea))
            {
                Draw(safeArea);
            }
        }

        private static bool HasRoom(ScreenSafeArea safeArea)
        {
            return safeArea.InnerWidth > 0f && safeArea.InnerHeight > 0f;
        }

        private void Reconnect(Action change)
        {
            // 編集中は OnEnable が呼ばれず画面上の機器も作らないので、Play 中だけつなぎ直す。
            var wasEnabled = Application.isPlaying && isActiveAndEnabled;
            if (wasEnabled)
            {
                Disconnect();
            }

            change();
            if (wasEnabled)
            {
                Connect();
            }
        }

        private void Connect()
        {
            var spec = Spec;
            var id = ControlId;
            if (!Select(spec, id, out var actionName, out var explicitPath))
            {
                Debug.LogWarning(TouchControlsLog.UnknownId(Kind, id, _sourceName), this);
                return;
            }

            InputAction action = null;
            if (string.IsNullOrWhiteSpace(explicitPath))
            {
                var asset = _actions != null ? _actions : InputSystem.actions;
                if (asset == null)
                {
                    Debug.LogError(TouchControlsLog.NoActions(id, actionName), this);
                    return;
                }

                action = asset.FindAction(actionName);
                if (action == null)
                {
                    Debug.LogError(TouchControlsLog.UnknownAction(id, actionName, asset.name), this);
                    return;
                }
            }

            var path = TouchControlBinding.Resolve(action, explicitPath, ControlLayout);
            if (path == null)
            {
                Debug.LogError(TouchControlsLog.NoBinding(id, actionName, ControlLayout), this);
                return;
            }

            _controlPath = path;
            BoundAction = action;
            OnBound();
            try
            {
                base.OnEnable();
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
            {
                // 書き損じたパスで画面上の機器が作れなくても、ほかの操作とゲームは止めない。
                Debug.LogError(TouchControlsLog.NoControl(id, path), this);
                Debug.LogException(e, this);
                return;
            }

            _live = true;
            if (control == null)
            {
                Debug.LogError(TouchControlsLog.NoControl(id, path), this);
                Disconnect();
                return;
            }

            // SendValueToControl は値の型が合わないコントロールに ArgumentException を投げるので、Spec の controlPath に別の型を書いたときはここで止める。
            var expectedType = ControlLayout == TouchControlBinding.StickLayout ? typeof(Vector2) : typeof(float);
            if (control.valueType != expectedType)
            {
                Debug.LogError(TouchControlsLog.NoControl(id, path), this);
                Disconnect();
                return;
            }

            if (!InputDeviceKinds.IsOnScreen(control.device))
            {
                InputSystem.AddDeviceUsage(control.device, InputDeviceKinds.OnScreenUsage);
            }

            Debug.Log(TouchControlsLog.Ready(id, path), this);
        }

        private void Disconnect()
        {
            _finger.Release();
            ResetState();
            if (!_live)
            {
                return;
            }

            _live = false;
            if (control != null)
            {
                SentDefaultValueToControl();
            }

            base.OnDisable();
        }
    }
}
