using System;

namespace RailShooter.Core
{
    // 道筋の上を区間ごとの速さで自動で進む。1 歩が区間の境目をまたぐときは、残りの時間を次の区間の速さで進む。
    public sealed class RailRunner
    {
        public RailRunner(RailPath path)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
        }

        public RailPath Path { get; }

        public float Distance { get; private set; }

        public float Seconds { get; private set; }

        public bool IsFinished => Distance >= Path.Length;

        public RailPose Pose => Path.PoseAt(Distance);

        public float Speed => Path.SpeedAt(Distance);

        // scale は区間の速さに掛ける倍率 (加速・減速)。進んだ道のりを返す。
        public float Advance(float seconds, float scale = 1f)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must be a non-negative finite number");
            }

            if (!(scale > 0f) || float.IsInfinity(scale))
            {
                throw new ArgumentOutOfRangeException(nameof(scale), scale, "scale must be positive and finite");
            }

            var start = Distance;
            var left = seconds;
            while (left > 0f && !IsFinished)
            {
                var segment = Path.SegmentAt(Distance);
                var end = Path.SegmentEnd(segment);
                var speed = Path.Speeds[segment] * scale;
                var toEnd = (end - Distance) / speed;
                if (left < toEnd)
                {
                    Distance += speed * left;
                    Seconds += left;
                    left = 0f;
                }
                else
                {
                    Distance = end;
                    Seconds += toEnd;
                    left -= toEnd;
                }
            }

            return Distance - start;
        }
    }
}
