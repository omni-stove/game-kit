using System;
using System.Numerics;
using GameKit.Core;

namespace RailShooter.Core
{
    // 自機の弾。通常弾はまっすぐ飛び、追尾弾は core の Projectile で毎歩 Target へ向きを変える。
    public sealed class Shot
    {
        private Vector3 _position;
        private Vector3 _velocity;
        private float _secondsLeft;

        internal Shot(Vector3 position, Vector3 velocity, float radius, int damage, float seconds)
        {
            Kind = ShotKind.Normal;
            _position = position;
            _velocity = velocity;
            Radius = radius;
            Damage = damage;
            _secondsLeft = seconds;
        }

        internal Shot(ShotPatternSpec pattern, Vector3 position, Vector3 direction, Target target)
        {
            Kind = ShotKind.Homing;
            Projectile = new Projectile(pattern ?? throw new ArgumentNullException(nameof(pattern)), 0, position, direction);
            Radius = pattern.Radius;
            Damage = pattern.Damage;
            Target = target ?? throw new ArgumentNullException(nameof(target));
        }

        public ShotKind Kind { get; }

        public Vector3 Position
        {
            get => Projectile?.Position ?? _position;
            internal set => _position = value;
        }

        public Vector3 Velocity
        {
            get => Projectile?.Velocity ?? _velocity;
            internal set => _velocity = value;
        }

        public float Radius { get; }

        public int Damage { get; }

        public float SecondsLeft
        {
            get => Projectile != null ? Projectile.Spec.Lifetime - Projectile.Age : _secondsLeft;
            internal set => _secondsLeft = value;
        }

        // 追尾弾の狙う敵。通常弾では null。狙った敵が先に倒れたら、その向きのまま飛び続ける。
        public Target Target { get; }

        // 追尾弾を飛ばす core の弾。通常弾では null。
        public Projectile Projectile { get; }

        // 追尾弾が属する放ちの組。通常弾では null。
        internal Volley Volley { get; set; }
    }
}
