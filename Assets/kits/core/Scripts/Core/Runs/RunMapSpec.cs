using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class RunMapSpec
    {
        public const int DefaultLayerCount = 8;
        public const int DefaultMinRooms = 2;
        public const int DefaultMaxRooms = 4;
        public const int DefaultMaxLinks = 2;
        public const string DefaultStartKind = "start";
        public const string DefaultEndKind = "end";
        public const string DefaultRoomKind = "room";

        public static IReadOnlyList<RunRoomKind> DefaultKinds { get; } = Array.AsReadOnly(new[] { new RunRoomKind(DefaultRoomKind) });

        public static RunMapSpec Default { get; } = new RunMapSpec();

        public RunMapSpec(
            int layerCount = DefaultLayerCount,
            int minRooms = DefaultMinRooms,
            int maxRooms = DefaultMaxRooms,
            int maxLinks = DefaultMaxLinks,
            IReadOnlyList<RunRoomKind> kinds = null,
            string startKind = DefaultStartKind,
            string endKind = DefaultEndKind)
        {
            LayerCount = SpecGuard.AtLeast(layerCount, 2, nameof(layerCount));
            MinRooms = SpecGuard.AtLeast(minRooms, 1, nameof(minRooms));
            MaxRooms = SpecGuard.AtLeast(maxRooms, minRooms, nameof(maxRooms));
            MaxLinks = SpecGuard.AtLeast(maxLinks, 1, nameof(maxLinks));

            // 隣の層へは部屋ごとに MaxLinks 本までしか出せないので、狭い層の次に広い層が来ると、どこからも入れない部屋が残る。
            if ((long)minRooms * maxLinks < maxRooms)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxRooms),
                    maxRooms,
                    "maxRooms must not exceed minRooms " + minRooms.ToString(CultureInfo.InvariantCulture) + " times maxLinks "
                    + maxLinks.ToString(CultureInfo.InvariantCulture) + ", or a room after a narrow layer could not be reached");
            }

            Kinds = kinds == null ? DefaultKinds : Array.AsReadOnly(SpecLists.UniqueById(kinds, k => k.Id, nameof(kinds)));
            StartKind = SpecLists.Id(startKind, nameof(startKind));
            EndKind = SpecLists.Id(endKind, nameof(endKind));

            for (var layer = 1; layer < LayerCount - 1; layer++)
            {
                if (!HasAlwaysOpenKind(Kinds, layer))
                {
                    throw new ArgumentException(
                        "layer " + layer.ToString(CultureInfo.InvariantCulture) + " has no room kind with a positive weight that needs no unlock, so it could be left empty",
                        nameof(kinds));
                }
            }
        }

        // 始まりと終わりの部屋の層を含む。
        public int LayerCount { get; }

        // 始まりと終わりの間の層ごとの部屋の数の幅。
        public int MinRooms { get; }

        public int MaxRooms { get; }

        // 間の部屋から次の層へ出る道の数の上限。始まりの部屋は最初の層のすべてへ、最後の層の部屋はどれも終わりの部屋へつなぐ。
        public int MaxLinks { get; }

        public IReadOnlyList<RunRoomKind> Kinds { get; }

        public string StartKind { get; }

        public string EndKind { get; }

        public RunRoomKind FindKind(string id)
        {
            return SpecLists.FindById(Kinds, k => k.Id, id);
        }

        private static bool HasAlwaysOpenKind(IReadOnlyList<RunRoomKind> kinds, int layer)
        {
            foreach (var kind in kinds)
            {
                if (kind.Weight > 0.0 && kind.Unlock.Length == 0 && kind.CoversLayer(layer))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
