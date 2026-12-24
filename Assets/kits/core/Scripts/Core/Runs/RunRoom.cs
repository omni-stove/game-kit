using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class RunRoom
    {
        internal RunRoom(int id, int layer, int slot, string kind, int[] next)
        {
            Id = id;
            Layer = layer;
            Slot = slot;
            Kind = kind;
            Next = Array.AsReadOnly(next);
        }

        // 始まりの部屋を 0 として、層の順・層の中の並びの順に振る。
        public int Id { get; }

        public int Layer { get; }

        // 層の中の並び。道は並びの順を崩さないようにつなぐので、画面は Slot の順に並べれば道が交わらない。
        public int Slot { get; }

        public string Kind { get; }

        // 次の層の進める部屋の Id。並びの順。
        public IReadOnlyList<int> Next { get; }

        public bool LeadsTo(int roomId)
        {
            foreach (var next in Next)
            {
                if (next == roomId)
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            var next = new string[Next.Count];
            for (var i = 0; i < next.Length; i++)
            {
                next[i] = Next[i].ToString(CultureInfo.InvariantCulture);
            }

            return Id.ToString(CultureInfo.InvariantCulture) + ":" + Kind + "->[" + string.Join(",", next) + "]";
        }
    }
}
