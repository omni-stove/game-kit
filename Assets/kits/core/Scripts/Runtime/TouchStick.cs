using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    [AddComponentMenu("GameKit/Touch Stick")]
    [DisallowMultipleComponent]
    public sealed class TouchStick : OnScreenTouchControl
    {
        // 仮の形のつまみの大きさ。台の半径に対する割合。
        private const float BuiltKnobScale = 0.45f;

        private static readonly Color _builtBaseTint = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color _builtKnobTint = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color _builtHeldKnobTint = new Color(1f, 1f, 1f, 0.9f);

        [SerializeField, Tooltip("スティックの台の絵。台の円いっぱいに描く。空なら輪を作る")]
        private AssetOverride<Texture2D> _baseImage;

        [SerializeField, Tooltip("つまみの絵。空なら円を作る")]
        private AssetOverride<Texture2D> _knobImage;

        [SerializeField, Range(0.1f, 1f), Tooltip("差し替えたつまみの絵の大きさ。台の半径に対する割合")]
        private float _knobScale = BuiltKnobScale;

        private TouchStickSpec _stick;
        private Texture2D _builtBase;
        private Texture2D _builtKnob;
        private Vector2 _knobOffset;
        private bool _deadzoneCached;
        private bool _hasBindingDeadzone;
        private float _bindingMin;
        private float _bindingMax;

        public TouchStickSpec Stick => _stick;

        // 最後に画面上のスティックへ送った値。
        public Vector2 Value { get; private set; }

        protected override string DefaultControlId => TouchControlsSpec.DefaultStickId;

        protected override string Kind => "stick";

        protected override string ControlLayout => TouchControlBinding.StickLayout;

        protected override bool Select(TouchControlsSpec spec, string id, out string action, out string controlPath)
        {
            _stick = spec.FindStick(id);
            action = _stick?.Action;
            controlPath = _stick?.ControlPath;
            return _stick != null;
        }

        protected override void Track(Touchscreen screen, float width, float height)
        {
            var area = _stick.Area;
            var center = area.CenterPixels(width, height);
            var radius = area.RadiusPixels(width, height);
            var held = Finger.Update(screen, point => area.Contains(ToNumerics(point), width, height));
            var offset = held ? ToNumerics(Finger.Position) - center : System.Numerics.Vector2.Zero;

            _knobOffset = ToUnity(TouchStickSpec.KnobOffset(offset, radius));
            SetValue(ToUnity(ToDeviceValue(_stick.Output(offset, radius))));
        }

        // アクションの値が Spec の不感帯どおりになるよう、割り当ての stickDeadzone、機器の stickDeadzone の順に逆算する。
        private System.Numerics.Vector2 ToDeviceValue(System.Numerics.Vector2 output)
        {
            // 割り当ての processor の解析は確保が大きいので、割り当てが変わるまで結果を覚えておく。
            TouchControlBinding.DeviceDeadzone(out var deviceMin, out var deviceMax);
            if (!_deadzoneCached)
            {
                _hasBindingDeadzone = TouchControlBinding.TryFindBindingDeadzone(BoundAction, controlPath, out _bindingMin, out _bindingMax);
                _deadzoneCached = true;
                // ToDeviceValue は min < max でないと例外を投げ、毎フレーム止まるので、成り立たない割り当ては逆算しない。
                if (_hasBindingDeadzone && !(_bindingMin >= 0f && _bindingMin < _bindingMax && _bindingMax <= 1f))
                {
                    Debug.LogWarning($"[Touch] binding deadzone min={_bindingMin} max={_bindingMax} on '{controlPath}' is not 0 <= min < max <= 1; skipped");
                    _hasBindingDeadzone = false;
                }
            }

            var value = output;
            if (_hasBindingDeadzone)
            {
                value = TouchStickSpec.ToDeviceValue(value, _bindingMin, _bindingMax);
            }

            return TouchStickSpec.ToDeviceValue(value, deviceMin, deviceMax);
        }

        protected override void OnBound()
        {
            _deadzoneCached = false;
        }

        protected override void OnEnable()
        {
            InputSystem.onActionChange += OnActionChange;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
            base.OnDisable();
        }

        private void OnActionChange(object obj, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged)
            {
                _deadzoneCached = false;
            }
        }

        protected override void Draw(float width, float height)
        {
            var area = _stick.Area;
            var center = ToUnity(area.CenterPixels(width, height));
            var radius = area.RadiusPixels(width, height);

            var baseImage = _baseImage.Resolve(BuiltBase);
            DrawImage(baseImage, GuiRect(center, radius, height), _baseImage.IsSet ? Color.white : _builtBaseTint);

            var knobImage = _knobImage.Resolve(BuiltKnob);
            var knobTint = _knobImage.IsSet ? Color.white : Finger.IsHeld ? _builtHeldKnobTint : _builtKnobTint;
            var knobRadius = radius * (_knobImage.IsSet ? _knobScale : BuiltKnobScale);
            DrawImage(knobImage, GuiRect(center + _knobOffset, knobRadius, height), knobTint);
        }

        protected override void ResetState()
        {
            _knobOffset = Vector2.zero;
            Value = Vector2.zero;
        }

        // 毎フレーム同じ値を送ると入力のイベントが積もるので、変わったときだけ送る。
        private void SetValue(Vector2 value)
        {
            if (value == Value)
            {
                return;
            }

            Value = value;
            Send(value);
        }

        private Texture2D BuiltBase()
        {
            if (_builtBase == null)
            {
                _builtBase = TouchShapes.Circle(TouchShapes.DefaultSize, 0.12f);
            }

            return _builtBase;
        }

        private Texture2D BuiltKnob()
        {
            if (_builtKnob == null)
            {
                _builtKnob = TouchShapes.Circle(TouchShapes.DefaultSize, 1f);
            }

            return _builtKnob;
        }

        private void OnDestroy()
        {
            DestroyBuilt(ref _builtBase);
            DestroyBuilt(ref _builtKnob);
        }

        private static void DestroyBuilt(ref Texture2D texture)
        {
            if (texture != null)
            {
                Destroy(texture);
            }

            texture = null;
        }
    }
}
