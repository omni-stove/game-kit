using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // 敵の弾。core の Projectile でまっすぐ飛び (速さ 0 ならその場に置かれ)、秒数が尽きたら消える。
    public sealed class EnemyShot
    {
        internal EnemyShot(Projectile projectile, float radius)
        {
            Projectile = projectile ?? throw new ArgumentNullException(nameof(projectile));
            Radius = radius;
        }

        public Vector3 Position => Projectile.Position;

        public Vector3 Velocity => Projectile.Velocity;

        // Projectile の半径を返さないのは、core が断る 0 の半径を寄せる前の、データに書いた大きさで見せるため。
        public float Radius { get; }

        public int Damage => Projectile.Spec.Damage;

        public float SecondsLeft => Projectile.Spec.Lifetime - Projectile.Age;

        public Projectile Projectile { get; }
    }
}
