using System;
using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rts.Runtime
{
    // キットのアクションの名前と、1 フレームの入力 (FrameInput) への読み方を持つ。map を探す・確かめる・有効にする・片付けるは KitControls に任せる。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Rts";
        public const string PointAction = "Point";
        public const string SelectAction = "Select";
        public const string CommandAction = "Command";
        public const string AdditiveAction = "Additive";
        public const string GroupModifierAction = "GroupModifier";
        public const string PanAction = "Pan";
        public const string RotateAction = "Rotate";
        public const string ZoomAction = "Zoom";
        public const string AttackMoveAction = "AttackMove";
        public const string PatrolAction = "Patrol";
        public const string StopAction = "Stop";
        public const string HoldAction = "Hold";
        public const string BuildAction = "Build";
        public const string TrainAction = "Train";
        public const string CancelAction = "Cancel";

        // ActionNames に入れないのは、Pause の無い前の input.json も読めるようにするため。無ければ Esc でだけポーズを開く。
        public const string PauseAction = "Pause";
        public const string GroupActionPrefix = "Group";
        public const int GroupCount = 9;

        public static readonly IReadOnlyList<string> ActionNames = Names();

        private readonly KitControls _controls;
        private readonly InputAction[] _groups = new InputAction[GroupCount];

        // actions はこれが持ち、Dispose で消す。
        public Controls(InputActionAsset actions)
            : this(new KitControls(actions, MapName, ActionNames))
        {
        }

        private Controls(KitControls controls)
        {
            _controls = controls;
            for (var i = 0; i < GroupCount; i++)
            {
                _groups[i] = _controls.Find(GroupName(i + 1));
            }
        }

        public InputActionAsset Actions => _controls.Actions;

        public InputAction Point => _controls.Find(PointAction);

        public InputAction Select => _controls.Find(SelectAction);

        public InputAction Command => _controls.Find(CommandAction);

        // map に無ければ null。
        public InputAction Pause => _controls.Map.FindAction(PauseAction, false);

        public static string GroupName(int group)
        {
            if (group < 1 || group > GroupCount)
            {
                throw new ArgumentOutOfRangeException(nameof(group), group, "group must be between 1 and " + GroupCount);
            }

            return GroupActionPrefix + group;
        }

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        // 読めない JSON は FormatException、map やアクションが足りなければ ArgumentException。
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

        public FrameInput Read()
        {
            var input = new FrameInput
            {
                Pointer = Point.ReadValue<Vector2>(),
                ScreenSize = new Vector2(Screen.width, Screen.height),
                SelectPressed = Select.WasPressedThisFrame(),
                SelectHeld = Select.IsPressed(),
                SelectReleased = Select.WasReleasedThisFrame(),
                CommandPressed = Command.WasPressedThisFrame(),
                Additive = _controls.Find(AdditiveAction).IsPressed(),
                GroupModifier = _controls.Find(GroupModifierAction).IsPressed(),
                Pan = _controls.Find(PanAction).ReadValue<Vector2>(),
                Rotate = _controls.Find(RotateAction).ReadValue<float>(),
                Zoom = _controls.Find(ZoomAction).ReadValue<float>(),
                AttackMove = _controls.Find(AttackMoveAction).WasPressedThisFrame(),
                Patrol = _controls.Find(PatrolAction).WasPressedThisFrame(),
                Stop = _controls.Find(StopAction).WasPressedThisFrame(),
                Hold = _controls.Find(HoldAction).WasPressedThisFrame(),
                Build = _controls.Find(BuildAction).WasPressedThisFrame(),
                Train = _controls.Find(TrainAction).WasPressedThisFrame(),
                Cancel = _controls.Find(CancelAction).WasPressedThisFrame(),
            };

            input.PointerInside = Application.isFocused
                && input.Pointer.x >= 0f && input.Pointer.y >= 0f && input.Pointer.x <= input.ScreenSize.x && input.Pointer.y <= input.ScreenSize.y;
            for (var i = 0; i < GroupCount; i++)
            {
                if (_groups[i].WasPressedThisFrame())
                {
                    input.Group = i + 1;
                    break;
                }
            }

            return input;
        }

        public void Dispose()
        {
            _controls.Dispose();
        }

        private static IReadOnlyList<string> Names()
        {
            var names = new List<string>
            {
                PointAction, SelectAction, CommandAction, AdditiveAction, GroupModifierAction, PanAction, RotateAction, ZoomAction,
                AttackMoveAction, PatrolAction, StopAction, HoldAction, BuildAction, TrainAction, CancelAction,
            };
            for (var i = 1; i <= GroupCount; i++)
            {
                names.Add(GroupName(i));
            }

            return names.AsReadOnly();
        }
    }
}
