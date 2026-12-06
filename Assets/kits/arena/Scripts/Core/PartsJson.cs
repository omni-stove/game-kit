using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    public static class PartsJson
    {
        public const string PartsItem = "parts";

        public const string SlotItem = "slot";
        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string ModifiersItem = "modifiers";
        public const string ShotItem = "shot";

        private const string _kind = "arena parts JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { PartsItem };

        public static IReadOnlyList<string> PartItemNames { get; } = new[]
        {
            SlotItem, IdItem, NameKeyItem, VisualIdItem, ModifiersItem, ShotItem,
        };

        // parts を書かなければ既定のパーツを使う。空の配列は「パーツ無し」と読む。
        public static PartCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var parts = SpecJsonReader.ReadList(fields, PartsItem, PartItemNames, ReadPart);
                if (parts == null)
                {
                    return PartCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < parts.Count; i++)
                {
                    if (!ids.Add(parts[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(PartsItem, i) + "." + IdItem, "id '" + parts[i].Id + "' is used by more than one part");
                    }
                }

                return new PartCatalog(parts);
            });
        }

        private static PartSpec ReadPart(ServerDataJson.Fields fields)
        {
            var slot = PartSlots.FromName(fields.ToName(fields.ItemPath(SlotItem), fields.Require(SlotItem), PartSlots.Names));
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var known = slot == PartSlot.Frame ? JsonParts.FrameStatItemNames
                : slot == PartSlot.Legs ? JsonParts.LegsStatItemNames
                : JsonParts.StatItemNames;
            var modifiers = JsonParts.ReadModifiers(fields, ModifiersItem, known);
            var shot = JsonParts.ReadShot(fields, ShotItem);
            return new PartSpec(slot, id, fields.ReadString(NameKeyItem, null), fields.ReadString(VisualIdItem, null), modifiers, shot);
        }
    }
}
