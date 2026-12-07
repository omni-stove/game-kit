using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Tactics.Core
{
    public sealed class UnitCatalog
    {
        public const string SwordsmanId = "swordsman";
        public const string LancerId = "lancer";
        public const string ArcherId = "archer";
        public const string ArmorId = "armor";

        private readonly IdTable<UnitSpec> _table;

        public static readonly UnitCatalog Default = new UnitCatalog(new[]
        {
            new UnitSpec(
                SwordsmanId,
                nameKey: "tactics.unit.swordsman",
                visualId: "unit.swordsman",
                maxHealth: 20,
                move: 5,
                attack: 8,
                defense: 3,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.AggressiveId),
            new UnitSpec(
                LancerId,
                nameKey: "tactics.unit.lancer",
                visualId: "unit.lancer",
                maxHealth: 22,
                move: 4,
                attack: 9,
                defense: 4,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.AggressiveId),
            new UnitSpec(
                ArcherId,
                nameKey: "tactics.unit.archer",
                visualId: "unit.archer",
                maxHealth: 16,
                move: 4,
                attack: 7,
                defense: 1,
                minRange: 2,
                maxRange: 2,
                aiId: AiCatalog.DefensiveId),
            new UnitSpec(
                ArmorId,
                nameKey: "tactics.unit.armor",
                visualId: "unit.armor",
                maxHealth: 28,
                move: 3,
                attack: 10,
                defense: 7,
                minRange: 1,
                maxRange: 1,
                aiId: AiCatalog.DefensiveId),
        });

        // 空の一覧も受ける。地図が置く種類が無いことは、ファイルをまたいで Content が断る。
        public UnitCatalog(IEnumerable<UnitSpec> kinds)
        {
            if (kinds == null)
            {
                throw new ArgumentNullException(nameof(kinds));
            }

            _table = new IdTable<UnitSpec>(new List<UnitSpec>(kinds), kind => kind.Id, "unit kinds", allowEmpty: true);
        }

        public IReadOnlyList<UnitSpec> Kinds => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public UnitSpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}
