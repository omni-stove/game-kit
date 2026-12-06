using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 道具の名前や値段は items.json が持つので、ここは道具の Id で引いて、フィールドでの効き目だけを足す。
    public sealed class FieldItemSpec
    {
        public const ItemTarget DefaultTarget = ItemTarget.One;
        public const int DefaultHp = 0;
        public const int DefaultMp = 0;
        public const bool DefaultRevives = false;

        public FieldItemSpec(
            string itemId,
            ItemTarget target = DefaultTarget,
            int hp = DefaultHp,
            int mp = DefaultMp,
            IReadOnlyList<string> cures = null,
            bool revives = DefaultRevives)
        {
            ItemId = SpecGuard.LowercaseUuid(itemId, nameof(itemId));
            Target = SpecGuard.Defined(target, nameof(target));
            Hp = SpecGuard.NonNegative(hp, nameof(hp));
            Mp = SpecGuard.NonNegative(mp, nameof(mp));
            Cures = ContentGuard.Ids(cures, false, nameof(cures));
            Revives = revives;

            // 何も効かない道具は使っても減るだけなので、書き忘れとして断る。
            if (Hp == 0 && Mp == 0 && Cures.Count == 0)
            {
                throw new ArgumentException("the field item '" + ItemId + "' restores no hp or mp and cures nothing", nameof(itemId));
            }

            if (Revives && Hp == 0)
            {
                throw new ArgumentException(nameof(revives) + " needs some " + nameof(hp) + " to bring the member back with", nameof(revives));
            }
        }

        public string ItemId { get; }

        public ItemTarget Target { get; }

        public int Hp { get; }

        public int Mp { get; }

        public IReadOnlyList<string> Cures { get; }

        public bool Revives { get; }
    }
}
