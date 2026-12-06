using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Adv.Runtime
{
    // プロジェクト全体の Input Actions を使わないのは、キットを入れたプロジェクトごとに中身が違い、キットの動きを決められないため。
    public sealed class Controls : IDisposable
    {
        public const string MapName = "Adv";
        public const string AdvanceAction = "Advance";
        public const string UpAction = "Up";
        public const string DownAction = "Down";
        public const string AutoAction = "Auto";
        public const string SkipAction = "Skip";
        public const string BacklogAction = "Backlog";
        public const string CancelAction = "Cancel";
        public const string LeftAction = "Left";
        public const string RightAction = "Right";
        public const string ShakeAction = "Shake";
        public const string PresentAction = "Present";
        public const string MenuAction = "Menu";
        public const string SystemAction = "System";

        public static readonly IReadOnlyList<string> ActionNames = new[]
        {
            AdvanceAction, UpAction, DownAction, AutoAction, SkipAction, BacklogAction, CancelAction,
            LeftAction, RightAction, ShakeAction, PresentAction, MenuAction, SystemAction,
        };

        // Read が先に見る順。送りより先にバックログ・キャンセル・一覧を見るのは、同じキーを割り当てても開け閉めを送りに取られないようにするため。
        private static readonly (string Action, NovelCommand Command)[] _order =
        {
            (SystemAction, NovelCommand.System),
            (BacklogAction, NovelCommand.Backlog),
            (CancelAction, NovelCommand.Cancel),
            (MenuAction, NovelCommand.Menu),
            (PresentAction, NovelCommand.Present),
            (ShakeAction, NovelCommand.Shake),
            (AdvanceAction, NovelCommand.Advance),
            (UpAction, NovelCommand.Up),
            (DownAction, NovelCommand.Down),
            (LeftAction, NovelCommand.Left),
            (RightAction, NovelCommand.Right),
            (AutoAction, NovelCommand.Auto),
            (SkipAction, NovelCommand.Skip),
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

        public InputAction Find(string action) => _map.FindAction(action, true);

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

        // 1 フレームに 1 つだけ返す。同じフレームに 2 つ押しても、台詞を 2 つ送ったり送ってから選んだりしないようにするため。
        public NovelCommand? Read()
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
