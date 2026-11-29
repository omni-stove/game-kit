using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class ButtonGlyphSpec
    {
        // タッチを入れないのは、画面のボタンの絵をキーボードやパッドで遊ぶ人に出しても、押せる物が手元に無いため。
        public static readonly IReadOnlyList<InputDeviceKind> DefaultFallbackOrder = new[] { InputDeviceKind.KeyboardMouse, InputDeviceKind.Gamepad };

        private readonly Dictionary<InputDeviceKind, Dictionary<string, string>> _keys = new Dictionary<InputDeviceKind, Dictionary<string, string>>();
        private readonly Dictionary<string, string> _pathKeys;

        public ButtonGlyphSpec(IReadOnlyList<ButtonGlyphEntry> actions, IReadOnlyList<ButtonGlyphPath> paths, IReadOnlyList<InputDeviceKind> fallbackOrder)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            if (paths == null)
            {
                throw new ArgumentNullException(nameof(paths));
            }

            if (fallbackOrder == null)
            {
                throw new ArgumentNullException(nameof(fallbackOrder));
            }

            var entries = new ButtonGlyphEntry[actions.Count];
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = actions[i] ?? throw new ArgumentException("actions must not contain null", nameof(actions));
                if (!_keys.TryGetValue(entry.Device, out var byAction))
                {
                    // Input System はアクション名を大文字小文字を区別せずに引くので、ここも同じ引き方にそろえる。
                    byAction = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    _keys.Add(entry.Device, byAction);
                }

                if (byAction.ContainsKey(entry.Action))
                {
                    throw new ArgumentException("actions contains the action '" + entry.Action + "' for " + entry.Device + " twice", nameof(actions));
                }

                byAction.Add(entry.Action, entry.Key);
                entries[i] = entry;
            }

            var pathCopy = new ButtonGlyphPath[paths.Count];
            // Input System はコントロールのパスも大文字小文字を区別しない。
            _pathKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < pathCopy.Length; i++)
            {
                var path = paths[i] ?? throw new ArgumentException("paths must not contain null", nameof(paths));
                if (_pathKeys.ContainsKey(path.Path))
                {
                    throw new ArgumentException("paths contains the path '" + path.Path + "' twice", nameof(paths));
                }

                _pathKeys.Add(path.Path, path.Key);
                pathCopy[i] = path;
            }

            var order = new InputDeviceKind[fallbackOrder.Count];
            var seen = new HashSet<InputDeviceKind>();
            for (var i = 0; i < order.Length; i++)
            {
                var device = fallbackOrder[i];
                if (!Enum.IsDefined(typeof(InputDeviceKind), device))
                {
                    throw new ArgumentException("fallbackOrder contains " + (int)device + ", which is not an input device kind", nameof(fallbackOrder));
                }

                if (!seen.Add(device))
                {
                    throw new ArgumentException("fallbackOrder contains " + device + " twice", nameof(fallbackOrder));
                }

                order[i] = device;
            }

            Actions = entries;
            Paths = pathCopy;
            FallbackOrder = order;
        }

        public static ButtonGlyphSpec Default { get; } = new ButtonGlyphSpec(
            Array.Empty<ButtonGlyphEntry>(), Array.Empty<ButtonGlyphPath>(), DefaultFallbackOrder);

        public IReadOnlyList<ButtonGlyphEntry> Actions { get; }

        public IReadOnlyList<ButtonGlyphPath> Paths { get; }

        public IReadOnlyList<InputDeviceKind> FallbackOrder { get; }

        public bool TryGetKey(string action, InputDeviceKind device, out string key)
        {
            key = null;
            if (string.IsNullOrWhiteSpace(action) || !_keys.TryGetValue(device, out var byAction))
            {
                return false;
            }

            return byAction.TryGetValue(action.Trim(), out key);
        }

        public bool TryGetPathKey(string path, out string key)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                key = null;
                return false;
            }

            return _pathKeys.TryGetValue(path.Trim(), out key);
        }

        public ButtonGlyphResult Find(string action, InputDeviceKind device)
        {
            if (TryGetKey(action, device, out var key))
            {
                return ButtonGlyphResult.Found(key, device, false);
            }

            foreach (var other in FallbackOrder)
            {
                if (other != device && TryGetKey(action, other, out key))
                {
                    return ButtonGlyphResult.Found(key, other, true);
                }
            }

            return ButtonGlyphResult.NotFound;
        }
    }
}
