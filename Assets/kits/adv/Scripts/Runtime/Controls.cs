using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Adv.Runtime
{
    // map を探す・確かめる・有効にする・片付けるは KitControls に任せ、ここはアクションの名前と Read だけを持つ。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Adv";
        public const string AdvanceAction = "Advance";
        public const string UpAction = "Up";
        public const string DownAction = "Down";
        public const string AutoAction = "Auto";
        public const string SkipAction = "Skip";
        public const string BacklogAction = "Backlog";
        public const string CancelAction = "Cancel";
        public const string LeftAction = "Left";
        public const string RightAction = "Right";
        public const string ShakeAction = "Shake";
        public const string PresentAction = "Present";
        public const string MenuAction = "Menu";
        public const string SystemAction = "System";

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            AdvanceAction, UpAction, DownAction, AutoAction, SkipAction, BacklogAction, CancelAction,
            LeftAction, RightAction, ShakeAction, PresentAction, MenuAction, SystemAction,
        };

        // Read が先に見る順。送りより先にバックログ・キャンセル・一覧を見るのは、同じキーを割り当てても開け閉めを送りに取られないようにするため。
        private static readonly (string Action, NovelCommand Command)[] _order =
        {
            (SystemAction, NovelCommand.System),
            (BacklogAction, NovelCommand.Backlog),
            (CancelAction, NovelCommand.Cancel),
            (MenuAction, NovelCommand.Menu),
            (PresentAction, NovelCommand.Present),
            (ShakeAction, NovelCommand.Shake),
            (AdvanceAction, NovelCommand.Advance),
            (UpAction, NovelCommand.Up),
            (DownAction, NovelCommand.Down),
            (LeftAction, NovelCommand.Left),
            (RightAction, NovelCommand.Right),
            (AutoAction, NovelCommand.Auto),
            (SkipAction, NovelCommand.Skip),
        };

        private readonly KitControls _controls;

        public Controls(InputActionAsset actions)
            : this(new KitControls(actions, MapName, ActionNames))
        {
        }

        private Controls(KitControls controls)
        {
            _controls = controls;
        }

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Find(string action) => _controls.Find(action);

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        public static Controls Load(string json)
        {
            return new Controls(KitControls.Load(json, MapName, ActionNames));
        }

        public void Enable()
        {
            _controls.Enable();
        }

        public void Disable()
        {
            _controls.Disable();
        }

        // 1 フレームに 1 つだけ返す。同じフレームに 2 つ押しても、台詞を 2 つ送ったり送ってから選んだりしないようにするため。
        public NovelCommand? Read()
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

        // 送りをマウスやタッチで押したなら、押した所を画面のピクセルで返す。どのボタンで送るかは input.json が決めるので、機器の種類だけで見分ける。
        public bool AdvancedByPointer(out Vector2 position)
        {
            if (Find(AdvanceAction).activeControl?.device is Pointer pointer)
            {
                position = pointer.position.ReadValue();
                return true;
            }

            position = default;
            return false;
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}
