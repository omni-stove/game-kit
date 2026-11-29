using System;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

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

        // 機器のスティックの stickDeadzone は、引数が無いときプロジェクトの設定の値を読む。
        public static void DeviceDeadzone(out float min, out float max)
        {
            var settings = InputSystem.settings;
            min = settings.defaultDeadzoneMin;
            max = settings.defaultDeadzoneMax;
        }

        // 割り当て (path) に付いた stickDeadzone の min / max。無ければ false。引数が 0 のときは機器と同じく設定の値を読む。
        public static bool TryFindBindingDeadzone(InputAction action, string path, out float min, out float max)
        {
            min = 0f;
            max = 0f;
            if (action == null || string.IsNullOrEmpty(path))
            {
                return false;
            }

            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite || !string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var processors = binding.effectiveProcessors;
                if (string.IsNullOrEmpty(processors))
                {
                    continue;
                }

                foreach (var processor in NameAndParameters.ParseMultiple(processors))
                {
                    if (!string.Equals(processor.name, "stickDeadzone", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    DeviceDeadzone(out var defaultMin, out var defaultMax);
                    min = defaultMin;
                    max = defaultMax;
                    foreach (var parameter in processor.parameters)
                    {
                        var value = parameter.value.ToSingle();
                        if (string.Equals(parameter.name, "min", StringComparison.OrdinalIgnoreCase) && value > 0f)
                        {
                            min = value;
                        }
                        else if (string.Equals(parameter.name, "max", StringComparison.OrdinalIgnoreCase) && value > 0f)
                        {
                            max = value;
                        }
                    }

                    return true;
                }
            }

            return false;
        }

        private static bool IsBasedOn(string layout, string baseLayout)
        {
            return string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase) || InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout);
        }
    }
}
