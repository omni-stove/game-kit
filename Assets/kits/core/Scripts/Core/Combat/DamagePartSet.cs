using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class DamagePartSet
    {
        public static DamagePartSet None { get; } = new DamagePartSet();

        private readonly DamagePart[] _parts;

        public DamagePartSet(IReadOnlyList<DamagePart> parts = null)
        {
            _parts = SpecLists.UniqueById(parts ?? Array.Empty<DamagePart>(), part => part.Id, nameof(parts));
        }

        public IReadOnlyList<DamagePart> Parts => _parts;

        public DamagePart Find(string partId)
        {
            return SpecLists.FindById(_parts, part => part.Id, partId?.Trim());
        }

        // 一覧に無い部位を倍率 1 として黙って通すと、Id の綴り違いに気付けないので断る。
        public DamagePart Require(string partId)
        {
            return Find(partId) ?? throw new ArgumentException("no damage part has the id '" + partId + "'", nameof(partId));
        }
    }
}
