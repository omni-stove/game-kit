using GameKit.Core;

namespace Shooter.Core
{
    public static class AwarenessHearing
    {
        // 爆発やリロードの音で上げないのは、爆発は当たれば撃たれたのと同じく交戦になり、リロードは銃声の後にしか鳴らないため。
        public static float HearingGain(this AwarenessSpec spec, string kind)
        {
            if (spec == null)
            {
                throw new System.ArgumentNullException(nameof(spec));
            }

            if (SoundCueKinds.Is(kind, SoundCueKinds.Gunshot))
            {
                return spec.GunshotGain;
            }

            if (SoundCueKinds.Is(kind, SoundCueKinds.Footstep))
            {
                return spec.FootstepGain;
            }

            return 0f;
        }
    }
}
