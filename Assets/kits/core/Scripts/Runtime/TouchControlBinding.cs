using System;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 画面の操作をアクションへ直に書き込む口は Input System に無いので、アクションが割り当てているパッドのコントロールを画面上の機器で動かす。
    public static class TouchControlBinding
    {
        public const string StickLayout = "Vector2";
        public const string ButtonLayout = "Button";

        // Spec に書いたパスを先に使い、無ければ割り当てから探す。
        public static string Resolve(InputAction action, string controlPath, string controlLayout)
        {
            if (!string.IsNullOrWhiteSpace(controlPath))
            {
                return controlPath.Trim();
            }

            return action == null ? null : FindPath(action, controlLayout);
        }

        // 替え直した割り当ても画面の操作に効かせるため、元のパスではなく effectivePath を見る。
        // パッドに限るのは、画面上のキーボードやマウスを足すと Keyboard.current などが替わり、本物のキーボードの読み取りを奪うため。
        public static string FindPath(InputAction action, string controlLayout)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (string.IsNullOrEmpty(controlLayout))
            {
                throw new ArgumentException("control layout must not be empty", nameof(controlLayout));
            }

            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite)
                {
                    continue;
                }

                var path = binding.effectivePath;
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                var device = InputControlPath.TryGetDeviceLayout(path);
                if (string.IsNullOrEmpty(device) || !IsBasedOn(device, "Gamepad"))
                {
                    continue;
                }

                var layout = InputControlPath.TryGetControlLayout(path);
                if (!string.IsNullOrEmpty(layout) && IsBasedOn(layout, controlLayout))
                {
                    return path;
                }
            }

            return null;
        }

        private static bool IsBasedOn(string layout, string baseLayout)
        {
            return string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase) || InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
        }
    }
}
