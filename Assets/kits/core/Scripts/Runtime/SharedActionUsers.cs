using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // プロジェクト全体の InputSystem.actions は部品どうしで共有する。各部品が「自分が有効にしたら自分が無効に戻す」と持つと、
    // 先に有効にした 1 個が無効になったとき、まだ使っている他の部品の入力まで止まるので、使っている部品を数えて最後の 1 個で戻す。
    public static class SharedActionUsers
    {
        private static readonly Dictionary<InputAction, int> _users = new Dictionary<InputAction, int>();
        private static readonly HashSet<InputAction> _enabledHere = new HashSet<InputAction>();

        public static int CountUsers(InputAction action)
        {
            return action != null && _users.TryGetValue(action, out var count) ? count : 0;
        }

        public static void Acquire(InputAction action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            _users[action] = CountUsers(action) + 1;

            // 数えずに無効にする部品がまだあるので、使っている間に無効にされていたら有効にし直す。
            if (!action.enabled)
            {
                action.Enable();
                _enabledHere.Add(action);
            }
        }

        // Acquire していない action を渡したときは何もせず false を返す。
        public static bool Release(InputAction action)
        {
            if (action == null || !_users.TryGetValue(action, out var count))
            {
                return false;
            }

            if (count > 1)
            {
                _users[action] = count - 1;
                return true;
            }

            _users.Remove(action);

            // ここで有効にしていないアクションは、有効にした別の持ち主が戻すので触らない。
            if (_enabledHere.Remove(action))
            {
                action.Disable();
            }

            return true;
        }

        // ドメインを読み直さずに再生を始めると static の数が前の再生から残るので、再生の始めに消す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForPlay()
        {
            _users.Clear();
            _enabledHere.Clear();
        }
    }
}
