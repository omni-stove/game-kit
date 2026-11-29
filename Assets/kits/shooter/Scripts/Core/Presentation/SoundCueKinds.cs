using System;

namespace Shooter.Core
{
    // 敵の耳 (AwarenessSpec・StealthNoiseSpec) は種類ごとに調整するので SoundCueKind の enum のまま持ち、字幕へ渡すときだけ core の SoundCue が使う Id に変える。
    // Id は sound-cue-subtitles の JSON の kinds[].id と同じ値にする。
    public static class SoundCueKinds
    {
        public const string GunshotId = "gunshot";
        public const string FootstepId = "footstep";
        public const string ExplosionId = "explosion";
        public const string ReloadId = "reload";
        public const string ClatterId = "clatter";

        public static string Id(this SoundCueKind kind)
        {
            switch (kind)
            {
                case SoundCueKind.Gunshot:
                    return GunshotId;
                case SoundCueKind.Footstep:
                    return FootstepId;
                case SoundCueKind.Explosion:
                    return ExplosionId;
                case SoundCueKind.Reload:
                    return ReloadId;
                case SoundCueKind.Clatter:
                    return ClatterId;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "unknown sound cue kind");
            }
        }
    }
}
