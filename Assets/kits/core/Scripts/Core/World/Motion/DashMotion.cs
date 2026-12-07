using System;
using System.Numerics;

namespace GameKit.World
{
    // 動いた分を返すだけで体を動かさないのは、壁との当たりや落下を足す動かし方がゲームごとに違うため。
    public sealed class DashMotion
    {
        // 水平で長さ 1。走っていない間は 0。
        public Vector3 Direction { get; private set; }

        public float Speed { get; private set; }

        public float RemainingSeconds { get; private set; }

        public bool IsActive => RemainingSeconds > 0f;

        // 向きが水平に決まらないか、速さか秒が使えない値なら走らずに false を返す。データから来た値をそのまま渡せるようにするため。
        public bool Begin(Vector3 direction, float speed, float seconds)
        {
            if (!WorldGeometry.TryHorizontalDirection(direction, out var flat)
                || !(speed >= 0f) || !WorldGeometry.IsFinite(speed)
                || !(seconds > 0f) || !WorldGeometry.IsFinite(seconds))
            {
                return false;
            }

            Direction = flat;
            Speed = speed;
            RemainingSeconds = seconds;
            return true;
        }

        public void Stop()
        {
            Direction = Vector3.Zero;
            Speed = 0f;
            RemainingSeconds = 0f;
        }

        // 残りより長い刻みでも残りの秒の分だけ進めるので、刻みの長さで走る距離が変わらない。
        public Vector3 Advance(float deltaSeconds)
        {
            WorldGeometry.RequireNonNegative(deltaSeconds, nameof(deltaSeconds));
            if (!IsActive)
            {
                return Vector3.Zero;
            }

            var seconds = Math.Min(deltaSeconds, RemainingSeconds);
            var moved = Direction * (Speed * seconds);
            RemainingSeconds -= seconds;
            if (RemainingSeconds <= 0f)
            {
                Stop();
            }

            return moved;
        }
    }
}
