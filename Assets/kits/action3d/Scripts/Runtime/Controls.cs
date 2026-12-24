using System;
using System.Collections.Generic;
using Action3D.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Action3D.Runtime
{
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Action3D";
        public const string MoveAction = "Move";
        public const string LookAction = "Look";
        public const string PointAction = "Point";
        public const string JumpAction = "Jump";
        public const string PoundAction = "Pound";
        public const string RestartAction = "Restart";
        public const string PauseAction = "Pause";

        // カメラの回しをスティック (Look) とマウス (Point) で分けるのは、スティックは倒した量に秒を掛け、マウスは動いた量をそのまま使うため。
        // Pause を入れないのは、Pause を足す前に書かれたゲームの入力の JSON を断らず、ポーズだけを開けないまま遊べるようにするため。
        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, LookAction, PointAction, JumpAction, PoundAction, RestartAction };

        public static string PausePath => MapName + "/" + PauseAction;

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

        public InputAction Move => _controls[MoveAction];

        public InputAction Look => _controls[LookAction];

        public InputAction Point => _controls[PointAction];

        public InputAction Jump => _controls[JumpAction];

        public InputAction Pound => _controls[PoundAction];

        public InputAction Restart => _controls[RestartAction];

        // 入力の JSON に無ければ null。
        public InputAction Pause => _controls.Map.FindAction(PauseAction, false);

        public static InputActionAsset Parse(string json)
        {
            return InputActionsJson.Parse(json);
        }

        // Look はキーボードの矢印でも回すが、スティックと同じ -1〜1 の値で秒を掛けて回すので、パッドの感度を掛ける。
        public static System.Numerics.Vector2 Tune(System.Numerics.Vector2 turn, ControlSettings settings, InputDeviceKind device)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var sensitivity = settings.LookSensitivity(device);
            return new System.Numerics.Vector2(turn.X * sensitivity, settings.ApplyInvertLookY(turn.Y) * sensitivity);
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

        // 移動はカメラから見た向きで渡すので、今のカメラの水平の向きを一緒に入れる。
        public InputFrame Read(float cameraYaw)
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(
                new System.Numerics.Vector2(move.x, move.y), cameraYaw, Jump.WasPressedThisFrame(), Jump.IsPressed(), Pound.WasPressedThisFrame());
        }

        public System.Numerics.Vector2 ReadLook()
        {
            var look = Look.ReadValue<Vector2>();
            return new System.Numerics.Vector2(look.x, look.y);
        }

        public System.Numerics.Vector2 ReadPoint()
        {
            var point = Point.ReadValue<Vector2>();
            return new System.Numerics.Vector2(point.x, point.y);
        }

        public void Dispose()
        {
            _controls.Dispose();
        }
    }
}
