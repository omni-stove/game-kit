using System.Numerics;

namespace RailShooter.Core
{
    // 敵の弾。まっすぐ飛び、秒数が尽きたら消える。
    public sealed class EnemyShot
    {
        internal EnemyShot(Vector3 position, Vector3 velocity, float radius, int damage, float seconds)
        {
            Position = position;
            Velocity = velocity;
            Radius = radius;
            Damage = damage;
            SecondsLeft = seconds;
        }

        public Vector3 Position { get; internal set; }

        public Vector3 Velocity { get; }

        public float Radius { get; }

        public int Damage { get; }

        public float SecondsLeft { get; internal set; }
    }
}
