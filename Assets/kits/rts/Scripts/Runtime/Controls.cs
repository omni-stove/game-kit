using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Rts.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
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
        public const string GroupActionPrefix = "Group";
        public const int GroupCount = 9;

        public static readonly IReadOnlyList<string> ActionNames = Names();

        private readonly InputActionMap _map;
        private readonly InputAction[] _groups = new InputAction[GroupCount];
        private bool _disposed;

        public Controls(InputActionAsset actions)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            _map = actions.FindActionMap(MapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + MapName + "'", nameof(actions));
            foreach (var name in ActionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + MapName + "' has no action '" + name + "'", nameof(actions));
                }
            }

            for (var i = 0; i < GroupCount; i++)
            {
                _groups[i] = _map.FindAction(GroupName(i + 1), true);
            }
        }

        public InputActionAsset Actions { get; }

        public InputAction Point => _map.FindAction(PointAction, true);

        public InputAction Select => _map.FindAction(SelectAction, true);

        public InputAction Command => _map.FindAction(CommandAction, true);

        public static string GroupName(int group)
        {
            if (group < 1 || group > GroupCount)
            {
                throw new ArgumentOutOfRangeException(nameof(group), group, "group must be between 1 and " + GroupCount);
            }

            return GroupActionPrefix + group;
        }

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、tactics の Tactics.Runtime.Controls と同じものをここで持つ。
        public static InputActionAsset Parse(string json)
        {
            if (json == null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            try
            {
                return InputActionAsset.FromJson(json);
            }
            catch (Exception e) when (!(e is OutOfMemoryException))
            {
                throw new FormatException("the input actions could not be read: " + e.Message, e);
            }
        }

        public static Controls Load(string json)
        {
            var actions = Parse(json);
            try
            {
                return new Controls(actions);
            }
            catch
            {
                Destroy(actions);
                throw;
            }
        }

        public void Enable()
        {
            if (!_disposed)
            {
                _map.Enable();
            }
        }

        public void Disable()
        {
            _map.Disable();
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
                Additive = Find(AdditiveAction).IsPressed(),
                GroupModifier = Find(GroupModifierAction).IsPressed(),
                Pan = Find(PanAction).ReadValue<Vector2>(),
                Rotate = Find(RotateAction).ReadValue<float>(),
                Zoom = Find(ZoomAction).ReadValue<float>(),
                AttackMove = Find(AttackMoveAction).WasPressedThisFrame(),
                Patrol = Find(PatrolAction).WasPressedThisFrame(),
                Stop = Find(StopAction).WasPressedThisFrame(),
                Hold = Find(HoldAction).WasPressedThisFrame(),
                Build = Find(BuildAction).WasPressedThisFrame(),
                Train = Find(TrainAction).WasPressedThisFrame(),
                Cancel = Find(CancelAction).WasPressedThisFrame(),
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
            if (_disposed)
            {
                return;
            }

            Disable();
            _disposed = true;
            Destroy(Actions);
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

        private static void Destroy(Object asset)
        {
            if (asset == null)
            {
                return;
            }

            // EditMode のテストでは Destroy が使えないので、Play 中でないときは DestroyImmediate で消す。
            if (Application.isPlaying)
            {
                Object.Destroy(asset);
            }
            else
            {
                Object.DestroyImmediate(asset);
            }
        }

        private InputAction Find(string name)
        {
            return _map.FindAction(name, true);
        }
    }
}
