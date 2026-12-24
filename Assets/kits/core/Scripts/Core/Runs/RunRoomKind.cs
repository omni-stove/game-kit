using System;

namespace GameKit.Core
{
    // 部屋の種類の中身 (敵・店・休みなど) はゲームが Id から決めるので、出し方だけを持つ。
    public sealed class RunRoomKind
    {
        public const double DefaultWeight = 1.0;
        public const int DefaultMinLayer = 0;
        public const int DefaultMaxLayer = int.MaxValue;

        public RunRoomKind(string id, double weight = DefaultWeight, int minLayer = DefaultMinLayer, int maxLayer = DefaultMaxLayer, string unlock = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (!(weight >= 0.0) || double.IsInfinity(weight))
            {
                throw new ArgumentOutOfRangeException(nameof(weight), weight, "weight must be a finite non-negative number");
            }

            Weight = weight;
            MinLayer = SpecGuard.NonNegative(minLayer, nameof(minLayer));
            if (maxLayer < minLayer)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLayer), maxLayer, "maxLayer must not be less than minLayer " + minLayer);
            }

            MaxLayer = maxLayer;
            Unlock = SpecGuard.ReferenceId(unlock);
        }

        public string Id { get; }

        // 0 なら出さない。
        public double Weight { get; }

        // 始まりの部屋の層を 0 として数え、両端を含む。
        public int MinLayer { get; }

        public int MaxLayer { get; }

        // 空なら解放を待たずに出せる。
        public string Unlock { get; }

        public bool CoversLayer(int layer)
        {
            return layer >= MinLayer && layer <= MaxLayer;
        }

        public bool IsOpen(RunUnlockSet unlocked)
        {
            return Unlock.Length == 0 || (unlocked != null && unlocked.Contains(Unlock));
        }
    }
}
