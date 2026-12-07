using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    // 枠に着けたパーツの組と、そこから出る能力と撃ち方。能力は core の Equipment が StatSheet に乗せた補正で出す。
    // StatSheet を分け合わず機体ごとに CreateSheet で作るのは、StatSheet が補正を足し引きできる入れ物で、同じ組の機体の片方の変化がもう片方へ移るため。
    public sealed class RobotBuild
    {
        private readonly List<EquippedItem> _equipped;
        private readonly ShotPatternSpec[] _shots;
        private readonly StatSheet _preview;

        // 組めない組 (知らない枠やパーツ・合わない枠・同じ枠に 2 つ) と、baseStats に無いステータスを変えるパーツの表は ArgumentException で断る。
        public RobotBuild(Armory armory, StatSheetSpec baseStats, IReadOnlyList<EquippedItem> equipped)
        {
            Armory = armory ?? throw new ArgumentNullException(nameof(armory));
            BaseStats = baseStats ?? throw new ArgumentNullException(nameof(baseStats));
            if (equipped == null)
            {
                throw new ArgumentNullException(nameof(equipped));
            }

            var problem = armory.ProblemOf(equipped, out _);
            if (problem != null)
            {
                throw new ArgumentException(problem, nameof(equipped));
            }

            _preview = new StatSheet(baseStats);
            var equipment = Equip(_preview, equipped);

            // 枠の並びは parts.json の順にそろえ、組を送るときと保存するときに並びが組んだ順で変わらないようにする。
            _equipped = new List<EquippedItem>(equipment.Equipped);
            _shots = new ShotPatternSpec[armory.FireSlots.Count];
            for (var i = 0; i < _shots.Length; i++)
            {
                var itemId = equipment.ItemIn(armory.FireSlots[i]);
                _shots[i] = itemId == null ? null : armory.ShotOf(itemId);
            }
        }

        public Armory Armory { get; }

        public StatSheetSpec BaseStats { get; }

        public IReadOnlyList<EquippedItem> Equipped => _equipped;

        public int MaxHealth => ArenaStats.HealthOf(Value(ArenaStats.MaxHealth));

        public float DownResistance => Value(ArenaStats.DownResistance);

        // 撃つ枠の数。ShotAt の番号はこの数より小さい。
        public int FireSlotCount => _shots.Length;

        public float Value(string statId)
        {
            return _preview.Value(statId);
        }

        // 空の枠は null。
        public string ItemIn(string slotId)
        {
            foreach (var entry in _equipped)
            {
                if (string.Equals(entry.SlotId, slotId, StringComparison.Ordinal))
                {
                    return entry.ItemId;
                }
            }

            return null;
        }

        // 撃つ枠の並びの番号の撃ち方。枠が空なら null。
        public ShotPatternSpec ShotAt(int fireIndex)
        {
            if (fireIndex < 0 || fireIndex >= _shots.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(fireIndex), fireIndex, "no firing slot with this index");
            }

            return _shots[fireIndex];
        }

        // 撃つ枠でない・空の枠なら null。
        public ShotPatternSpec ShotIn(string slotId)
        {
            var index = Armory.FireIndexOf(slotId);
            return index < 0 ? null : _shots[index];
        }

        // 基の値に組のパーツの補正を乗せた、この組の機体だけが持つ StatSheet。
        public StatSheet CreateSheet()
        {
            var sheet = new StatSheet(BaseStats);
            Equip(sheet, _equipped);
            return sheet;
        }

        // 所持品を通さず枠へ置く Restore を使う。試合の機体は所持を持たず、組の表から作るため。
        private Equipment Equip(StatSheet sheet, IReadOnlyList<EquippedItem> equipped)
        {
            var equipment = new Equipment(Armory.Equipment, sheet, new Inventory(Armory.Items));
            var refused = equipment.Restore(equipped);
            if (refused.Count > 0)
            {
                throw new ArgumentException("part '" + refused[0].ItemId + "' cannot go in the " + refused[0].SlotId + " slot", nameof(equipped));
            }

            return equipment;
        }
    }
}
