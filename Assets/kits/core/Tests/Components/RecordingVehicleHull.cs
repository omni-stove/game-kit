using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    // ジャンルの体力の部品の代わりに、乗り物から渡されたものを書き留め、体力の知らせをテストから出す。
    public sealed class RecordingVehicleHull : MonoBehaviour, IVehicleHull
    {
        public event Action<int> Damaged;

        public event Action Depleted;

        public event Action Restored;

        public int Health { get; set; }

        public int MaxHealth { get; set; }

        public bool IsDestroyed => Health <= 0;

        public Vehicle BoundVehicle { get; private set; }

        public string BoundId { get; private set; }

        public int BoundMaxHealth { get; private set; }

        public int UnbindCount { get; private set; }

        public VehicleSpec ConfiguredSpec { get; private set; }

        public List<(VehiclePart Part, float Multiplier)> Parts { get; } = new List<(VehiclePart Part, float Multiplier)>();

        public int ClearPartsCount { get; private set; }

        public List<int> BurnDamage { get; } = new List<int>();

        public int DestroyedCount { get; private set; }

        public void Bind(Vehicle vehicle, string id, int maxHealth)
        {
            BoundVehicle = vehicle;
            BoundId = id;
            BoundMaxHealth = maxHealth;
            MaxHealth = maxHealth;
            Health = maxHealth;
        }

        public void Unbind(Vehicle vehicle)
        {
            UnbindCount++;
        }

        public void Configure(VehicleSpec spec)
        {
            ConfiguredSpec = spec;
            MaxHealth = spec.MaxHealth;
            Health = spec.MaxHealth;
            Restored?.Invoke();
        }

        public void TakeBurnDamage(int amount)
        {
            BurnDamage.Add(amount);
        }

        public void ClearParts()
        {
            ClearPartsCount++;
            Parts.Clear();
        }

        public void BindPart(VehiclePart part, float damageMultiplier)
        {
            Parts.Add((part, damageMultiplier));
        }

        public void OnDestroyed()
        {
            DestroyedCount++;
        }

        public void Hit(int amount)
        {
            Health = Math.Max(0, Health - amount);
            Damaged?.Invoke(amount);
            if (Health == 0)
            {
                Depleted?.Invoke();
            }
        }
    }
}
