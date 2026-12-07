using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // 乗り物に耐久の受け手 (IVehicleHull) の部品が無いときに Vehicle が持つ体力。当たり判定を持たないので、減らすのはゲームが TakeDamage で行う。
    public sealed class VehicleHealthHull : IVehicleHull
    {
        private Health _health = new Health(VehicleSpec.DefaultMaxHealth);

        public event Action<int> Damaged;

        public event Action Depleted;

        public event Action Restored;

        public int Health => _health.Current;

        public int MaxHealth => _health.Max;

        public bool IsDestroyed => _health.IsDead;

        public void Bind(Vehicle vehicle, string id, int maxHealth)
        {
            _health = new Health(Math.Max(1, maxHealth));
        }

        public void Unbind(Vehicle vehicle)
        {
        }

        public void Configure(VehicleSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            _health = new Health(spec.MaxHealth);
            Restored?.Invoke();
        }

        public int TakeDamage(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            var before = _health.Current;
            _health.TakeDamage(amount);
            var taken = before - _health.Current;
            if (taken <= 0)
            {
                return 0;
            }

            Damaged?.Invoke(taken);
            if (_health.IsDead)
            {
                Depleted?.Invoke();
            }

            return taken;
        }

        public void TakeBurnDamage(int amount)
        {
            TakeDamage(amount);
        }

        public void ClearParts()
        {
        }

        // 当たり判定を持たないので、部位の倍率は使わない。
        public void BindPart(VehiclePart part, float damageMultiplier)
        {
        }

        public void OnDestroyed()
        {
        }
    }
}
