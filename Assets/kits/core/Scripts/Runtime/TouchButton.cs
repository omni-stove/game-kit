using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    [AddComponentMenu("GameKit/Touch Button")]
    [DisallowMultipleComponent]
    public sealed class TouchButton : OnScreenTouchControl
    {
        private static readonly Color _builtTint = new Color(1f, 1f, 1f, 0.4f);
        private static readonly Color _builtPressedTint = new Color(1f, 1f, 1f, 0.85f);

        [SerializeField, Tooltip("ボタンの絵。ボタンの円いっぱいに描く。空なら円を作る")]
        private AssetOverride<Texture2D> _image;

        [SerializeField, Tooltip("押している間の絵。空ならボタンの絵のまま")]
        private AssetOverride<Texture2D> _pressedImage;

        private TouchButtonSpec _button;
        private Texture2D _built;

        public TouchButtonSpec Button => _button;

        public bool IsPressed { get; private set; }

        protected override string DefaultControlId => TouchControlsSpec.DefaultButtonId;

        protected override string Kind => "button";

        protected override string ControlLayout => TouchControlBinding.ButtonLayout;

        protected override bool Select(TouchControlsSpec spec, string id, out string action, out string controlPath)
        {
            _button = spec.FindButton(id);
            action = _button?.Action;
            controlPath = _button?.ControlPath;
            return _button != null;
        }

        // 指を領域の外へ滑らせても離すまでは押したままにする。押し続けの操作 (ダッシュなど) が指のぶれで切れないようにするため。
        protected override void Track(Touchscreen screen, float width, float height)
        {
            var area = _button.Area;
            var held = Finger.Update(screen, point => area.Contains(point.ToNumerics(), width, height));
            if (held == IsPressed)
            {
                return;
            }

            IsPressed = held;
            Send(held ? 1f : 0f);
        }

        protected override void Draw(float width, float height)
        {
            var area = _button.Area;
            var rect = GuiRect(area.CenterPixels(width, height).ToUnity(), area.RadiusPixels(width, height), height);
            if (IsPressed && _pressedImage.IsSet)
            {
                DrawImage(_pressedImage.Asset, rect, Color.white);
                return;
            }

            var tint = _image.IsSet ? Color.white : IsPressed ? _builtPressedTint : _builtTint;
            DrawImage(_image.Resolve(Built), rect, tint);
        }

        protected override void ResetState()
        {
            IsPressed = false;
        }

        private Texture2D Built()
        {
            if (_built == null)
            {
                _built = TouchShapes.Circle(TouchShapes.DefaultSize, 1f);
            }

            return _built;
        }

        private void OnDestroy()
        {
            if (_built != null)
            {
                Destroy(_built);
            }

            _built = null;
        }
    }
}
