using GameKit.Core;

namespace Rts.Core
{
    // ユニットか建物の種類の、戦いに要る値。id は units か buildings の種類の Id。
    public sealed class CombatantSpec
    {
        public const float DefaultSight = 5f;

        public CombatantSpec(string id, string armorId, float sight = DefaultSight, WeaponSpec weapon = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            ArmorId = SpecLists.Id(armorId, nameof(armorId));
            Sight = SpecGuard.NonNegativeFinite(sight, nameof(sight));
            Weapon = weapon;
        }

        public string Id { get; }

        public string ArmorId { get; }

        // 見えるマスの半径。0 でも立っているマスは見える。
        public float Sight { get; }

        // 撃たないものは null。
        public WeaponSpec Weapon { get; }
    }
}
