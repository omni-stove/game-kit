using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core.Tests
{
    // 既定のパーツの表 (Armory.Default) を少しだけ替えた表を作る。試合は組の撃つ枠の番号を表から引くので、替えた表で組んだ機体はその表の Content で出す。
    internal static class TestArmory
    {
        // 銃 (Armory.NeedleGunId) の撃ち方だけを gun に替える。
        public static Armory WithGun(ShotPatternSpec gun)
        {
            return With(gun, null, null, null);
        }

        // 既定の枠とパーツに、extraSlots の枠と extraParts のパーツを足す。
        public static Armory WithExtra(IEnumerable<EquipmentSlotSpec> extraSlots, IEnumerable<Part> extraParts)
        {
            return With(null, extraSlots, extraParts, null);
        }

        public static Armory With(ShotPatternSpec gun, IEnumerable<EquipmentSlotSpec> extraSlots, IEnumerable<Part> extraParts, IReadOnlyList<string> fireSlots)
        {
            var items = new List<ItemSpec>();
            foreach (var item in Armory.Default.Items.Items)
            {
                items.Add(gun != null && item.Id == Armory.NeedleGunId
                    ? new ItemSpec(item.Id, item.NameKey, item.IconId, parts: new IItemPart[] { new ShotPatternPart(gun) })
                    : item);
            }

            var slots = new List<EquipmentSlotSpec>(Armory.Default.Slots);
            var equipment = new List<EquipmentItemSpec>(Armory.Default.Equipment.Items);
            if (extraSlots != null)
            {
                slots.AddRange(extraSlots);
            }

            if (extraParts != null)
            {
                foreach (var part in extraParts)
                {
                    items.Add(part.Item);
                    equipment.Add(part.Equipment);
                }
            }

            return new Armory(items, new EquipmentSpec(Armory.DefaultSourcePrefix, slots, equipment), fireSlots ?? Armory.DefaultFireSlots);
        }

        public sealed class Part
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
