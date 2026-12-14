using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 仲間ごとの状態異常を StatusEffects で持つ。戦闘でかかった状態異常をメニューの道具や宿で治せるよう、ゲームが 1 つ持ち、戦闘とメニューで同じものを使う。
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

        public IReadOnlyList<ActiveStatusEffect> ActiveOf(string memberId)
        {
            return memberId != null && _byMember.TryGetValue(memberId, out var effects) ? effects.Active : Array.Empty<ActiveStatusEffect>();
        }

        public bool Has(string memberId, string kindId)
        {
            return memberId != null && _byMember.TryGetValue(memberId, out var effects) && effects.Has(kindId);
        }

        // 残りをターンで数えるか秒で数えるかはゲームが決めるので、ここでは秒のまま返す。
        public float RemainingSeconds(string memberId, string kindId)
        {
            return Has(memberId, kindId) ? _byMember[memberId].RemainingSeconds(kindId) : 0f;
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

        // 戦闘の終わりや読み込みで入れ替えるときは治したのではないので、Cured を知らせない。
        public void Clear()
        {
            _byMember.Clear();
        }

        // 仲間から外すのも治したのではないので、Cured を知らせない。
        public void Forget(string memberId)
        {
            if (memberId != null)
            {
                _byMember.Remove(memberId);
            }
        }
    }
}
