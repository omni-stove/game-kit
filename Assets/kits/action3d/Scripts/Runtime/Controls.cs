using System;
using System.Collections.Generic;
using Action3D.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Action3D.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Action3D";
        public const string MoveAction = "Move";
        public const string LookAction = "Look";
        public const string PointAction = "Point";
        public const string JumpAction = "Jump";
        public const string PoundAction = "Pound";
        public const string RestartAction = "Restart";

        // カメラの回しをスティック (Look) とマウス (Point) で分けるのは、スティックは倒した量に秒を掛け、マウスは動いた量をそのまま使うため。
        public static readonly IReadOnlyList<string> ActionNames = new[] { MoveAction, LookAction, PointAction, JumpAction, PoundAction, RestartAction };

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

        public InputAction Look => _map.FindAction(LookAction, true);

        public InputAction Point => _map.FindAction(PointAction, true);

        public InputAction Jump => _map.FindAction(JumpAction, true);

        public InputAction Pound => _map.FindAction(PoundAction, true);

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
            if (_disposed)
            {
                return;
            }

            Disable();
            _disposed = true;
            Destroy(Actions);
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
