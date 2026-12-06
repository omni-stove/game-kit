using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Shmup.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Shmup.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        public static IReadOnlyList<string> ActionNames => InputActions.All;

        private readonly InputActionMap _map;
        private bool _disposed;

        public Controls(InputActionAsset actions)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            _map = actions.FindActionMap(InputActions.MapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + InputActions.MapName + "'", nameof(actions));
            foreach (var name in ActionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + InputActions.MapName + "' has no action '" + name + "'", nameof(actions));
                }
            }
        }

        public InputActionAsset Actions { get; }

        public InputAction Move => _map.FindAction(InputActions.Move, true);

        public InputAction Focus => _map.FindAction(InputActions.Focus, true);

        public InputAction Shot => _map.FindAction(InputActions.Shot, true);

        public InputAction Bomb => _map.FindAction(InputActions.Bomb, true);

        public InputAction Restart => _map.FindAction(InputActions.Restart, true);

        public bool IsEnabled => !_disposed && _map.enabled;

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、topdown の Controls と同じものをここで持つ。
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

        public InputFrame Read()
        {
            return Read(Bomb.WasPressedThisFrame());
        }

        // ボムは押したフレームを呼ぶ側で取っておき、固定の刻みを 1 つも回さないフレームに押されても落とさないよう、刻みを回すときに渡させる。
        // 低速とショットは HeldInput で見るのは、macOS で Shift を押すと押しっぱなしのボタンが離されたことになるため。
        public InputFrame Read(bool bomb)
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(new System.Numerics.Vector2(move.x, move.y), HeldInput.IsHeld(Focus), HeldInput.IsHeld(Shot), bomb);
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
