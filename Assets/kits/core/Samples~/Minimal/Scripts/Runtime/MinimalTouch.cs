using System;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Samples.Minimal
{
    // サンプルの Input Actions は Play の始めに JSON から作るので、シーンに置いておけず、Controls を作った後で組む。
    public static class MinimalTouch
    {
        public const string RootName = "Touch Controls";
        public const string StickPrefix = "Stick ";
        public const string ButtonPrefix = "Button ";

        public static bool HasTouchscreen => Touchscreen.current != null;

        // 止めた物の上で組み、Id とアクションを入れ終えてから動かす。先に動くと、プロジェクト全体の Input Actions につなごうとするため。
        public static GameObject Build(Transform parent, TouchControlsSpec spec, InputActionAsset actions)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            var root = new GameObject(RootName);
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            foreach (var stick in spec.Sticks)
            {
                Add<TouchStick>(root.transform, StickPrefix + stick.Id, stick.Id, spec, actions);
            }

            foreach (var button in spec.Buttons)
            {
                Add<TouchButton>(root.transform, ButtonPrefix + button.Id, button.Id, spec, actions);
            }

            root.SetActive(true);
            return root;
        }

        private static void Add<T>(Transform root, string name, string id, TouchControlsSpec spec, InputActionAsset actions)
            where T : OnScreenTouchControl
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(root, false);
            var control = piece.AddComponent<T>();
            control.ControlId = id;
            control.Actions = actions;
            control.Use(spec);
        }
    }
}
