using System;
using GameKit.Core;

namespace Rpg.Core
{
    // マップの行に書く 1 文字の意味。regionId が空のマスでは敵に出会わない。
    public sealed class FieldTileSpec
    {
        public const bool DefaultPassable = true;

        public FieldTileSpec(string symbol, bool passable = DefaultPassable, string regionId = null, string visualId = null)
        {
            if (symbol == null || symbol.Length != 1)
            {
                throw new ArgumentException(nameof(symbol) + " must be exactly one character", nameof(symbol));
            }

            Symbol = symbol[0];
            Passable = passable;
            RegionId = SpecGuard.ReferenceId(regionId);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public char Symbol { get; }

        public bool Passable { get; }

        public string RegionId { get; }

        public string VisualId { get; }
    }
}
