using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 装甲の種類と、ユニット・建物の種類ごとの装甲・視界・武器。書かなかった種類は最初の装甲で、既定の視界を持ち、撃たない。
    public sealed class CombatSpec
    {
        public const float DefaultGuardLeash = 3f;

        public static readonly IReadOnlyList<string> DefaultSightBlockers = Array.AsReadOnly(new[] { TerrainSpec.RockId });

        private readonly HashSet<string> _sightBlockers = new HashSet<string>(StringComparer.Ordinal);

        public CombatSpec(
            Catalog<ArmorSpec> armor = null,
            Catalog<CombatantSpec> units = null,
            Catalog<CombatantSpec> buildings = null,
            float guardLeash = DefaultGuardLeash,
            IReadOnlyList<string> sightBlockers = null)
        {
            Armor = armor ?? ArmorSpec.Defaults;
            Units = units ?? DefaultUnits;
            Buildings = buildings ?? DefaultBuildings;
            Check(Units, nameof(units));
            Check(Buildings, nameof(buildings));
            GuardLeash = SpecGuard.NonNegativeFinite(guardLeash, nameof(guardLeash));

            var blockers = new List<string>();
            foreach (var id in sightBlockers ?? DefaultSightBlockers)
            {
                var trimmed = SpecLists.Id(id, nameof(sightBlockers));
                if (_sightBlockers.Add(trimmed))
                {
                    blockers.Add(trimmed);
                }
            }

            SightBlockers = blockers.AsReadOnly();
            Unlisted = new CombatantSpec("unlisted", Armor.All[0].Id);
        }

        public static Catalog<CombatantSpec> DefaultUnits { get; } = CreateUnits(new[]
        {
            new CombatantSpec(
                UnitSpec.WorkerId,
                ArmorSpec.LightId,
                sight: 5f,
                weapon: new WeaponSpec(range: 0.5f, cooldown: 1.5f, damage: 3, targetingId: TargetPickers.AttackerId)),
            new CombatantSpec(
                UnitSpec.SoldierId,
                ArmorSpec.HeavyId,
                sight: 6f,
                weapon: new WeaponSpec(
                    range: 4f,
                    cooldown: 1f,
                    damage: 8,
                    targetingId: TargetPickers.NearestId,
                    multipliers: new Dictionary<string, float>(StringComparer.Ordinal) { { ArmorSpec.HeavyId, 0.75f }, { ArmorSpec.StructureId, 0.5f } })),
            new CombatantSpec(
                UnitSpec.ArcherId,
                ArmorSpec.LightId,
                sight: 7f,
                weapon: new WeaponSpec(
                    range: 6f,
                    cooldown: 1.5f,
                    damage: 7,
                    targetingId: TargetPickers.NearestId,
                    multipliers: new Dictionary<string, float>(StringComparer.Ordinal) { { ArmorSpec.LightId, 1.5f }, { ArmorSpec.StructureId, 0.25f } })),
            new CombatantSpec(
                UnitSpec.RiderId,
                ArmorSpec.HeavyId,
                sight: 6f,
                weapon: new WeaponSpec(
                    range: 0.75f,
                    cooldown: 1f,
                    damage: 12,
                    targetingId: TargetPickers.NearestId,
                    multipliers: new Dictionary<string, float>(StringComparer.Ordinal) { { ArmorSpec.StructureId, 1.5f } })),
        });

        public static Catalog<CombatantSpec> DefaultBuildings { get; } = CreateBuildings(new[]
        {
            new CombatantSpec(BuildingSpec.HeadquartersId, ArmorSpec.StructureId, sight: 7f),
            new CombatantSpec(BuildingSpec.BarracksId, ArmorSpec.StructureId, sight: 5f),
        });

        public static CombatSpec Default { get; } = new CombatSpec();

        public Catalog<ArmorSpec> Armor { get; }

        public Catalog<CombatantSpec> Units { get; }

        public Catalog<CombatantSpec> Buildings { get; }

        // その場を守るユニットが、守る場所から射程の外へ追いかけてよいマスの数。0 なら動かずに撃つだけ。
        public float GuardLeash { get; }

        // 視線を切る地形の Id。
        public IReadOnlyList<string> SightBlockers { get; }

        // units・buildings に書かなかった種類の値。
        public CombatantSpec Unlisted { get; }

        public static Catalog<CombatantSpec> CreateUnits(IReadOnlyList<CombatantSpec> units)
        {
            return new Catalog<CombatantSpec>(units, unit => unit.Id, CombatJson.UnitsItem);
        }

        public static Catalog<CombatantSpec> CreateBuildings(IReadOnlyList<CombatantSpec> buildings)
        {
            return new Catalog<CombatantSpec>(buildings, building => building.Id, CombatJson.BuildingsItem);
        }

        public CombatantSpec ForUnit(string typeId)
        {
            return Units.TryFind(typeId, out var spec) ? spec : Unlisted;
        }

        public CombatantSpec ForBuilding(string typeId)
        {
            return Buildings.TryFind(typeId, out var spec) ? spec : Unlisted;
        }

        public bool BlocksSight(string terrainId)
        {
            return terrainId != null && _sightBlockers.Contains(terrainId);
        }

        private void Check(Catalog<CombatantSpec> combatants, string paramName)
        {
            foreach (var combatant in combatants.All)
            {
                if (!Armor.Contains(combatant.ArmorId))
                {
                    throw new ArgumentException(
                        paramName + " '" + combatant.Id + "' wears the armor '" + combatant.ArmorId + "', which is not in the armor (known: "
                        + string.Join(", ", RtsJson.IdsOf(Armor)) + ")",
                        paramName);
                }

                if (combatant.Weapon == null)
                {
                    continue;
                }

                foreach (var armorId in combatant.Weapon.Multipliers.Keys)
                {
                    if (!Armor.Contains(armorId))
                    {
                        throw new ArgumentException(
                            paramName + " '" + combatant.Id + "' has a multiplier for the armor '" + armorId + "', which is not in the armor (known: "
                            + string.Join(", ", RtsJson.IdsOf(Armor)) + ")",
                            paramName);
                    }
                }
            }
        }
    }
}
