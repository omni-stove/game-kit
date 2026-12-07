using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // 自機の弾。通常弾も追尾弾も core の Projectile で飛び、追尾弾は毎歩 Target へ向きを変える。
    public sealed class Shot
    {
        internal Shot(Projectile projectile, float radius, Target target = null)
        {
            Projectile = projectile ?? throw new ArgumentNullException(nameof(projectile));
            Radius = radius;
            Target = target;
        }

        public ShotKind Kind => Projectile.Kind;

        public Vector3 Position => Projectile.Position;

        public Vector3 Velocity => Projectile.Velocity;

        // Projectile の半径を返さないのは、core が断る 0 の半径を寄せる前の、データに書いた大きさで見せるため。
        public float Radius { get; }

        public int Damage => Projectile.Spec.Damage;

        public float SecondsLeft => Projectile.Spec.Lifetime - Projectile.Age;

        // 追尾弾の狙う敵。通常弾では null。狙った敵が先に倒れたら、その向きのまま飛び続ける。
        public Target Target { get; }

        public Projectile Projectile { get; }

        // 追尾弾が属する放ちの組。通常弾では null。
        internal Volley Volley { get; set; }
    }
}
