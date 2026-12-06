using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 開けたかどうかは進行のフラグで覚え、保存に載せる。flag を空にすると、マップと宝箱の Id から決めたキーを使う。
    public sealed class FieldChestSpec
    {
        public const string DefaultFlagPrefix = "rpg.field.chest.";

        public FieldChestSpec(string id, int x, int y, IReadOnlyList<ItemCount> items = null, int money = 0, string flag = null, string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            X = x;
            Y = y;

            var copy = new ItemCount[items?.Count ?? 0];
            for (var i = 0; i < copy.Length; i++)
            {
                if (items[i].ItemId == null)
                {
                    throw new ArgumentException(nameof(items) + " must not contain an empty entry", nameof(items));
                }

                copy[i] = items[i];
            }

            Items = Array.AsReadOnly(copy);
            Money = SpecGuard.NonNegative(money, nameof(money));
            Flag = SpecGuard.ReferenceId(flag);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public int X { get; }

        public int Y { get; }

        public IReadOnlyList<ItemCount> Items { get; }

        public int Money { get; }

        // 書いたキー。空ならマップが FieldMapSpec.FlagOf で決める。
        public string Flag { get; }

        public string VisualId { get; }

        public static string DefaultFlag(string mapId, string chestId)
        {
            return DefaultFlagPrefix + mapId + "." + chestId;
        }
    }
}
