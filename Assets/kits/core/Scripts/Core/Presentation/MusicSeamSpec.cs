using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // 小節は TempoMap と同じく、拍 0 を含む小節を 0 と数える。
    public sealed class MusicSeamSpec
    {
        public const int DefaultEveryBars = 4;

        public const int MaxEveryBars = 256;

        private readonly int[] _bars;

        public MusicSeamSpec(TempoMap tempo, int everyBars = DefaultEveryBars, IEnumerable<int> bars = null)
        {
            Tempo = tempo ?? throw new ArgumentNullException(nameof(tempo));
            if (everyBars < 1 || everyBars > MaxEveryBars)
            {
                throw new ArgumentOutOfRangeException(nameof(everyBars), everyBars, "everyBars must be between 1 and " + MaxEveryBars);
            }

            EveryBars = everyBars;
            var list = new List<int>();
            if (bars != null)
            {
                foreach (var bar in bars)
                {
                    list.Add(SpecGuard.NonNegative(bar, nameof(bars)));
                }
            }

            list.Sort();
            _bars = list.ToArray();
            Bars = Array.AsReadOnly(_bars);
        }

        public TempoMap Tempo { get; }

        public int EveryBars { get; }

        public IReadOnlyList<int> Bars { get; }

        public bool TryWait(double positionSeconds, double lengthSeconds, bool loops, double leadSeconds, out double waitSeconds)
        {
            SpecGuard.Finite(positionSeconds, nameof(positionSeconds));
            if (!(SpecGuard.IsFinite(lengthSeconds) && lengthSeconds > 0.0))
            {
                throw new ArgumentOutOfRangeException(nameof(lengthSeconds), lengthSeconds, "lengthSeconds must be a finite number of seconds greater than 0");
            }

            if (!(SpecGuard.IsFinite(leadSeconds) && leadSeconds >= 0.0))
            {
                throw new ArgumentOutOfRangeException(nameof(leadSeconds), leadSeconds, "leadSeconds must be a finite number of seconds, 0 or more");
            }

            waitSeconds = 0.0;
            var earliest = Math.Max(0.0, positionSeconds + leadSeconds);
            var passStart = 0.0;
            if (earliest > lengthSeconds)
            {
                if (!loops)
                {
                    return false;
                }

                passStart = Math.Floor(earliest / lengthSeconds) * lengthSeconds;
            }

            // 曲の終わりはくり返しの継ぎ目か曲の締めなので、小節の指定が無くても切れ目とみなす。
            var seam = Math.Min(NextBarSeconds(earliest - passStart), lengthSeconds);
            waitSeconds = passStart + seam - positionSeconds;
            return true;
        }

        private double NextBarSeconds(double seconds)
        {
            if (_bars.Length > 0)
            {
                foreach (var bar in _bars)
                {
                    var at = SecondsOfBar(bar);
                    if (at >= seconds)
                    {
                        return at;
                    }
                }

                return double.PositiveInfinity;
            }

            var next = (int)Math.Floor(Tempo.BarAt(Tempo.BeatAt(seconds)) / (double)EveryBars) * EveryBars;
            while (SecondsOfBar(next) < seconds)
            {
                next += EveryBars;
            }

            return SecondsOfBar(next);
        }

        private double SecondsOfBar(int bar)
        {
            return Tempo.SecondsAt(Tempo.BarStartBeat(bar));
        }
    }
}
