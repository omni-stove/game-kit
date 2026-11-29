using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public sealed class ButtonGlyphResolver
    {
        public ButtonGlyphResolver(ButtonGlyphSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public ButtonGlyphSpec Spec { get; }

        // ゲームの中身に入れた JSON を先に使い、空なら Resources/Tuning/button-glyphs を読む。
        // 読めない表で起動を止めず、絵を出さないだけにするため、例外を投げずに既定の空の表を返す。
        public static ButtonGlyphSpec LoadSpec(TextAsset fromContent)
        {
            return LoadSpec(fromContent, Resources.Load<TextAsset>);
        }

        // Resources を読まずに確かめられるよう、読み方を差し替えられる形も出す。
        public static ButtonGlyphSpec LoadSpec(TextAsset fromContent, Func<string, TextAsset> fromResources)
        {
            var asset = CatalogLoader.Load(() => fromContent, ButtonGlyphJson.ResourcePath, fromResources);
            if (asset == null)
            {
                return ButtonGlyphSpec.Default;
            }

            try
            {
                return ButtonGlyphJson.Parse(asset.text, asset.name);
            }
            catch (TuningJsonException e)
            {
                Debug.LogWarning(ButtonGlyphLog.Unreadable(asset.name, e.Message));
                return ButtonGlyphSpec.Default;
            }
        }

        public ButtonGlyphResult Resolve(InputActionAsset actions, string actionId, InputDeviceKind device)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            if (string.IsNullOrWhiteSpace(actionId))
            {
                return ButtonGlyphResult.NotFound;
            }

            var action = actions.FindAction(actionId.Trim());
            return action != null ? Resolve(action, device) : Spec.Find(actionId, device);
        }

        // InputBindingOverridesStore が読み込んだ上書きは binding.effectivePath に表れるので、保存先を読み直さずにそれを見る。
        public ButtonGlyphResult Resolve(InputAction action, InputDeviceKind device)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            var found = FindBinding(action, device, out var binding);
            // 替え直しで元と同じキーを押すと元と同じパスが上書きに入るが、押すボタンは変わらないので上書きが無いものとして扱う。
            if (found && binding.overridePath != null && !string.Equals(binding.overridePath, binding.path, StringComparison.OrdinalIgnoreCase))
            {
                // 替えた先の絵が表に無いとき、替える前の絵を出すと押すボタンを取り違えるので、見つからないことにする。
                return Spec.TryGetPathKey(binding.effectivePath, out var overridden)
                    ? ButtonGlyphResult.Found(overridden, device, false)
                    : ButtonGlyphResult.NotFound;
            }

            if (Spec.TryGetKey(action.name, device, out var key))
            {
                return ButtonGlyphResult.Found(key, device, false);
            }

            if (found && Spec.TryGetPathKey(binding.effectivePath, out var byPath))
            {
                return ButtonGlyphResult.Found(byPath, device, false);
            }

            return Spec.Find(action.name, device);
        }

        // 複合の割り当て (WASD など) は 1 つのボタンでは表せないので、アクションの表の項目に任せる。
        private static bool FindBinding(InputAction action, InputDeviceKind device, out InputBinding found)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite)
                {
                    continue;
                }

                // 外した上書きはパスが空で、別の機器へ替えた上書きは機器が変わるので、どの機器の割り当てかは常に元のパスから決める。
                if (TryDeviceOf(binding.path, out var kind) && kind == device)
                {
                    found = binding;
                    return true;
                }
            }

            found = default;
            return false;
        }

        public static bool TryDeviceOf(string path, out InputDeviceKind device)
        {
            device = default;
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            var layout = InputControlPath.TryGetDeviceLayout(path);
            if (string.IsNullOrEmpty(layout))
            {
                return false;
            }

            // Touchscreen は Pointer から派生しているので、Pointer より先に見る。
            if (IsBasedOn(layout, "Touchscreen"))
            {
                device = InputDeviceKind.Touch;
                return true;
            }

            // InputDeviceKinds.Of と同じく、キーボードとポインターを 1 つの機器として扱う。
            if (IsBasedOn(layout, "Keyboard") || IsBasedOn(layout, "Pointer"))
            {
                device = InputDeviceKind.KeyboardMouse;
                return true;
            }

            if (IsBasedOn(layout, "Gamepad"))
            {
                device = InputDeviceKind.Gamepad;
                return true;
            }

            return false;
        }

        private static bool IsBasedOn(string layout, string baseLayout)
        {
            return string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase) || InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
        }
    }
}
