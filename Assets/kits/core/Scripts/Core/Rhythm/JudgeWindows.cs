using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 判定の段を狭い順に持ち、ずれた秒が入る最も狭い段を返す。幅の境目ちょうどはその段に入れる。
    public sealed class JudgeWindows
    {
        public const string DefaultPerfectId = "perfect";
        public const string DefaultGreatId = "great";
        public const string DefaultGoodId = "good";

        public const double DefaultPerfectMs = 40.0;
        public const double DefaultGreatMs = 80.0;
        public const double DefaultGoodMs = 120.0;

        // ミリ秒を秒に直した値と、叩いた時刻からノーツの時刻を引いた値は、同じ境目でも最後の桁がずれる。境目に置いた入力を外さないための幅。
        public const double BoundaryToleranceSeconds = 1e-9;

        private readonly JudgeTier[] _tiers;

        // 引数名は判定幅 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public JudgeWindows(IEnumerable<JudgeTier> tiers)
        {
            if (tiers == null)
            {
                throw new ArgumentNullException(nameof(tiers));
            }

            var list = new List<JudgeTier>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var tier in tiers)
            {
                if (tier == null)
                {
                    throw new ArgumentException("tiers must not contain null", nameof(tiers));
                }

                if (!ids.Add(tier.Id))
                {
                    throw new ArgumentException("tiers contains the id '" + tier.Id + "' twice", nameof(tiers));
                }

                // 広い段を先に書くと、その後ろの狭い段にはどの入力も入らない。
                if (list.Count > 0 && !(tier.WindowMs > list[list.Count - 1].WindowMs))
                {
                    throw new ArgumentException(
                        "tier '" + tier.Id + "' is " + JsonWriter.DoubleText(tier.WindowMs) + " ms, which is not wider than the "
                            + JsonWriter.DoubleText(list[list.Count - 1].WindowMs) + " ms of tier '" + list[list.Count - 1].Id + "' before it; write the tiers from the narrowest",
                        nameof(tiers));
                }

                list.Add(tier);
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("judge windows need at least one tier", nameof(tiers));
            }

            _tiers = list.ToArray();
            Tiers = Array.AsReadOnly(_tiers);
        }

        public static JudgeWindows Default { get; } = new JudgeWindows(new[]
        {
            new JudgeTier(DefaultPerfectId, DefaultPerfectMs),
            new JudgeTier(DefaultGreatId, DefaultGreatMs),
            new JudgeTier(DefaultGoodId, DefaultGoodMs),
        });

        public IReadOnlyList<JudgeTier> Tiers { get; }

        public double WidestSeconds => _tiers[_tiers.Length - 1].WindowSeconds;

        // offsetSeconds は叩いた時刻からノーツの時刻を引いた秒。
        public JudgeResult Judge(double offsetSeconds)
        {
            SpecGuard.Finite(offsetSeconds, nameof(offsetSeconds));
            var distance = Math.Abs(offsetSeconds);
            for (var i = 0; i < _tiers.Length; i++)
            {
                if (distance <= _tiers[i].WindowSeconds + BoundaryToleranceSeconds)
                {
                    return new JudgeResult(i, _tiers[i].Id, offsetSeconds);
                }
            }

            return JudgeResult.Miss(offsetSeconds);
        }

        public JudgeResult Judge(double hitSeconds, double noteSeconds)
        {
            SpecGuard.Finite(hitSeconds, nameof(hitSeconds));
            SpecGuard.Finite(noteSeconds, nameof(noteSeconds));
            return Judge(hitSeconds - noteSeconds);
        }

        // 一番広い段を過ぎてもまだ叩かれていないノーツは、もう当たらないので外れにしてよい。
        public bool HasPassed(double offsetSeconds)
        {
            SpecGuard.Finite(offsetSeconds, nameof(offsetSeconds));
            return offsetSeconds > WidestSeconds + BoundaryToleranceSeconds;
        }

        public JudgeTier Find(string id)
        {
            return SpecLists.FindById(_tiers, tier => tier.Id, id);
        }

        public int IndexOf(string id)
        {
            for (var i = 0; i < _tiers.Length; i++)
            {
                if (string.Equals(_tiers[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return JudgeResult.MissIndex;
        }

        public override string ToString()
        {
            var parts = new string[_tiers.Length];
            for (var i = 0; i < _tiers.Length; i++)
            {
                parts[i] = _tiers[i].Id + "=" + _tiers[i].WindowMs.ToString("0.###", CultureInfo.InvariantCulture) + "ms";
            }

            return string.Join(" ", parts);
        }
    }
}
