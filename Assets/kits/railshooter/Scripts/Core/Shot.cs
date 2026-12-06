using System.Numerics;

namespace RailShooter.Core
{
    // 自機の弾。通常弾はまっすぐ飛び、追尾弾は毎歩 Target へ向きを変える。
    public sealed class Shot
    {
        internal Shot(ShotKind kind, Vector3 position, Vector3 velocity, float radius, int damage, float seconds, Target target)
        {
            Kind = kind;
            Position = position;
            Velocity = velocity;
            Radius = radius;
            Damage = damage;
            SecondsLeft = seconds;
            Target = target;
        }

        public ShotKind Kind { get; }

        public Vector3 Position { get; internal set; }

        public Vector3 Velocity { get; internal set; }

        public float Radius { get; }

        public int Damage { get; }

        public float SecondsLeft { get; internal set; }

        // 追尾弾の狙う敵。通常弾では null。狙った敵が先に倒れたら、その向きのまま飛び続ける。
        public Target Target { get; }

        // 追尾弾が属する放ちの組。通常弾では null。
        internal Volley Volley { get; set; }
    }
}
