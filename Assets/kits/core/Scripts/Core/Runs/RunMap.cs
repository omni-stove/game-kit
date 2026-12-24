using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 始まりの部屋から層ごとに進み、終わりの部屋で閉じる。どの部屋も始まりから届き、終わりへ進める。
    public sealed class RunMap
    {
        private readonly RunRoom[][] _layers;

        private RunMap(RunRoom[][] layers, RunRoom[] rooms)
        {
            _layers = layers;
            Rooms = Array.AsReadOnly(rooms);
        }

        // Id の順。
        public IReadOnlyList<RunRoom> Rooms { get; }

        public int LayerCount => _layers.Length;

        public RunRoom Start => Rooms[0];

        public RunRoom End => Rooms[Rooms.Count - 1];

        public IReadOnlyList<RunRoom> RoomsIn(int layer)
        {
            if (layer < 0 || layer >= _layers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(layer), layer, "layer must be between 0 and " + (_layers.Length - 1));
            }

            return Array.AsReadOnly(_layers[layer]);
        }

        public RunRoom Room(int id)
        {
            return id >= 0 && id < Rooms.Count ? Rooms[id] : null;
        }

        public static RunMap Generate(RunMapSpec spec, int seed, RunUnlockSet unlocked)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (unlocked == null)
            {
                throw new ArgumentNullException(nameof(unlocked));
            }

            var kinds = new string[spec.LayerCount][];
            kinds[0] = new[] { spec.StartKind };
            kinds[spec.LayerCount - 1] = new[] { spec.EndKind };
            for (var layer = 1; layer < spec.LayerCount - 1; layer++)
            {
                var width = spec.MinRooms + RunRandom.Below(spec.MaxRooms - spec.MinRooms + 1, HashRandom.Sample(seed, layer, RunRandom.WidthStream));
                var open = OpenKinds(spec, layer, unlocked);
                var total = TotalWeight(open);
                kinds[layer] = new string[width];
                for (var slot = 0; slot < width; slot++)
                {
                    var point = HashRandom.Sample(seed, layer, slot, RunRandom.KindStream) * total;
                    kinds[layer][slot] = open[WeightedPick.Index(open, k => k.Weight, point)].Id;
                }
            }

            var firstId = new int[spec.LayerCount];
            for (var layer = 1; layer < spec.LayerCount; layer++)
            {
                firstId[layer] = firstId[layer - 1] + kinds[layer - 1].Length;
            }

            var layers = new RunRoom[spec.LayerCount][];
            var rooms = new List<RunRoom>();
            for (var layer = 0; layer < spec.LayerCount; layer++)
            {
                var width = kinds[layer].Length;
                var links = layer == spec.LayerCount - 1 ? null : Links(spec, seed, layer, width, kinds[layer + 1].Length);
                layers[layer] = new RunRoom[width];
                for (var slot = 0; slot < width; slot++)
                {
                    int[] next;
                    if (links == null)
                    {
                        next = Array.Empty<int>();
                    }
                    else
                    {
                        next = new int[links[slot][1] - links[slot][0] + 1];
                        for (var i = 0; i < next.Length; i++)
                        {
                            next[i] = firstId[layer + 1] + links[slot][0] + i;
                        }
                    }

                    var room = new RunRoom(firstId[layer] + slot, layer, slot, kinds[layer][slot], next);
                    layers[layer][slot] = room;
                    rooms.Add(room);
                }
            }

            return new RunMap(layers, rooms.ToArray());
        }

        // 部屋ごとに次の層の続いた範囲 [最初, 最後] へつなぐ。隣の部屋の範囲は端の 1 部屋だけを分け合うか、すぐ後から始めるので、道が交わらず、次の層のどの部屋にも入る道がある。
        private static int[][] Links(RunMapSpec spec, int seed, int layer, int from, int to)
        {
            var links = new int[from][];

            // 始まりの部屋は 1 つしか無く、枝の数で絞ると最初の層の幅が枝の数を越えられないので、すべてへつなぐ。終わりへは 1 本ずつになる。
            if (layer == 0 || to == 1)
            {
                for (var i = 0; i < from; i++)
                {
                    links[i] = new[] { 0, to - 1 };
                }

                return links;
            }

            // 枝の数を大きく書いたときに足し算と掛け算が溢れないよう、long で数える。
            long k = spec.MaxLinks;
            var last = to - 1;
            var hi = -1;
            for (var i = 0; i < from; i++)
            {
                // 残りの部屋が 1 つあたり k 部屋ずつ新しく受け持っても、次の層の終わりまで届くように選ぶ。
                var rest = from - 1 - i;
                var mustReach = last - (rest * k);
                int lo;
                if (i == 0)
                {
                    lo = 0;
                }
                else
                {
                    var canShare = hi + k - 1 >= mustReach;
                    var canAdvance = hi < last;
                    if (canShare && canAdvance)
                    {
                        lo = HashRandom.Sample(seed, layer, 2 * i, RunRandom.LinkStream) < 0.5 ? hi : hi + 1;
                    }
                    else
                    {
                        lo = canShare ? hi : hi + 1;
                    }
                }

                var hiMin = (int)Math.Max(lo, mustReach);
                var hiMax = (int)Math.Min(lo + k - 1, last);
                hi = hiMin + RunRandom.Below(hiMax - hiMin + 1, HashRandom.Sample(seed, layer, (2 * i) + 1, RunRandom.LinkStream));
                links[i] = new[] { lo, hi };
            }

            return links;
        }

        private static List<RunRoomKind> OpenKinds(RunMapSpec spec, int layer, RunUnlockSet unlocked)
        {
            var open = new List<RunRoomKind>();
            foreach (var kind in spec.Kinds)
            {
                if (kind.Weight > 0.0 && kind.CoversLayer(layer) && kind.IsOpen(unlocked))
                {
                    open.Add(kind);
                }
            }

            return open;
        }

        private static double TotalWeight(List<RunRoomKind> kinds)
        {
            var total = 0.0;
            foreach (var kind in kinds)
            {
                total += kind.Weight;
            }

            return total;
        }
    }
}
