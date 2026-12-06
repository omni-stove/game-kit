using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 仲間ごとの状態異常を core の StatusEffects で持つ。戦闘でかかった状態異常をメニューの道具や宿で治せるよう、戦闘とメニューで同じものを渡して使う。
    public sealed class PartyAilments
    {
        private readonly Dictionary<string, StatusEffects> _byMember = new Dictionary<string, StatusEffects>(StringComparer.Ordinal);

        public event Action<string> Cured;

        public StatusEffects Of(string memberId)
        {
            var id = SpecLists.Id(memberId, nameof(memberId));
            if (!_byMember.TryGetValue(id, out var effects))
            {
                effects = new StatusEffects();
                _byMember.Add(id, effects);
            }

            return effects;
        }

        public bool Has(string memberId, string kindId)
        {
            return memberId != null && _byMember.TryGetValue(memberId, out var effects) && effects.Has(kindId);
        }

        public bool HasAny(string memberId)
        {
            return memberId != null && _byMember.TryGetValue(memberId, out var effects) && effects.Count > 0;
        }

        public bool Cure(string memberId, string kindId)
        {
            if (memberId == null || !_byMember.TryGetValue(memberId, out var effects) || !effects.Remove(kindId))
            {
                return false;
            }

            Cured?.Invoke(memberId);
            return true;
        }

        public int CureAll(string memberId)
        {
            if (memberId == null || !_byMember.TryGetValue(memberId, out var effects) || effects.Count == 0)
            {
                return 0;
            }

            var count = effects.Count;
            effects.Clear();
            Cured?.Invoke(memberId);
            return count;
        }
    }
}
