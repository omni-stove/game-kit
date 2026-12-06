using GameKit.Core;

namespace Shmup.Core
{
    // 敵の体力の 1 段。段の体力を削り切るか seconds が過ぎると次の段へ移る。seconds が 0 なら時間で移らない。
    // 弾幕は撃ち終えたら rest 秒おいて頭から撃ち直す。patternId が空なら撃たない。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class PhaseSpec
    {
        public const int DefaultHealth = 1;
        public const float DefaultSeconds = 0f;
        public const float DefaultRest = 1f;

        public PhaseSpec(int health = DefaultHealth, string patternId = null, float seconds = DefaultSeconds, float rest = DefaultRest)
        {
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            PatternId = SpecGuard.ReferenceId(patternId);
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            Rest = SpecGuard.NonNegativeFinite(rest, nameof(rest));
        }

        public int Health { get; }

        public string PatternId { get; }

        public float Seconds { get; }

        public float Rest { get; }

        public bool HasTimeLimit => Seconds > 0f;
    }
}
