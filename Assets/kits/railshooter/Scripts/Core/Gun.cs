using GameKit.Core;

namespace RailShooter.Core
{
    // 敵とボスの部位の撃ち方。Interval 秒ごとに、自機のいる所へ向けて 1 発撃つ。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Gun
    {
        public const float DefaultInterval = 2f;
        public const float DefaultSpeed = 40f;
        public const int DefaultDamage = 1;
        public const float DefaultRadius = 0.4f;
        public const float DefaultSeconds = 3f;

        public Gun(
            float interval = DefaultInterval,
            float speed = DefaultSpeed,
            int damage = DefaultDamage,
            float radius = DefaultRadius,
            float seconds = DefaultSeconds)
        {
            Interval = SpecGuard.PositiveFinite(interval, nameof(interval));
            Speed = SpecGuard.PositiveFinite(speed, nameof(speed));
            Damage = SpecGuard.AtLeast(damage, 1, nameof(damage));
            Radius = SpecGuard.NonNegativeFinite(radius, nameof(radius));
            Seconds = SpecGuard.PositiveFinite(seconds, nameof(seconds));
        }

        public float Interval { get; }

        public float Speed { get; }

        public int Damage { get; }

        public float Radius { get; }

        public float Seconds { get; }
    }
}
