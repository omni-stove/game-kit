using System;

namespace GameKit.Core
{
    // 倒した向きを縦か横の 1 歩に寄せ、倒した瞬間に 1 歩、倒し続けると遅れの後に間隔ごとに 1 歩を返す。
    // 機器を読まずに傾きと経過秒だけを受けるのは、キーボードとパッドとテストのどれからでも同じ速さで進めるため。
    public sealed class HeldRepeat
    {
        public const float DefaultDelaySeconds = 0.35f;
        public const float DefaultIntervalSeconds = 0.08f;

        private float _untilNext;

        public HeldRepeat(float delaySeconds = DefaultDelaySeconds, float intervalSeconds = DefaultIntervalSeconds)
        {
            DelaySeconds = SpecGuard.NonNegativeFinite(delaySeconds, nameof(delaySeconds));
            IntervalSeconds = SpecGuard.PositiveFinite(intervalSeconds, nameof(intervalSeconds));
        }

        public float DelaySeconds { get; }

        public float IntervalSeconds { get; }

        public int StepX { get; private set; }

        public int StepY { get; private set; }

        public bool IsHeld => StepX != 0 || StepY != 0;

        public bool Step(float tiltX, float tiltY, float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            Snap(tiltX, tiltY, out var x, out var y);
            if (x == 0 && y == 0)
            {
                Reset();
                return false;
            }

            if (x != StepX || y != StepY)
            {
                StepX = x;
                StepY = y;
                _untilNext = DelaySeconds;
                return true;
            }

            _untilNext -= deltaSeconds;
            if (_untilNext > 0f)
            {
                return false;
            }

            _untilNext += IntervalSeconds;

            // 長いフレームで間隔を何回も越えても 1 歩だけ進め、越えた分は捨てる。持ち越すと続くフレームで溜まった分が毎フレーム出て、飛んで見えるため。
            if (_untilNext <= 0f)
            {
                _untilNext = IntervalSeconds;
            }

            return true;
        }

        public void Reset()
        {
            StepX = 0;
            StepY = 0;
            _untilNext = 0f;
        }

        // 斜めを斜めのまま通さないのは、マス目や並んだ項目の上で斜めの 1 歩は縦と横の 2 歩になり、動ける範囲の見え方と合わなくなるため。
        // 同じ強さなら横に寄せる。キーの 2DVector は斜めを両軸同じ値にするので、どちらかに決めないと向きが定まらない。
        // 小さな傾きを断る閾値を持たないのは、パッドのスティックには Input System の stickDeadzone が既に掛かっているため。
        public static void Snap(float tiltX, float tiltY, out int x, out int y)
        {
            x = 0;
            y = 0;
            if (float.IsNaN(tiltX) || float.IsNaN(tiltY))
            {
                return;
            }

            var ax = Math.Abs(tiltX);
            var ay = Math.Abs(tiltY);
            if (ax == 0f && ay == 0f)
            {
                return;
            }

            if (ax >= ay)
            {
                x = tiltX > 0f ? 1 : -1;
            }
            else
            {
                y = tiltY > 0f ? 1 : -1;
            }
        }
    }
}
