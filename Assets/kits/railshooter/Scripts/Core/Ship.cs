using System;
using System.Numerics;

namespace RailShooter.Core
{
    // 自機と照準の、道筋の向きに対する横と縦の位置。自機は決まった矩形の中を動き、照準は自機からのずれを持って一緒に動く。
    public sealed class Ship
    {
        private readonly Spec _spec;

        public Ship(Spec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Health = spec.Health;
        }

        public Vector2 Offset { get; private set; }

        // 照準の自機からのずれ。移動の入力では変わらないので、照準は自機と一緒に動く。
        public Vector2 AimShift { get; private set; }

        public Vector2 AimOffset => Offset + AimShift;

        public int Health { get; private set; }

        public bool IsDown => Health <= 0;

        public void Move(Vector2 move, Vector2 aim, float seconds)
        {
            var offset = Offset + (move * _spec.MoveSpeed * seconds);
            Offset = new Vector2(
                Math.Min(Math.Max(offset.X, -_spec.AreaHalfWidth), _spec.AreaHalfWidth),
                Math.Min(Math.Max(offset.Y, -_spec.AreaHalfHeight), _spec.AreaHalfHeight));

            ShiftAim(aim * seconds);
        }

        // 照準を動いた量だけずらす。量は「入力の値 × 秒」と同じ単位で、速さと違い長さ 1 に切られない。マウスの動いた量をそのまま渡すための口。
        public void ShiftAim(Vector2 amount)
        {
            var shift = AimShift + (amount * _spec.AimSpeed);
            AimShift = new Vector2(
                Math.Min(Math.Max(shift.X, -_spec.AimHalfWidth), _spec.AimHalfWidth),
                Math.Min(Math.Max(shift.Y, -_spec.AimHalfHeight), _spec.AimHalfHeight));
        }

        public Vector3 WorldPosition(RailPose pose)
        {
            return pose.ToWorld(Offset, 0f);
        }

        public Vector3 AimPosition(RailPose pose)
        {
            return pose.ToWorld(AimOffset, _spec.AimDistance);
        }

        // 減らした後の体力を返す。0 より下にはしない。
        public int Damage(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            Health = Math.Max(0, Health - amount);
            return Health;
        }

        // 戻した量を返す。始めの体力より上にはしない。
        public int Heal(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            var before = Health;
            Health = Math.Min(_spec.Health, Health + amount);
            return Health - before;
        }
    }
}
