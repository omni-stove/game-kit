using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rpg.Core
{
    // 新しく始めたときの状態。mapId を空にすると、どのマップにもいない状態で始め、ゲームが最初の場面を選ぶ。
    public sealed class StartSpec
    {
        public const int DefaultX = 0;
        public const int DefaultY = 0;
        public const int DefaultMoney = 0;

        public static StartSpec Default { get; } = new StartSpec();

        public StartSpec(
            string mapId = null,
            int x = DefaultX,
            int y = DefaultY,
            IReadOnlyList<string> members = null,
            int money = DefaultMoney,
            IReadOnlyList<ItemCount> items = null)
        {
            MapId = SpecGuard.ReferenceId(mapId);
            X = x;
            Y = y;
            Members = ContentGuard.Ids(members, false, nameof(members));
            Money = SpecGuard.NonNegative(money, nameof(money));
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
        }

        public string MapId { get; }

        public int X { get; }

        public int Y { get; }

        public IReadOnlyList<string> Members { get; }

        public int Money { get; }

        public IReadOnlyList<ItemCount> Items { get; }
    }
}
