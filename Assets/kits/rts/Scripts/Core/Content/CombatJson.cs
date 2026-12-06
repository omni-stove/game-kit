using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class CombatJson
    {
        public const string ArmorItem = "armor";
        public const string UnitsItem = "units";
        public const string BuildingsItem = "buildings";
        public const string GuardLeashItem = "guardLeash";
        public const string SightBlockersItem = "sightBlockers";

        public const string ArmorIdItem = "armorId";
        public const string SightItem = "sight";
        public const string WeaponItem = "weapon";

        public const string RangeItem = "range";
        public const string CooldownItem = "cooldown";
        public const string DamageItem = "damage";
        public const string TargetingIdItem = "targetingId";
        public const string MultipliersItem = "multipliers";

        private const string _kind = "rts combat JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ArmorItem, UnitsItem, BuildingsItem, GuardLeashItem, SightBlockersItem };

        public static IReadOnlyList<string> ArmorItemNames { get; } = new[] { RtsJson.IdItem, RtsJson.NameKeyItem };

        public static IReadOnlyList<string> CombatantItemNames { get; } = new[] { RtsJson.IdItem, ArmorIdItem, SightItem, WeaponItem };

        public static IReadOnlyList<string> WeaponItemNames { get; } = new[] { RangeItem, CooldownItem, DamageItem, TargetingIdItem, MultipliersItem };

        // ユニット・建物・地形の一覧と狙いの選び方を受け取り、知らない Id をこのファイルの場所を添えて断る。
        public static CombatSpec Parse(
            string text,
            string sourceName,
            Catalog<UnitSpec> units,
            Catalog<BuildingSpec> buildings,
            Catalog<TerrainSpec> terrain,
            TargetPickers pickers)
        {
            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            if (buildings == null)
            {
                throw new ArgumentNullException(nameof(buildings));
            }

            if (terrain == null)
            {
                throw new ArgumentNullException(nameof(terrain));
            }

            if (pickers == null)
            {
                throw new ArgumentNullException(nameof(pickers));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var armor = RtsJson.ReadCatalog(fields, ArmorItem, ArmorItemNames, ReadArmor, kind => kind.Id, ArmorSpec.Create, ArmorSpec.Defaults);
                var unitList = RtsJson.ReadCatalog(
                    fields,
                    UnitsItem,
                    CombatantItemNames,
                    entry => ReadCombatant(entry, id => units.Contains(id), units.What, armor, pickers),
                    combatant => combatant.Id,
                    CombatSpec.CreateUnits,
                    CombatSpec.DefaultUnits);
                var buildingList = RtsJson.ReadCatalog(
                    fields,
                    BuildingsItem,
                    CombatantItemNames,
                    entry => ReadCombatant(entry, id => buildings.Contains(id), buildings.What, armor, pickers),
                    combatant => combatant.Id,
                    CombatSpec.CreateBuildings,
                    CombatSpec.DefaultBuildings);
                var guardLeash = fields.ReadFloat(GuardLeashItem, CombatSpec.DefaultGuardLeash);
                var blockers = SpecJsonReader.ReadStrings(fields, SightBlockersItem);
                if (blockers != null)
                {
                    for (var i = 0; i < blockers.Count; i++)
                    {
                        blockers[i] = blockers[i].Trim();
                        if (!terrain.Contains(blockers[i]))
                        {
                            throw fields.Rejected(
                                fields.ElementPath(SightBlockersItem, i),
                                "'" + blockers[i] + "' is not in the terrain (known: " + string.Join(", ", RtsJson.IdsOf(terrain)) + ")");
                        }
                    }
                }

                return SpecJsonReader.Build(fields, ItemNames, () => new CombatSpec(armor, unitList, buildingList, guardLeash, blockers));
            });
        }

        private static ArmorSpec ReadArmor(ServerDataJson.Fields fields)
        {
            return new ArmorSpec(SpecJsonReader.RequireText(fields, RtsJson.IdItem), fields.ReadString(RtsJson.NameKeyItem, null));
        }

        private static CombatantSpec ReadCombatant(
            ServerDataJson.Fields fields, Func<string, bool> known, string what, Catalog<ArmorSpec> armor, TargetPickers pickers)
        {
            var id = SpecJsonReader.RequireText(fields, RtsJson.IdItem).Trim();
            if (!known(id))
            {
                throw fields.Rejected(fields.ItemPath(RtsJson.IdItem), "'" + id + "' is not in the " + what);
            }

            var armorId = SpecJsonReader.RequireText(fields, ArmorIdItem).Trim();
            if (!armor.Contains(armorId))
            {
                throw fields.Rejected(
                    fields.ItemPath(ArmorIdItem), "'" + armorId + "' is not in the armor (known: " + string.Join(", ", RtsJson.IdsOf(armor)) + ")");
            }

            var sight = fields.ReadFloat(SightItem, CombatantSpec.DefaultSight);
            var weaponFields = fields.Object(WeaponItem, WeaponItemNames);
            var weapon = weaponFields == null ? null : SpecJsonReader.Build(weaponFields, WeaponItemNames, () => ReadWeapon(weaponFields, armor, pickers));
            return new CombatantSpec(id, armorId, sight, weapon);
        }

        private static WeaponSpec ReadWeapon(ServerDataJson.Fields fields, Catalog<ArmorSpec> armor, TargetPickers pickers)
        {
            var targetingId = fields.ReadString(TargetingIdItem, WeaponSpec.DefaultTargetingId).Trim();
            if (!pickers.Contains(targetingId))
            {
                throw fields.Rejected(
                    fields.ItemPath(TargetingIdItem), "'" + targetingId + "' is not a registered targeting (known: " + string.Join(", ", pickers.Ids) + ")");
            }

            return new WeaponSpec(
                fields.ReadFloat(RangeItem, WeaponSpec.DefaultRange),
                fields.ReadFloat(CooldownItem, WeaponSpec.DefaultCooldown),
                fields.ReadInt(DamageItem, WeaponSpec.DefaultDamage),
                targetingId,
                ReadMultipliers(fields, armor));
        }

        // 鍵が装甲の Id なので、項目名の決まった Fields ではなく、生の鍵を 1 つずつ読む。
        private static Dictionary<string, float> ReadMultipliers(ServerDataJson.Fields fields, Catalog<ArmorSpec> armor)
        {
            var node = fields.Find(MultipliersItem);
            if (node == null)
            {
                return null;
            }

            var item = fields.ItemPath(MultipliersItem);
            if (node.Kind != JsonNodeKind.Object)
            {
                throw fields.Invalid(item, node, "must be an object from an armor id to a number, but is " + node.Describe());
            }

            var multipliers = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var member in node.Members)
            {
                var path = item + "." + member.Key;
                if (!armor.Contains(member.Key))
                {
                    throw fields.Invalid(
                        path, member.Value, "names the armor '" + member.Key + "', which is not in the armor (known: " + string.Join(", ", RtsJson.IdsOf(armor)) + ")");
                }

                var multiplier = fields.ToFloat(path, member.Value);
                if (!SpecGuard.IsNonNegativeFinite(multiplier))
                {
                    throw fields.Invalid(path, member.Value, "must be a non-negative finite number");
                }

                multipliers.Add(member.Key, multiplier);
            }

            return multipliers;
        }
    }
}
