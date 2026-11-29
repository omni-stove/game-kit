using System;
using GameKit.Core;

namespace Tactics.Core
{
    // 地形の種類。見た目は表示の型を持たず、キーの文字列 (visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class TacticsTerrainSpec
    {
        public const int DefaultMoveCost = 1;
        public const bool DefaultPassable = true;
        public const int DefaultDefense = 0;

        public TacticsTerrainSpec(
            string id,
            int moveCost = DefaultMoveCost,
            bool passable = DefaultPassable,
            int defense = DefaultDefense,
            string visualId = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            // 0 を許すと、移動力を使わずに盤の端まで抜けられる地形ができてしまう。
            MoveCost = SpecGuard.AtLeast(moveCost, 1, nameof(moveCost));
            Passable = passable;

            // 負の補正は「守りにくい地形 (沼など)」として通す。ダメージは最小ダメージより下がらないので、負でも壊れない。
            Defense = defense;
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public string Id { get; }

        public int MoveCost { get; }

        public bool Passable { get; }

        public int Defense { get; }

        public string VisualId { get; }
    }
}
