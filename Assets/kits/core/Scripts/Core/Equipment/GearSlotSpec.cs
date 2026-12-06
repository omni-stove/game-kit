using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class GearSlotSpec
    {
        private readonly string[] _itemKinds;

        public GearSlotSpec(string id, IReadOnlyList<string> itemKinds, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            _itemKinds = CopyKinds(itemKinds ?? throw new ArgumentNullException(nameof(itemKinds)));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public IReadOnlyList<string> ItemKinds => _itemKinds;

        public string NameKey { get; }

        public bool Accepts(string itemKind)
        {
            return itemKind != null && Array.IndexOf(_itemKinds, itemKind) >= 0;
        }

        // 何も付けられないスロットは置いても使えないので、読み込みで断る。
        private static string[] CopyKinds(IReadOnlyList<string> itemKinds)
        {
            if (itemKinds.Count == 0)
            {
                throw new ArgumentException(nameof(itemKinds) + " must name at least one item kind", nameof(itemKinds));
            }

            var copy = new string[itemKinds.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = SpecLists.Id(itemKinds[i], nameof(itemKinds));
                if (!seen.Add(copy[i]))
                {
                    throw new ArgumentException(nameof(itemKinds) + " contains the kind '" + copy[i] + "' twice", nameof(itemKinds));
                }
            }

            return copy;
        }
    }
}
