using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Samples.Minimal
{
    // HUD は毎フレーム描き直すので、引いた文を覚えておき、機器・割り当て・言語が変わったときだけ引き直す。
    public sealed class MinimalButtonHints : IDisposable
    {
        public const string LogTag = MinimalTexts.LogTag;

        private readonly Dictionary<(InputDeviceKind, string), string> _cache = new Dictionary<(InputDeviceKind, string), string>();
        private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly MinimalControls _controls;
        private readonly LastUsedInputDevice _device;
        private StringTable _cachedTable;
        private bool _disposed;

        public MinimalButtonHints(ButtonGlyphSpec spec, MinimalControls controls, LastUsedInputDevice device)
        {
            Resolver = new ButtonGlyphResolver(spec ?? throw new ArgumentNullException(nameof(spec)));
            _controls = controls ?? throw new ArgumentNullException(nameof(controls));
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _controls.BindingsChanged += Invalidate;
            _device.Changed += OnDeviceChanged;
        }

        public event Action Changed;

        public ButtonGlyphResolver Resolver { get; }

        public InputDeviceKind Device => _device.Current;

        public string Display(InputAction action, StringTable table)
        {
            return Display(action, table, Device);
        }

        public string Display(InputAction action, StringTable table, InputDeviceKind device)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (!ReferenceEquals(table, _cachedTable))
            {
                _cache.Clear();
                _cachedTable = table;
            }

            var key = (device, action.name);
            if (_cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            var text = Find(action, table, device);
            _cache[key] = text;
            return text;
        }

        // 今の機器に割り当ての無いアクションだけを、表の順でほかの機器のものに替える。割り当てがあるのに表に無いときに
        // ほかの機器のボタンを出すと、押すボタンを取り違えるため。
        public ButtonGlyphResult Resolve(InputAction action, InputDeviceKind device, out InputDeviceKind shown)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            shown = device;
            if (HasBindingFor(action, device))
            {
                return Resolver.Resolve(action, device);
            }

            foreach (var other in Resolver.Spec.FallbackOrder)
            {
                if (other != device && HasBindingFor(action, other))
                {
                    shown = other;
                    var result = Resolver.Resolve(action, other);
                    return result.IsFound ? ButtonGlyphResult.Found(result.Key, other, true) : result;
                }
            }

            return Resolver.Spec.Find(action.name, device);
        }

        public static bool HasBindingFor(InputAction action, InputDeviceKind device)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            foreach (var binding in action.bindings)
            {
                if (binding.isComposite)
                {
                    continue;
                }

                if (ButtonGlyphResolver.TryDeviceOf(binding.path, out var kind) && kind == device)
                {
                    return true;
                }
            }

            return false;
        }

        public void Invalidate()
        {
            _cache.Clear();
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _controls.BindingsChanged -= Invalidate;
            _device.Changed -= OnDeviceChanged;
        }

        private string Find(InputAction action, StringTable table, InputDeviceKind device)
        {
            var result = Resolve(action, device, out var shown);
            if (result.IsFound)
            {
                if (table.Contains(result.Key))
                {
                    return table.Get(result.Key);
                }

                // 表示のキーは JSON から来るので、文字の表に足し忘れたときに 1 度だけ知らせ、割り当ての名前で続ける。
                if (_reported.Add(result.Key))
                {
                    Debug.LogWarning($"{LogTag} the button glyph key '{result.Key}' for '{action.name}' has no text; showing the binding name instead");
                }
            }

            // 選び直したキーが表に無いときも押すボタンは分かるよう、Input System の割り当ての名前を出す。
            var display = _controls.DisplayOf(action, shown);
            return string.IsNullOrEmpty(display) ? action.GetBindingDisplayString() : display;
        }

        private void OnDeviceChanged(InputDeviceKind device)
        {
            Changed?.Invoke();
        }
    }
}
