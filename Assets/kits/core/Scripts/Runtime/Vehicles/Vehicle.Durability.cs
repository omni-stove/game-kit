using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed partial class Vehicle
    {
        private IVehicleHull _hull;
        private VehicleDurability _durability;
        private bool _destroyed;
        private bool _burnTicking;

        public event Action<Vehicle, VehicleDamageStage> DamageStageChanged;

        // DamageStageChanged に部位を足さず別にするのは、爆発や燃焼のように部位を通らないダメージでは段階だけが動くため。
        public event Action<Vehicle, VehiclePart, int> PartDamaged;

        // 体力が尽きて乗っている人を降ろし終えたとき。
        public event Action<Vehicle> Destroyed;

        public IVehicleHull Hull
        {
            get
            {
                EnsureInitialized();
                return _hull;
            }
        }

        public VehicleDamageStage DamageStage => _destroyed ? VehicleDamageStage.Destroyed : Durability.Stage;

        public bool IsDestroyed => _destroyed;

        // 体力を持つ受け手と段階を決める VehicleDurability を分けたので、乗り物を作った直後の値は定義か Inspector から取る。
        private VehicleDurability Durability
        {
            get
            {
                EnsureInitialized();
                return _durability ??= new VehicleDurability(_seats.Length > 0 ? Spec.Durability : VehicleDurabilitySpec.Default);
            }
        }

        public int TickDurability(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be a non-negative finite number");
            }

            EnsureInitialized();
            if (_destroyed || _durability == null || _hull == null || _hull.IsDestroyed)
            {
                return 0;
            }

            var damage = _durability.TickBurn(deltaSeconds);
            if (damage <= 0)
            {
                return 0;
            }

            _burnTicking = true;
            try
            {
                _hull.TakeBurnDamage(damage);
            }
            finally
            {
                _burnTicking = false;
            }

            return damage;
        }

        // 受け手は自分の部位に当たったときにこれを呼ぶ。壊れた後の当たりは知らせない。
        public void ReportPartDamage(VehiclePart part, int damage)
        {
            if (_destroyed || part == null)
            {
                return;
            }

            PartDamaged?.Invoke(this, part, damage);
        }

        private void BindHull()
        {
            // GetComponent の戻りに ?? を使うと、エディタで見つからなかったときの偽の null を受け手と取り違えるので TryGetComponent で見る。
            _hull = TryGetComponent<IVehicleHull>(out var hull) ? hull : new VehicleHealthHull();
            _hull.Bind(this, _definition != null ? _definition.Id : _vehicleId, Mathf.Max(1, _maxHealth));
            _hull.Damaged += OnHullDamaged;
            _hull.Depleted += OnHullDepleted;
            _hull.Restored += OnHullRestored;
        }

        private void UnbindHull()
        {
            if (_hull == null)
            {
                return;
            }

            _hull.Damaged -= OnHullDamaged;
            _hull.Depleted -= OnHullDepleted;
            _hull.Restored -= OnHullRestored;
            _hull.ClearParts();
            _hull.Unbind(this);
        }

        private void ConfigureDurability(VehicleSpec spec)
        {
            if (_durability == null)
            {
                _durability = new VehicleDurability(spec.Durability);
            }
            else
            {
                _durability.Configure(spec.Durability);
            }

            ApplyParts(spec);
        }

        // 設定し直すたびに部位を集め直すので、前に結んだ部位を外してから結び直し、1 発で 2 度知らせないようにする。
        private void ApplyParts(VehicleSpec spec)
        {
            _hull.ClearParts();
            foreach (var part in GetComponentsInChildren<VehiclePart>(true))
            {
                // 入れ子の乗り物 (荷台に載せた別の乗り物など) の部位は、その乗り物の値で決まる。
                if (part.GetComponentInParent<Vehicle>(true) != this)
                {
                    continue;
                }

                var partSpec = string.IsNullOrEmpty(part.PartId) ? null : spec.FindPart(part.PartId);
                if (partSpec == null)
                {
                    Debug.LogWarning(VehicleLog.UnknownPart(name, part.PartId), part);
                    _hull.BindPart(part, 1f);
                    continue;
                }

                _hull.BindPart(part, partSpec.DamageMultiplier);
            }
        }

        private void OnHullDamaged(int amount)
        {
            if (_destroyed)
            {
                return;
            }

            if (!_burnTicking)
            {
                Debug.Log(VehicleLog.Damaged(name, amount, _hull.Health, _hull.MaxHealth), this);
            }

            ObserveHealth();
        }

        private void OnHullRestored()
        {
            if (!_destroyed)
            {
                ObserveHealth();
            }
        }

        private void ObserveHealth()
        {
            if (_hull.IsDestroyed || !Durability.Observe(_hull.Health, _hull.MaxHealth))
            {
                return;
            }

            Debug.Log(VehicleLog.Stage(name, _durability.Stage, _hull.Health, _hull.MaxHealth), this);
            DamageStageChanged?.Invoke(this, _durability.Stage);
        }

        private void OnHullDepleted()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;
            Durability.MarkDestroyed();

            // 乗っている人を降ろす前に受け手へ渡すのは、壊れたときの爆発を中にいる人にも届かせるため。
            _hull.OnDestroyed();
            DamageStageChanged?.Invoke(this, VehicleDamageStage.Destroyed);
            Wreck();
            Destroyed?.Invoke(this);
        }
    }
}
