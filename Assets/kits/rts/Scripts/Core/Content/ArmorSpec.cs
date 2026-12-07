using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 装甲の種類。武器は装甲の種類ごとの倍率をデータで持ち、受けるダメージはその倍率で変わる。
    public sealed class ArmorSpec
    {
        public const string LightId = "light";
        public const string HeavyId = "heavy";
        public const string StructureId = "structure";

        public ArmorSpec(string id, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public static IdTable<ArmorSpec> Defaults { get; } = Create(new[]
        {
            new ArmorSpec(LightId, "rts.armor.light"),
            new ArmorSpec(HeavyId, "rts.armor.heavy"),
            new ArmorSpec(StructureId, "rts.armor.structure"),
        });

        public string Id { get; }

        public string NameKey { get; }

        public static IdTable<ArmorSpec> Create(IReadOnlyList<ArmorSpec> armor)
        {
            return new IdTable<ArmorSpec>(armor, kind => kind.Id, CombatJson.ArmorItem, false);
        }
    }
}
