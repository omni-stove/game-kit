using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // parts.json。枠は core の EquipmentJson と同じ項目で書き、パーツは 1 つの要素にアイテム (id・nameKey・iconId・shot) と装備 (slots・modifiers) を並べて書く。
    // アイテムの表と装備の表を別々に書かせないのは、片方にだけ書き足して組めないパーツを作らないようにするため。
    public static class ArmoryJson
    {
        public const string SourcePrefixItem = EquipmentJson.SourcePrefixItem;
        public const string SlotsItem = EquipmentJson.SlotsItem;
        public const string FireSlotsItem = "fireSlots";
        public const string ItemsItem = EquipmentJson.ItemsItem;

        public const string IdItem = EquipmentJson.IdItem;
        public const string NameKeyItem = EquipmentJson.NameKeyItem;
        public const string IconIdItem = "iconId";
        public const string ModifiersItem = EquipmentJson.ModifiersItem;
        public const string ShotItem = "shot";

        public const string StatIdItem = EquipmentJson.StatIdItem;
        public const string KindItem = EquipmentJson.KindItem;
        public const string ValueItem = EquipmentJson.ValueItem;

        private const string _kind = "arena parts JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { SourcePrefixItem, SlotsItem, FireSlotsItem, ItemsItem };

        public static IReadOnlyList<string> SlotItemNames => EquipmentJson.SlotItemNames;

        public static IReadOnlyList<string> PartItemNames { get; } = new[] { IdItem, NameKeyItem, IconIdItem, SlotsItem, ModifiersItem, ShotItem };

        public static IReadOnlyList<string> ModifierItemNames => EquipmentJson.ModifierItemNames;

        // 何も書かなければ既定の表 (Armory.Default) を使い、ほかの JSON の空のファイルと同じに扱う。
        // 何か書いたら slots と items は書かせる。書き忘れた枠やパーツを既定の表で黙って埋めると、どのパーツで組んだのか分からなくなるため。
        // fireSlots を書かなければ、既定の撃つ枠 (gun・bomb・pod) を使う。
        public static Armory Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                if (IsBlank(fields))
                {
                    return Armory.Default;
                }

                var sourcePrefix = fields.ReadString(SourcePrefixItem, Armory.DefaultSourcePrefix);
                var slots = SpecJsonReader.ReadUniqueList(
                    fields, SlotsItem, IdItem, SlotItemNames, ReadSlot, slot => slot.Id, "slot", MissingList.Required);
                var fireSlots = SpecJsonReader.ReadStrings(fields, FireSlotsItem) ?? new List<string>(Armory.DefaultFireSlots);
                var parts = SpecJsonReader.ReadUniqueList(
                    fields, ItemsItem, IdItem, PartItemNames, ReadPart, part => part.Item.Id, "part", MissingList.Required);

                var items = new List<ItemSpec>(parts.Count);
                var equipment = new List<EquipmentItemSpec>(parts.Count);
                foreach (var part in parts)
                {
                    items.Add(part.Item);
                    equipment.Add(part.Equipment);
                }

                for (var i = 0; i < parts.Count; i++)
                {
                    foreach (var slotId in parts[i].Equipment.Slots)
                    {
                        if (!HasSlot(slots, slotId))
                        {
                            throw fields.Rejected(fields.ElementPath(ItemsItem, i) + "." + SlotsItem, "no slot with id '" + slotId + "'");
                        }
                    }
                }

                return SpecJsonReader.Build(
                    fields, ItemNames, () => new Armory(items, new EquipmentSpec(sourcePrefix, slots, equipment), fireSlots));
            });
        }

        private static bool IsBlank(ServerDataJson.Fields fields)
        {
            foreach (var name in ItemNames)
            {
                if (fields.Find(name) != null)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool HasSlot(List<EquipmentSlotSpec> slots, string slotId)
        {
            foreach (var slot in slots)
            {
                if (string.Equals(slot.Id, slotId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static EquipmentSlotSpec ReadSlot(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            return new EquipmentSlotSpec(id, entry.ReadString(NameKeyItem, null));
        }

        private static Part ReadPart(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            entry.Require(SlotsItem);
            var slots = SpecJsonReader.ReadStrings(entry, SlotsItem);
            var modifiers = SpecJsonReader.ReadList(entry, ModifiersItem, ModifierItemNames, ReadModifier);
            var shot = ShotPatternJson.ReadPart(entry, ShotItem);
            var nameKey = entry.ReadString(NameKeyItem, null);
            var iconId = entry.ReadString(IconIdItem, null);
            var item = SpecJsonReader.Build(
                entry, PartItemNames, () => new ItemSpec(id, nameKey, iconId, parts: shot == null ? null : new IItemPart[] { shot }));
            var equipment = SpecJsonReader.Build(entry, PartItemNames, () => new EquipmentItemSpec(item.Id, slots, modifiers));
            return new Part(item, equipment);
        }

        private static EquipmentModifierSpec ReadModifier(ServerDataJson.Fields entry)
        {
            var statId = SpecJsonReader.RequireText(entry, StatIdItem);
            var kind = entry.ToEnum<StatModifierKind>(entry.ItemPath(KindItem), entry.Require(KindItem));
            var value = entry.ToFloat(entry.ItemPath(ValueItem), entry.Require(ValueItem));
            return new EquipmentModifierSpec(statId, kind, value);
        }

        private sealed class Part
        {
            public Part(ItemSpec item, EquipmentItemSpec equipment)
            {
                Item = item;
                Equipment = equipment;
            }

            public ItemSpec Item { get; }

            public EquipmentItemSpec Equipment { get; }
        }
    }
}
