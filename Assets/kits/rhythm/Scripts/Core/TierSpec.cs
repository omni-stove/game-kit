using GameKit.Core;

namespace Rhythm.Core
{
    // 判定の 1 段と、その段で入る得点とゲージの増減。id は表示文の鍵にもなる文字列。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class TierSpec
    {
        public TierSpec(string id, double windowMs, int score, float gauge)
        {
            Tier = new JudgeTier(id, windowMs);
            Score = SpecGuard.NonNegative(score, nameof(score));
            Gauge = SpecGuard.Finite(gauge, nameof(gauge));
        }

        public JudgeTier Tier { get; }

        public string Id => Tier.Id;

        public double WindowMs => Tier.WindowMs;

        public int Score { get; }

        // 負なら減らす。遅い段でゲージを削る遊び方を選べるよう、符号は決めない。
        public float Gauge { get; }
    }
}
