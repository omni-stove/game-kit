using System;
using System.Collections.Generic;
using GameKit.Runtime;
using RailShooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "RailShooter";
        public const string MoveAction = "Move";
        public const string AimAction = "Aim";
        public const string ShotAction = "Shot";
        public const string RollAction = "Roll";
        public const string BoostAction = "Boost";
        public const string BrakeAction = "Brake";
        public const string RestartAction = "Restart";
        public const string PauseAction = KitHostOptions.DefaultPauseActionName;

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            MoveAction, AimAction, ShotAction, RollAction, BoostAction, BrakeAction, RestartAction, PauseAction,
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

        public InputAction Move => _controls.Find(MoveAction);

        public InputAction Aim => _controls.Find(AimAction);

        public InputAction Shot => _controls.Find(ShotAction);

        public InputAction Roll => _controls.Find(RollAction);

        public InputAction Boost => _controls.Find(BoostAction);

        public InputAction Brake => _controls.Find(BrakeAction);

        public InputAction Restart => _controls.Find(RestartAction);

        // パッドの Start は Restart と同じボタンなので、遊んでいる間だけ有効にするのは Bootstrap が受け持つ。
        public InputAction Pause => _controls.Find(PauseAction);

        // 今の照準の値がマウスの動いた量 (そのフレームだけの量) か。スティックやキーは押している間ずっと同じ速さの値になる。
        public bool AimIsMouseDelta => Aim.activeControl != null && Aim.activeControl.device is Mouse;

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

        // 長さ 1 に切る前の照準の値。マウスの動いた量を欠かさず溜めるために使う。
        public System.Numerics.Vector2 ReadAimRaw()
        {
            return Finite(Aim.ReadValue<Vector2>());
        }

        // 押した・離した瞬間は毎フレーム渡し、固定の刻みが進まないフレームの分は Bootstrap が core の FrameClock で次の刻みへ持ち越す。
        public InputFrame Read()
        {
            return new InputFrame(
                Finite(Move.ReadValue<Vector2>()),
                Finite(Aim.ReadValue<Vector2>()),
                Shot.IsPressed(),
                Roll.IsPressed(),
                Boost.IsPressed(),
                Brake.IsPressed(),
                (Shot.WasPressedThisFrame() ? InputFrame.ShotPress : 0)
                | (Shot.WasReleasedThisFrame() ? InputFrame.ShotRelease : 0)
                | (Roll.WasPressedThisFrame() ? InputFrame.RollPress : 0));
        }

        public void Dispose()
        {
            _controls.Dispose();
        }

        // 割り当ての処理 (processors) の書き誤りで NaN が来ても、InputFrame が断って 1 歩も進まなくならないよう 0 にする。
        private static System.Numerics.Vector2 Finite(Vector2 value)
        {
            return float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.x) || float.IsInfinity(value.y)
                ? System.Numerics.Vector2.Zero
                : new System.Numerics.Vector2(value.x, value.y);
        }
    }
}
