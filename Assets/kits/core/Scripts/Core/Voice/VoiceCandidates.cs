using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 枠の値の候補を、文法の値の種類 (VoiceSlotSpec.ValuesId) ごとに持つ。
    // 班の名前や目印は遊ぶたびに変わるので、ゲームが実行中に種類ごと入れ替える。
    public sealed class VoiceCandidates
    {
        private static readonly IReadOnlyList<VoiceCandidate> _none = Array.Empty<VoiceCandidate>();

        private readonly Dictionary<string, IReadOnlyList<VoiceCandidate>> _sets =
            new Dictionary<string, IReadOnlyList<VoiceCandidate>>(StringComparer.Ordinal);

        public event Action<string> Changed;

        // Id の順に並べて返し、LLM への要求が毎回同じ順になるようにする。
        public IReadOnlyList<string> ValuesIds
        {
            get
            {
                var ids = new List<string>(_sets.Keys);
                ids.Sort(StringComparer.Ordinal);
                return ids.AsReadOnly();
            }
        }

        public void Set(string valuesId, IReadOnlyList<VoiceCandidate> candidates)
        {
            var id = SpecLists.Id(valuesId, nameof(valuesId));
            if (candidates == null)
            {
                throw new ArgumentNullException(nameof(candidates));
            }

            var copy = SpecLists.UniqueById(candidates, candidate => candidate.Id, nameof(candidates));
            _sets[id] = Array.AsReadOnly(copy);
            Changed?.Invoke(id);
        }

        public bool Remove(string valuesId)
        {
            var id = SpecLists.Id(valuesId, nameof(valuesId));
            if (!_sets.Remove(id))
            {
                return false;
            }

            Changed?.Invoke(id);
            return true;
        }

        public IReadOnlyList<VoiceCandidate> Get(string valuesId)
        {
            return _sets.TryGetValue(SpecLists.Id(valuesId, nameof(valuesId)), out var set) ? set : _none;
        }

        public VoiceCandidate Find(string valuesId, string candidateId)
        {
            return SpecLists.FindById(Get(valuesId), candidate => candidate.Id, candidateId);
        }
    }
}
