using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 補正の値を持たずスロットと Id だけを持つのは、補正を装備の表から引き直して、表を直した値を古い保存にも効かせるため。
    public static class EquipmentSave
    {
        public const int Version = 1;

        public const string VersionItem = "version";
        public const string EquippedListItem = "equipped";
        public const string SlotIdItem = "slotId";
        public const string ItemIdItem = "itemId";

        private static readonly SaveMigration _migration = new SaveMigration(VersionItem, Version, Array.Empty<SaveMigrationStep>());

        public static string ToJson(IReadOnlyList<EquippedItem> equipped)
        {
            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            var builder = new StringBuilder();
            builder.Append("{\"").Append(VersionItem).Append("\":").Append(Version.ToString(CultureInfo.InvariantCulture))
                .Append(",\"").Append(EquippedListItem).Append("\":[");
            for (var i = 0; i < equipped.Count; i++)
            {
                var entry = equipped[i] ?? throw new ArgumentException("equipped must not contain null", nameof(equipped));
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append("{\"").Append(SlotIdItem).Append("\":");
                SaveJson.AppendString(builder, entry.SlotId);
                builder.Append(",\"").Append(ItemIdItem).Append("\":");
                SaveJson.AppendString(builder, entry.ItemId);
                builder.Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static IReadOnlyList<EquippedItem> FromJson(string text, out string problem)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved equipment is empty";
                return null;
            }

            object parsed;
            try
            {
                parsed = SaveJson.Parse(text);
            }
            catch (FormatException e)
            {
                problem = "the saved equipment is not valid JSON: " + e.Message;
                return null;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                problem = "the saved equipment is not a JSON object";
                return null;
            }

            root = _migration.Upgrade(root, out var refusal, out var upgradeProblem);
            if (root == null)
            {
                problem = "the saved equipment " + (refusal == SaveUpgradeRefusal.StepFailed ? "could not be upgraded: " : "has an unknown version: ") + upgradeProblem;
                return null;
            }

            if (!root.TryGetValue(EquippedListItem, out var equipped) || !(equipped is List<object> list))
            {
                problem = "the saved equipment has no equipped list";
                return null;
            }

            var entries = new EquippedItem[list.Count];
            var slots = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < list.Count; i++)
            {
                entries[i] = ReadEntry(list[i], i, out problem);
                if (entries[i] == null)
                {
                    return null;
                }

                if (!slots.Add(entries[i].SlotId))
                {
                    problem = "the saved equipment fills the slot '" + entries[i].SlotId + "' twice";
                    return null;
                }
            }

            problem = null;
            return entries;
        }

        private static EquippedItem ReadEntry(object value, int index, out string problem)
        {
            var at = "entry " + index.ToString(CultureInfo.InvariantCulture) + " of the saved equipment";
            if (!(value is Dictionary<string, object> entry))
            {
                problem = at + " is not a JSON object";
                return null;
            }

            if (!entry.TryGetValue(SlotIdItem, out var slotId) || !(slotId is string slot))
            {
                problem = at + " has no slot id";
                return null;
            }

            if (!entry.TryGetValue(ItemIdItem, out var itemId) || !(itemId is string item))
            {
                problem = at + " has no item id";
                return null;
            }

            try
            {
                problem = null;
                return new EquippedItem(slot, item);
            }
            catch (ArgumentException e)
            {
                problem = at + ": " + e.Message;
                return null;
            }
        }
    }
}
