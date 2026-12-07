using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine.InputSystem;

namespace Rpg.Runtime
{
    // 一覧を選ぶ入力。map の準備と後片付けは KitControls に任せ、ここは読み方とアクションの名前だけを持つ。
    public sealed class ScreenControls : IDisposable
    {
        public const string MapName = "RpgScreens";
        public const string UpAction = "Up";
        public const string DownAction = "Down";
        public const string LeftAction = "Left";
        public const string RightAction = "Right";
        public const string ConfirmAction = "Confirm";
        public const string CancelAction = "Cancel";

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            UpAction, DownAction, LeftAction, RightAction, ConfirmAction, CancelAction,
        };

        // Read が先に見る順。決めるより先に戻るを見るのは、同じキーを割り当てても戻れなくならないようにするため。
        private static readonly (string Action, ScreenCommand Command)[] _order =
        {
            (CancelAction, ScreenCommand.Cancel),
            (ConfirmAction, ScreenCommand.Confirm),
            (UpAction, ScreenCommand.Up),
            (DownAction, ScreenCommand.Down),
            (LeftAction, ScreenCommand.Left),
            (RightAction, ScreenCommand.Right),
        };

        private readonly KitControls _controls;

        public ScreenControls(InputActionAsset actions)
            : this(new KitControls(actions, MapName, ActionNames))
        {
        }

        private ScreenControls(KitControls controls)
        {
            _controls = controls;
        }

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Find(string action) => _controls.Find(action);

        public static ScreenControls Load(string json)
        {
            return new ScreenControls(KitControls.Load(json, MapName, ActionNames));
        }

        public void Enable()
        {
            _controls.Enable();
        }

        public void Disable()
        {
            _controls.Disable();
        }

        // 1 フレームに 1 つだけ返す。同じフレームに 2 つ押しても、決めてから戻るような取り違えを起こさないため。
        public ScreenCommand? Read()
        {
            foreach (var (action, command) in _order)
            {
                if (Find(action).WasPressedThisFrame())
                {
                    return command;
                }
            }

            return null;
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}
