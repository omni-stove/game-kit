using System;
using System.Collections.Generic;
using Brawler.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Brawler.Runtime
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

        public InputAction Attack => _map.FindAction(InputActions.Attack, true);

        public InputAction Jump => _map.FindAction(InputActions.Jump, true);

        public InputAction Special => _map.FindAction(InputActions.Special, true);

        public InputAction Grab => _map.FindAction(InputActions.Grab, true);

        public InputAction Run => _map.FindAction(InputActions.Run, true);

        public InputAction Restart => _map.FindAction(InputActions.Restart, true);

        public bool IsEnabled => !_disposed && _map.enabled;

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、platformer の Controls と同じものをここで持つ。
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

        // 押し始めは毎フレーム渡し、固定の刻みが進まないフレームの押し始めは InputFrame.Latch で次の刻みへ持ち越す。
        // 走りを HeldInput で見るのは、macOS で Shift を押すと押しっぱなしのボタンが離されたことになり、走りが切れるため。
        public InputFrame Read()
        {
            var move = Move.ReadValue<Vector2>();
            return new InputFrame(
                move.x,
                move.y,
                GameKit.Runtime.HeldInput.IsHeld(Run),
                Jump.WasPressedThisFrame(),
                Attack.WasPressedThisFrame(),
                Grab.WasPressedThisFrame(),
                Special.WasPressedThisFrame());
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
