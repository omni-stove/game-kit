using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // Console の行を Unity に依存させずに作り、EditMode のテストで同じ行を確かめられるようにする。
    public static class MinimalLog
    {
        public const string EquipmentTag = "[Equipment]";
        public const string CraftTag = "[Craft]";
        public const string CodexTag = "[Codex]";
        public const string ExploreTag = "[Explore]";
        public const string FastTravelTag = "[FastTravel]";

        public static string Equipment(string slotId, EquipmentResult result, Equipment equipment)
        {
            if (equipment == null)
            {
                throw new ArgumentNullException(nameof(equipment));
            }

            var item = slotId != null ? equipment.ItemIn(slotId) : null;
            return EquipmentTag + " " + (slotId ?? "(no slot)") + ": " + result + ", now " + (item ?? "empty") + "; " + Stats(equipment.Stats);
        }

        public static string Craft(string recipeId, CraftResult result, Inventory inventory)
        {
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }

            return CraftTag + " " + (recipeId ?? "(no recipe)") + ": " + result + "; carrying " + Carried(inventory);
        }

        public static string Codex(CodexDiscovery discovery, int completed, int total)
        {
            if (discovery == null)
            {
                throw new ArgumentNullException(nameof(discovery));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1}: {2} -> {3}{4}; {5}/{6} complete",
                CodexTag,
                discovery.Entry.Id,
                discovery.PreviousStage ?? "new",
                discovery.Stage,
                discovery.Completed ? " (complete)" : string.Empty,
                completed,
                total);
        }

        public static string Explore(int revealed, MapReveal map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} +{1} cells; {2}/{3} explored ({4:0}%)",
                ExploreTag,
                revealed,
                map.RevealedCount,
                map.Spec.CellCount,
                map.RevealedFraction * 100f);
        }

        public static string Discovered(FastTravelPoint point)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            return FastTravelTag + " discovered " + point;
        }

        public static string Selected(FastTravelPoint point)
        {
            return FastTravelTag + " destination " + (point != null ? point.ToString() : "none (no point discovered)");
        }

        public static string Traveled(FastTravelPoint point)
        {
            if (point == null)
            {
                throw new ArgumentNullException(nameof(point));
            }

            return FastTravelTag + " traveled to " + point;
        }

        public static string TravelRefused(FastTravelRefusal refusal, string destinationId, string blockerId)
        {
            return FastTravelTag + " refused " + (destinationId ?? "(no destination)") + ": " + refusal
                + (string.IsNullOrEmpty(blockerId) ? string.Empty : " (" + blockerId + ")");
        }

        private static string Stats(StatSheet stats)
        {
            var parts = new List<string>();
            foreach (var stat in stats.Spec.Stats)
            {
                parts.Add(stat.Id + "=" + stats.Value(stat.Id).ToString("0.##", CultureInfo.InvariantCulture));
            }

            return string.Join(", ", parts);
        }

        private static string Carried(Inventory inventory)
        {
            var builder = new StringBuilder();
            foreach (var item in inventory.Catalog.Items)
            {
                var count = inventory.CountOf(item.Id);
                if (count == 0)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(item.Id).Append(" x").Append(count.ToString(CultureInfo.InvariantCulture));
            }

            return builder.Length == 0 ? "nothing" : builder.ToString();
        }
    }
}
