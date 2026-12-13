using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 状態の名前 (歩き・ジャンプなど) はキットごとに違うので列挙にせず、キーの文字列で持つ。
    public sealed class FlipbookStateMap
    {
        public static FlipbookStateMap Empty { get; } = new FlipbookStateMap(Array.Empty<FlipbookStateClip>());

        private readonly Dictionary<string, string> _clipByState;

        public FlipbookStateMap(IReadOnlyList<FlipbookStateClip> states, string fallbackClipId = "")
        {
            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            var copy = SpecLists.UniqueById(states, s => s.StateKey, nameof(states));
            _clipByState = new Dictionary<string, string>(copy.Length, StringComparer.Ordinal);
            foreach (var state in copy)
            {
                _clipByState.Add(state.StateKey, state.ClipId);
            }

            States = Array.AsReadOnly(copy);
            FallbackClipId = SpecGuard.ReferenceId(fallbackClipId);
        }

        // 書いた順。
        public IReadOnlyList<FlipbookStateClip> States { get; }

        // 表に無い状態で流すクリップ。空なら今のクリップのままにさせる。
        public string FallbackClipId { get; }

        public bool HasFallback => FallbackClipId.Length > 0;

        // 表に無ければ FallbackClipId (空のこともある) を返す。
        public string ClipFor(string stateKey)
        {
            return TryGet(stateKey, out var clipId) ? clipId : FallbackClipId;
        }

        public bool TryGet(string stateKey, out string clipId)
        {
            if (stateKey == null)
            {
                clipId = null;
                return false;
            }

            return _clipByState.TryGetValue(stateKey, out clipId);
        }
    }
}
