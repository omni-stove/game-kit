using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // キットの入力の定義を、1 つの map とその中のアクションの名前で持つ。キットは Read とアクションの名前だけを持ち、探す・確かめる・有効にする・片付けるはここに任せる。
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class KitControls : IDisposable
    {
        private readonly string[] _actionNames;
        private readonly InputActionMap _map;
        private bool _disposed;

        // actions はこれが持ち、Dispose で消す。
        public KitControls(InputActionAsset actions, string mapName, IEnumerable<string> actionNames)
        {
            Actions = actions != null ? actions : throw new ArgumentNullException(nameof(actions));
            MapName = !string.IsNullOrWhiteSpace(mapName) ? mapName : throw new ArgumentException("the map name must not be empty", nameof(mapName));
            _actionNames = Names(actionNames);
            _map = actions.FindActionMap(mapName, false)
                ?? throw new ArgumentException("the input actions have no map '" + mapName + "'", nameof(actions));
            foreach (var name in _actionNames)
            {
                if (_map.FindAction(name, false) == null)
                {
                    throw new ArgumentException("the map '" + mapName + "' has no action '" + name + "'", nameof(actions));
                }
            }
        }

        public InputActionAsset Actions { get; }

        public InputActionMap Map => _map;

        public string MapName { get; }

        public IReadOnlyList<string> ActionNames => _actionNames;

        public bool IsEnabled => !_disposed && _map.enabled;

        public bool IsDisposed => _disposed;

        public InputAction this[string actionName] => Find(actionName);

        // 読めない JSON は FormatException、map やアクションが足りなければ ArgumentException。断るときは読んだ定義を消してから投げる。
        public static KitControls Load(string json, string mapName, IEnumerable<string> actionNames)
        {
            var actions = InputActionsJson.Parse(json);
            try
            {
                return new KitControls(actions, mapName, actionNames);
            }
            catch
            {
                UnityObjects.DestroySafely(actions);
                throw;
            }
        }

        // 一覧に無い名前も map にあれば返す。キットが一覧に書かず、ゲームが足したアクションを読めるようにするため。
        public InputAction Find(string actionName)
        {
            if (string.IsNullOrEmpty(actionName))
            {
                throw new ArgumentException("the action name must not be empty", nameof(actionName));
            }

            return _map.FindAction(actionName, true);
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
            if (!_disposed)
            {
                _map.Disable();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _map.Disable();
            _disposed = true;
            UnityObjects.DestroySafely(Actions);
        }

        private static string[] Names(IEnumerable<string> actionNames)
        {
            if (actionNames == null)
            {
                throw new ArgumentNullException(nameof(actionNames));
            }

            var names = new List<string>();
            foreach (var name in actionNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("an action name must not be empty", nameof(actionNames));
                }

                names.Add(name);
            }

            return names.ToArray();
        }
    }
}
