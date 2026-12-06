using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Rpg.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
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

        private readonly InputActionMap _map;
        private bool _disposed;

        public ScreenControls(InputActionAsset actions)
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

        public InputAction Find(string action) => _map.FindAction(action, true);

        // InputActionAsset.FromJson は形の誤りをいろいろな例外で返すので、読めない入力の定義として FormatException にそろえる。
        // core に Input Actions の JSON を読んで形の誤りを 1 つの例外にそろえる型が無いので、adv の Adv.Runtime.Controls と同じものをここで持つ。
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

        public static ScreenControls Load(string json)
        {
            var actions = Parse(json);
            try
            {
                return new ScreenControls(actions);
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
