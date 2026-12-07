using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 機体を組むパーツの表 (parts.json)。パーツは core の装備品 (補正を持つ ItemSpec と EquipmentItemSpec) で、枠は EquipmentSlotSpec のデータで決める。
    // 撃つ枠 (FireSlots) を枠の一覧と別に持つのは、どの枠が撃つかと、撃つボタンの番号 (InputFrame の撃つ枠の並び順) をデータで決めるため。
    public sealed class Armory
    {
        public const string DefaultSourcePrefix = "part:";

        public const string FrameSlotId = "frame";
        public const string LegsSlotId = "legs";
        public const string GunSlotId = LockOnBrain.GunSlotId;
        public const string BombSlotId = LockOnBrain.BombSlotId;
        public const string PodSlotId = LockOnBrain.PodSlotId;

        public const string SturdyFrameId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e01";
        public const string NimbleFrameId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e02";
        public const string SpringLegsId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e03";
        public const string GlideLegsId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e04";
        public const string NeedleGunId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e05";
        public const string LobBombId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e06";
        public const string DrifterPodId = "6f1d2a10-9c3e-4b7a-8e21-0a5c7d3b9e07";

        // 定数配列を直接渡すと CA1861 になるので、欄に置く。Default より前に置くのは、静的な欄が書いた順に作られるため。
        private static readonly string[] _fireSlots = { GunSlotId, BombSlotId, PodSlotId };
        private static readonly string[] _frameSlot = { FrameSlotId };
        private static readonly string[] _legsSlot = { LegsSlotId };
        private static readonly string[] _gunSlot = { GunSlotId };
        private static readonly string[] _bombSlot = { BombSlotId };
        private static readonly string[] _podSlot = { PodSlotId };

        public static IReadOnlyList<string> DefaultFireSlots { get; } = Array.AsReadOnly(_fireSlots);

        public static Armory Default { get; } = new Armory(
            new[]
            {
                new ItemSpec(SturdyFrameId, "arena.part.frame.sturdy", "part.frame.sturdy"),
                new ItemSpec(NimbleFrameId, "arena.part.frame.nimble", "part.frame.nimble"),
                new ItemSpec(SpringLegsId, "arena.part.legs.spring", "part.legs.spring"),
                new ItemSpec(GlideLegsId, "arena.part.legs.glide", "part.legs.glide"),
                new ItemSpec(
                    NeedleGunId,
                    "arena.part.gun.needle",
                    "part.gun.needle",
                    parts: new IItemPart[]
                    {
                        new ShotPatternPart(new ShotPatternSpec(
                            ShotKind.Straight, count: 3, spread: 10f, speed: 40f, delay: 0.1f, lifetime: 1.5f, damage: 30, downPower: 15f, cooldown: 0.8f, radius: 0.2f)),
                    }),
                new ItemSpec(
                    LobBombId,
                    "arena.part.bomb.lob",
                    "part.bomb.lob",
                    parts: new IItemPart[]
                    {
                        new ShotPatternPart(new ShotPatternSpec(
                            ShotKind.Arc, count: 1, speed: 14f, gravity: 20f, lifetime: 3f, damage: 60, downPower: 50f, cooldown: 1.6f, radius: 0.5f)),
                    }),
                new ItemSpec(
                    DrifterPodId,
                    "arena.part.pod.drifter",
                    "part.pod.drifter",
                    parts: new IItemPart[]
                    {
                        new ShotPatternPart(new ShotPatternSpec(
                            ShotKind.Pod, count: 2, spread: 40f, speed: 4f, turnRate: 90f, delay: 0.5f, lifetime: 6f, damage: 40, downPower: 30f, cooldown: 3f, radius: 0.4f,
                            burstRadius: 2.5f)),
                    }),
            },
            new EquipmentSpec(
                DefaultSourcePrefix,
                new[]
                {
                    new EquipmentSlotSpec(FrameSlotId, "arena.slot.frame"),
                    new EquipmentSlotSpec(LegsSlotId, "arena.slot.legs"),
                    new EquipmentSlotSpec(GunSlotId, "arena.slot.gun"),
                    new EquipmentSlotSpec(BombSlotId, "arena.slot.bomb"),
                    new EquipmentSlotSpec(PodSlotId, "arena.slot.pod"),
                },
                new[]
                {
                    new EquipmentItemSpec(SturdyFrameId, _frameSlot, new[]
                    {
                        new EquipmentModifierSpec(ArenaStats.MaxHealth, StatModifierKind.Flat, 200f),
                        new EquipmentModifierSpec(ArenaStats.Weight, StatModifierKind.Flat, 0.4f),
                        new EquipmentModifierSpec(ArenaStats.DownResistance, StatModifierKind.Flat, 0.5f),
                    }),
                    new EquipmentItemSpec(NimbleFrameId, _frameSlot, new[]
                    {
                        new EquipmentModifierSpec(ArenaStats.MaxHealth, StatModifierKind.Flat, -100f),
                        new EquipmentModifierSpec(ArenaStats.Weight, StatModifierKind.Flat, -0.25f),
                        new EquipmentModifierSpec(ArenaStats.DownResistance, StatModifierKind.Flat, -0.25f),
                    }),
                    new EquipmentItemSpec(SpringLegsId, _legsSlot, new[]
                    {
                        new EquipmentModifierSpec(ArenaStats.WalkSpeed, StatModifierKind.Flat, -1f),
                        new EquipmentModifierSpec(ArenaStats.JumpCount, StatModifierKind.Flat, 1f),
                        new EquipmentModifierSpec(ArenaStats.JumpPower, StatModifierKind.Flat, 2f),
                        new EquipmentModifierSpec(ArenaStats.LandingLagSeconds, StatModifierKind.Flat, 0.1f),
                    }),
                    new EquipmentItemSpec(GlideLegsId, _legsSlot, new[]
                    {
                        new EquipmentModifierSpec(ArenaStats.WalkSpeed, StatModifierKind.Flat, 1f),
                        new EquipmentModifierSpec(ArenaStats.JumpPower, StatModifierKind.Flat, -2f),
                        new EquipmentModifierSpec(ArenaStats.AirDashSpeed, StatModifierKind.Flat, 4f),
                        new EquipmentModifierSpec(ArenaStats.AirDashCount, StatModifierKind.Flat, 1f),
                    }),
                    new EquipmentItemSpec(NeedleGunId, _gunSlot),
                    new EquipmentItemSpec(LobBombId, _bombSlot),
                    new EquipmentItemSpec(DrifterPodId, _podSlot),
                }),
            DefaultFireSlots);

        // パーツは装備の表 (equipment) に載ったアイテムで、装備の表に無いアイテムは持たせない。組み替えで選べない物を所持に入れないため。
        // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
        public Armory(IEnumerable<ItemSpec> items, EquipmentSpec equipment, IReadOnlyList<string> fireSlots)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            Equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            Items = new ItemCatalog(items, InventoryRule.Default);
            foreach (var item in Items.Items)
            {
                if (item.IsHeld)
                {
                    throw new ArgumentException("part " + item.Id + " is a held item; parts go in the slots", nameof(items));
                }

                if (equipment.FindItem(item.Id) == null)
                {
                    throw new ArgumentException("part " + item.Id + " fits no slot; list it in the equipment items", nameof(items));
                }
            }

            foreach (var equippable in equipment.Items)
            {
                if (!Items.TryFind(equippable.ItemId, out _))
                {
                    throw new ArgumentException("equipment item " + equippable.ItemId + " is not one of the items", nameof(equipment));
                }
            }

            FireSlots = CheckFireSlots(fireSlots, equipment);
            foreach (var equippable in equipment.Items)
            {
                var shoots = ShotOf(equippable.ItemId) != null;
                var firing = false;
                foreach (var slotId in equippable.Slots)
                {
                    if (FireIndexOf(slotId) < 0)
                    {
                        continue;
                    }

                    firing = true;
                    if (!shoots)
                    {
                        throw new ArgumentException("part " + equippable.ItemId + " fits the firing slot '" + slotId + "' but has no shot", nameof(fireSlots));
                    }
                }

                // 撃たない枠にしか着かない撃ち方は撃つ入力が無く、書いても使われないので気づかせる。
                if (shoots && !firing)
                {
                    throw new ArgumentException("part " + equippable.ItemId + " has a shot but fits no firing slot", nameof(fireSlots));
                }
            }
        }

        public ItemCatalog Items { get; }

        public EquipmentSpec Equipment { get; }

        public IReadOnlyList<EquipmentSlotSpec> Slots => Equipment.Slots;

        // 撃つ枠の id。並びの番号が InputFrame の撃つボタンの番号になり、先頭が思考の木で slot を書かない節の枠になる。
        public IReadOnlyList<string> FireSlots { get; }

        public bool Contains(string itemId)
        {
            return Equipment.FindItem(itemId) != null;
        }

        public bool HasSlot(string slotId)
        {
            return Equipment.FindSlot(slotId) != null;
        }

        // 撃つ枠でなければ -1。
        public int FireIndexOf(string slotId)
        {
            for (var i = 0; i < FireSlots.Count; i++)
            {
                if (string.Equals(FireSlots[i], slotId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        // 撃たないパーツ・表に無い id は null。
        public ShotPatternSpec ShotOf(string itemId)
        {
            return Items.TryFind(itemId, out var item) ? ShotPatternPart.ShotOf(item) : null;
        }

        public ItemSpec FindItem(string itemId)
        {
            return Items.TryFind(itemId, out var item) ? item : null;
        }

        // その枠に着けられるパーツを、装備の表の並びで返す。
        public IReadOnlyList<string> ItemsFor(string slotId)
        {
            var found = new List<string>();
            foreach (var item in Equipment.Items)
            {
                if (item.Fits(slotId))
                {
                    found.Add(item.ItemId);
                }
            }

            return found;
        }

        // 組めない組なら理由を返し、index に誤りの要素の添字を入れる。組めれば null。空の枠は組めるものとし、その枠のパーツの補正と撃ち方が無いだけになる。
        public string ProblemOf(IReadOnlyList<EquippedItem> equipped, out int index)
        {
            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            var filled = new HashSet<string>(StringComparer.Ordinal);
            for (index = 0; index < equipped.Count; index++)
            {
                var entry = equipped[index];
                if (entry == null)
                {
                    return "entry " + index.ToString(CultureInfo.InvariantCulture) + " is empty";
                }

                if (!HasSlot(entry.SlotId))
                {
                    return "no slot with id '" + entry.SlotId + "'";
                }

                var item = Equipment.FindItem(entry.ItemId);
                if (item == null)
                {
                    return "no part with id '" + entry.ItemId + "'";
                }

                if (!item.Fits(entry.SlotId))
                {
                    return "part '" + entry.ItemId + "' cannot go in the " + entry.SlotId + " slot";
                }

                if (!filled.Add(entry.SlotId))
                {
                    return "the " + entry.SlotId + " slot is filled twice";
                }
            }

            index = -1;
            return null;
        }

        private static ReadOnlyCollection<string> CheckFireSlots(IReadOnlyList<string> fireSlots, EquipmentSpec equipment)
        {
            if (fireSlots == null)
            {
                throw new ArgumentNullException(nameof(fireSlots));
            }

            // 思考の木は撃つ枠の先頭を slot を書かない節の枠にするので、撃つ枠の無い表では木を回せない。
            if (fireSlots.Count == 0)
            {
                throw new ArgumentException("fireSlots must name at least one slot", nameof(fireSlots));
            }

            if (fireSlots.Count > InputFrame.MaxFireSlots)
            {
                throw new ArgumentException(
                    "fireSlots can name at most " + InputFrame.MaxFireSlots.ToString(CultureInfo.InvariantCulture) + " slots, one per fire button", nameof(fireSlots));
            }

            var list = new List<string>(fireSlots.Count);
            foreach (var slot in fireSlots)
            {
                var id = SpecLists.Id(slot, nameof(fireSlots));
                if (equipment.FindSlot(id) == null)
                {
                    throw new ArgumentException("fireSlots names the unknown slot '" + id + "'", nameof(fireSlots));
                }

                if (list.Contains(id))
                {
                    throw new ArgumentException("fireSlots names the slot '" + id + "' twice", nameof(fireSlots));
                }

                list.Add(id);
            }

            return list.AsReadOnly();
        }
    }
}
