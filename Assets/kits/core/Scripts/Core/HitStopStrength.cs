using System;

namespace GameKit.Core
{
    public sealed class HitStopStrength
    {
        public HitStopStrength(string id, float seconds, float scale)
        {
            Id = SpecLists.Id(id, nameof(id));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));

            // TimeScaleArbitration.Validate と同じ幅にそろえ、当たってから断るのではなく読み込みで断る。
            if (!(scale > 0f) || scale > TimeScaleArbitration.NormalScale)
            {
                throw new ArgumentOutOfRangeException(nameof(scale), scale, nameof(scale) + " must be greater than 0 and at most 1");
            }

            Scale = scale;
        }

        public string Id { get; }

        // 実時間の秒数 (TimeScaleArbitration が実時間で数えるため)。
        public float Seconds { get; }

        public float Scale { get; }
    }
}
