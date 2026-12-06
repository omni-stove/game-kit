using System;
using System.Collections.Generic;
using RailShooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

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

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            MoveAction, AimAction, ShotAction, RollAction, BoostAction, BrakeAction, RestartAction,
        };

        private readonly InputActionMap _map;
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
        }

        public InputActionAsset Actions { get; }

        public InputAction Move => _map.FindAction(MoveAction, true);

        public InputAction Aim => _map.FindAction(AimAction, true);

        public InputAction Shot => _map.FindAction(ShotAction, true);

        public InputAction Roll => _map.FindAction(RollAction, true);

        public InputAction Boost => _map.FindAction(BoostAction, true);

        public InputAction Brake => _map.FindAction(BrakeAction, true);

        public InputAction Restart => _map.FindAction(RestartAction, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、Minimal サンプルの MinimalControls と同じものをここで持つ。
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

        // 今の照準の値がマウスの動いた量 (そのフレームだけの量) か。スティックやキーは押している間ずっと同じ速さの値になる。
        public bool AimIsMouseDelta => Aim.activeControl != null && Aim.activeControl.device is Mouse;

        // 長さ 1 に切る前の照準の値。マウスの動いた量を欠かさず溜めるために使う。
        public System.Numerics.Vector2 ReadAimRaw()
        {
            return Finite(Aim.ReadValue<Vector2>());
        }

        // ボタンは押しているかどうかだけを渡す。押した・離した瞬間は Game が前の歩と比べて決める。
        public InputFrame Read()
        {
            return new InputFrame(
                Finite(Move.ReadValue<Vector2>()),
                Finite(Aim.ReadValue<Vector2>()),
                Shot.IsPressed(),
                Roll.IsPressed(),
                Boost.IsPressed(),
                Brake.IsPressed());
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

        // 割り当ての処理 (processors) の書き誤りで NaN が来ても、InputFrame が断って 1 歩も進まなくならないよう 0 にする。
        private static System.Numerics.Vector2 Finite(Vector2 value)
        {
            return float.IsNaN(value.x) || float.IsNaN(value.y) || float.IsInfinity(value.x) || float.IsInfinity(value.y)
                ? System.Numerics.Vector2.Zero
                : new System.Numerics.Vector2(value.x, value.y);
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
    }
}
