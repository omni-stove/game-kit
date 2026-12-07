using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // core の乗り物 (Vehicle) に撃ち合いを足す部品。耐久を Damageable と Hitbox で受け、座席の武器 (VehicleWeaponMount) を座席の入力へ結び、
    // 壊れたときに爆発させる。乗り物ごとに置かずに済むよう、VehicleCombatInstaller が乗り物の初めて使われたときに足す。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Vehicle))]
    public sealed class VehicleCombat : MonoBehaviour, IVehicleHull
    {
        public const string LogTag = VehicleLog.Tag;

        public const string ExplosionWeaponId = VehicleCombatSpec.ExplosionWeaponId;

        private readonly List<Collider> _blastColliders = new List<Collider>();
        private readonly Dictionary<Hitbox, VehiclePart> _partHitboxes = new Dictionary<Hitbox, VehiclePart>();

        private Vehicle _vehicle;
        private Vehicle _bound;
        private Damageable _damageable;
        private VehicleWeaponMount[] _mounts = Array.Empty<VehicleWeaponMount>();
        private bool _mountsCollected;
        private VehicleCombatSpec _combat;
        private VehicleDefinition _explosionSource;
        private ShotAttribution? _lastAttribution;
        private GrenadeExplosion _blast;
        private bool _exploded;
        private bool _namesDamageable;
        private bool _deferWeaponsChanged;
        private bool _weaponsChangedPending;

        public event Action<int> Damaged;

        public event Action Depleted;

        public event Action Restored;

        public event Action<Vehicle, GrenadeExplosion> Exploded;

        public event Action<VehicleCombat> WeaponsChanged;

        public Vehicle Vehicle => _vehicle != null ? _vehicle : (_vehicle = GetComponent<Vehicle>());

        public Damageable Damageable
        {
            get
            {
                Vehicle.EnsureInitialized();
                return _damageable;
            }
        }

        public bool HasExploded => _exploded;

        public string Problem { get; private set; }

        public IReadOnlyList<VehicleWeaponMount> WeaponMounts
        {
            get
            {
                EnsureMounts();
                return _mounts;
            }
        }

        // 乗り物の値 (Vehicle.Spec) が替わったら座席の武器と爆発を添え直す。Vehicle.Configure(VehicleSpec) で武器と爆発を消さないため。
        public VehicleCombatSpec Spec
        {
            get
            {
                var vehicle = Vehicle;
                var spec = vehicle.Spec;
                EnsureMounts();
                if (_combat != null && ReferenceEquals(_combat.Vehicle, spec) && HoldsMountSpecs(_combat))
                {
                    return _combat;
                }

                var definition = vehicle.Definition;
                var explosion = _combat != null && ReferenceEquals(_explosionSource, definition)
                    ? _combat.WreckExplosion
                    : DefinitionExplosion(definition);
                _explosionSource = definition;
                _combat = new VehicleCombatSpec(spec, WeaponSpecs(), explosion);
                return _combat;
            }
        }

        int IVehicleHull.Health => _damageable != null ? _damageable.Health.Current : 0;

        int IVehicleHull.MaxHealth => _damageable != null ? _damageable.Health.Max : 0;

        bool IVehicleHull.IsDestroyed => _damageable != null && _damageable.IsDead;

        public static VehicleCombat Of(Vehicle vehicle)
        {
            if (vehicle == null)
            {
                throw new ArgumentNullException(nameof(vehicle));
            }

            vehicle.EnsureInitialized();
            var combat = vehicle.GetComponent<VehicleCombat>();
            return combat != null ? combat : VehicleCombatInstaller.Add(vehicle);
        }

        private void Awake()
        {
            TryValidate();
        }

        // 乗るときまで Spec を組むのを待たないのは、座席に着いた後で取り付け口の値の誤りが例外になり、半分乗った状態が残るため。
        // 誤りがあれば乗り物ごと止め、乗り込む先として見つからないようにする。
        public bool TryValidate()
        {
            Problem = FindProblem(out var context);
            if (Problem == null)
            {
                return true;
            }

            Debug.LogError($"{LogTag} {Problem}", context);
            Vehicle.enabled = false;
            return false;
        }

        public void Configure(VehicleCombatSpec combat)
        {
            if (combat == null)
            {
                throw new ArgumentNullException(nameof(combat));
            }

            var vehicle = Vehicle;
            vehicle.RequireSeatCount(combat.Vehicle, nameof(combat));
            RequireWeaponCount(combat);
            for (var i = 0; i < _mounts.Length; i++)
            {
                if (!_mounts[i].HasWeapon || !string.Equals(_mounts[i].WeaponSpec.Id, combat.Weapons[i].WeaponId, StringComparison.Ordinal))
                {
                    throw new ArgumentException(
                        $"weapon {i} of '{vehicle.name}' is not '{combat.Weapons[i].WeaponId}'; pass a WeaponCatalog to change the weapon", nameof(combat));
                }
            }

            for (var i = 0; i < _mounts.Length; i++)
            {
                _mounts[i].ApplySpec(combat.Weapons[i]);
            }

            Apply(combat);
        }

        // 武器の Id を変える設定は、その武器の値が要るので catalog から引く。
        public void Configure(VehicleCombatSpec combat, WeaponCatalog weapons)
        {
            if (combat == null)
            {
                throw new ArgumentNullException(nameof(combat));
            }

            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            Vehicle.RequireSeatCount(combat.Vehicle, nameof(combat));
            RequireWeaponCount(combat);
            var resolved = new WeaponSpec[_mounts.Length];
            for (var i = 0; i < resolved.Length; i++)
            {
                if (!weapons.TryGet(combat.Weapons[i].WeaponId, out resolved[i]))
                {
                    throw new ArgumentException($"weapon id '{combat.Weapons[i].WeaponId}' is not in the catalog", nameof(weapons));
                }
            }

            // 武器を 1 つずつ替える途中で知らせないのは、受け手が座席の数と武器の座席の合わない途中の値を読んで例外にならないようにするため。
            _weaponsChangedPending = false;
            _deferWeaponsChanged = true;
            try
            {
                for (var i = 0; i < _mounts.Length; i++)
                {
                    _mounts[i].ApplySpec(combat.Weapons[i], resolved[i]);
                }

                Apply(combat);
            }
            finally
            {
                _deferWeaponsChanged = false;
            }

            if (_weaponsChangedPending)
            {
                _weaponsChangedPending = false;
                WeaponsChanged?.Invoke(this);
            }
        }

        public IReadOnlyList<VehicleWeaponMount> WeaponMountsOf(int seatIndex)
        {
            var seats = Vehicle.Seats;
            if (seatIndex < 0 || seatIndex >= seats.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(seatIndex), seatIndex, $"'{Vehicle.name}' has {seats.Count} seats");
            }

            var result = new List<VehicleWeaponMount>();
            foreach (var index in Spec.WeaponsOfSeat(seatIndex))
            {
                result.Add(_mounts[index]);
            }

            return result;
        }

        public VehicleSeatFiring FiringOf(VehicleSeat seat)
        {
            if (seat == null)
            {
                throw new ArgumentNullException(nameof(seat));
            }

            if (seat.Vehicle != Vehicle)
            {
                throw new ArgumentException($"seat '{seat.name}' is not on '{Vehicle.name}'", nameof(seat));
            }

            return Spec.FiringOf(seat.Index);
        }

        void IVehicleHull.Bind(Vehicle vehicle, string id, int maxHealth)
        {
            if (vehicle == null)
            {
                throw new ArgumentNullException(nameof(vehicle));
            }

            if (ReferenceEquals(_bound, vehicle))
            {
                return;
            }

            _vehicle = vehicle;
            _bound = vehicle;
            _damageable = GetComponent<Damageable>();
            if (_damageable == null)
            {
                _damageable = gameObject.AddComponent<Damageable>();
                _damageable.MaxHealth = Mathf.Max(1, maxHealth);
                _damageable.ResetHealth();
            }

            // 乗り物の Damageable は乗り物が足すかシーンに Id なしで置かれるので、空のまま読み込み時のエラーにせず乗り物の Id で埋める。
            if (_damageable.Id.Length == 0)
            {
                _namesDamageable = true;
                _damageable.Id = id;
            }

            // 乗り物が壊れるのは人が倒れるのと違うので、キルフィードと得点に載せない。
            _damageable.ReportsKills = false;
            if (GetComponent<Hitbox>() == null)
            {
                gameObject.AddComponent<Hitbox>().Initialize(HitZone.Body, _damageable);
            }

            _damageable.Died += OnDied;
            _damageable.Damaged += OnDamaged;
            _damageable.HealthReset += OnHealthReset;
            vehicle.SeatsRefreshed += OnSeatsRefreshed;
            vehicle.Destroyed += OnVehicleDestroyed;
            vehicle.DefinitionApplied += OnDefinitionApplied;
            EnsureMounts();
        }

        void IVehicleHull.Unbind(Vehicle vehicle)
        {
            if (vehicle != null)
            {
                vehicle.SeatsRefreshed -= OnSeatsRefreshed;
                vehicle.Destroyed -= OnVehicleDestroyed;
                vehicle.DefinitionApplied -= OnDefinitionApplied;
            }

            _bound = null;
            if (_damageable == null)
            {
                return;
            }

            _damageable.Died -= OnDied;
            _damageable.Damaged -= OnDamaged;
            _damageable.HealthReset -= OnHealthReset;
        }

        void IVehicleHull.Configure(VehicleSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (_damageable == null)
            {
                return;
            }

            // 自分で埋めた Id だけを替える。シーンで Damageable に入れた Id は作った人のものなので残す。
            if (_namesDamageable)
            {
                _damageable.Id = spec.Id;
            }

            _damageable.MaxHealth = spec.MaxHealth;
            _damageable.ResetHealth();
        }

        // 燃えて爆発したときも、火を付けた者が倒したことにするため、最後の帰属のまま減らす。
        void IVehicleHull.TakeBurnDamage(int amount)
        {
            if (_damageable == null || amount <= 0)
            {
                return;
            }

            using (CombatEvents.Attribute(_lastAttribution))
            {
                _damageable.TakeDamage(amount, null, null, DamageKinds.StatusEffect);
            }
        }

        void IVehicleHull.ClearParts()
        {
            foreach (var hitbox in _partHitboxes.Keys)
            {
                if (hitbox != null)
                {
                    hitbox.Hit -= OnPartHit;
                }
            }

            _partHitboxes.Clear();
        }

        void IVehicleHull.BindPart(VehiclePart part, float damageMultiplier)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            if (_damageable == null)
            {
                return;
            }

            var hitbox = part.GetComponent<Hitbox>();
            if (hitbox == null)
            {
                hitbox = part.gameObject.AddComponent<Hitbox>();
            }

            hitbox.Initialize(hitbox.Zone, _damageable);
            if (!string.IsNullOrEmpty(part.PartId) && !_partHitboxes.ContainsKey(hitbox))
            {
                hitbox.Hit += OnPartHit;
                _partHitboxes[hitbox] = part;
            }

            hitbox.DamageMultiplier = damageMultiplier;
        }

        // 車体は外からの爆発を乗っている人から遮る (Explosion.Blocks) ので、自分の爆発が中の人と周りに届くよう、その間だけ当たり判定から外す。
        // 残骸として残すので、ExplosiveProp のように消さず、爆発の後に戻す。
        void IVehicleHull.OnDestroyed()
        {
            if (_exploded || _damageable == null)
            {
                return;
            }

            _exploded = true;
            var vehicle = Vehicle;
            var riders = vehicle.RiderCount;
            var center = _damageable.AimPoint;
            var instigator = _lastAttribution.HasValue ? CombatEvents.OfflineObject(_lastAttribution.Value.KillerId) : null;
            var explosion = Spec.WreckExplosion;

            vehicle.GetComponentsInChildren(_blastColliders);
            _blastColliders.RemoveAll(collider => !collider.enabled);
            foreach (var collider in _blastColliders)
            {
                collider.enabled = false;
            }

            try
            {
                _blast = Explosion.Detonate(center, explosion, instigator, ExplosionWeaponId);
            }
            finally
            {
                foreach (var collider in _blastColliders)
                {
                    if (collider != null)
                    {
                        collider.enabled = true;
                    }
                }

                _blastColliders.Clear();
                DeathBodyPresenter.ReapplyAnchoredIgnores(vehicle.transform);
            }

            Debug.Log(VehicleLog.Exploded(vehicle.name, center.x, center.y, center.z, riders, _blast.Damaged, _blast.Killed), vehicle);
        }

        private void Apply(VehicleCombatSpec combat)
        {
            var vehicle = Vehicle;
            vehicle.Configure(combat.Vehicle);
            _combat = combat;
            _explosionSource = vehicle.Definition;
        }

        private void RequireWeaponCount(VehicleCombatSpec combat)
        {
            EnsureMounts();
            if (combat.Weapons.Count != _mounts.Length)
            {
                throw new ArgumentException(
                    $"spec has {combat.Weapons.Count} weapons but '{Vehicle.name}' has {_mounts.Length} VehicleWeaponMount children", nameof(combat));
            }
        }

        private void EnsureMounts()
        {
            Vehicle.EnsureInitialized();
            if (!_mountsCollected)
            {
                CollectMounts();
            }
        }

        private void CollectMounts()
        {
            var vehicle = Vehicle;
            foreach (var old in _mounts)
            {
                if (old != null)
                {
                    old.WeaponChanged -= OnMountWeaponChanged;
                    old.Detach();
                    vehicle.RemoveInputSink(old);
                }
            }

            var mounts = new List<VehicleWeaponMount>();
            foreach (var mount in vehicle.GetComponentsInChildren<VehicleWeaponMount>(true))
            {
                // 子の武器を全部は取らない。入れ子の乗り物 (荷台に載せた別の乗り物など) の武器は、その乗り物の座席から撃つため。
                if (mount.GetComponentInParent<Vehicle>(true) == vehicle)
                {
                    mounts.Add(mount);
                }
            }

            _mounts = mounts.ToArray();
            for (var i = 0; i < _mounts.Length; i++)
            {
                _mounts[i].AttachTo(vehicle, i);
                _mounts[i].WeaponChanged += OnMountWeaponChanged;
                vehicle.AddInputSink(_mounts[i]);
            }

            _mountsCollected = true;
            _combat = null;
        }

        // 武器を替えた取り付け口は値 (VehicleWeaponMount.Spec) を作り直すので、組んだ Spec が今の値を持っているかを参照で見る。
        private bool HoldsMountSpecs(VehicleCombatSpec combat)
        {
            if (combat.Weapons.Count != _mounts.Length)
            {
                return false;
            }

            for (var i = 0; i < _mounts.Length; i++)
            {
                if (_mounts[i] != null && !ReferenceEquals(combat.Weapons[i], _mounts[i].Spec))
                {
                    return false;
                }
            }

            return true;
        }

        private void OnMountWeaponChanged(VehicleWeaponMount mount)
        {
            if (_deferWeaponsChanged)
            {
                _weaponsChangedPending = true;
                return;
            }

            WeaponsChanged?.Invoke(this);
        }

        private string FindProblem(out UnityEngine.Object context)
        {
            context = this;
            var vehicle = Vehicle;

            // 座席の無い乗り物は Vehicle が自分で止めて知らせるので、ここで重ねて出さない。
            if (vehicle.Seats.Count == 0)
            {
                return null;
            }

            foreach (var mount in WeaponMounts)
            {
                if (!mount.HasWeapon)
                {
                    context = mount;
                    return $"'{vehicle.name}' の武器 '{mount.name}' に WeaponDefinition がありません。";
                }
            }

            try
            {
                _ = Spec;
                return null;
            }
            catch (ArgumentException e)
            {
                return $"'{vehicle.name}' の武器の取り付け口の値を使えないので、乗れないようにします: {e.Message}";
            }
        }

        private VehicleWeaponSpec[] WeaponSpecs()
        {
            var weapons = new VehicleWeaponSpec[_mounts.Length];
            for (var i = 0; i < weapons.Length; i++)
            {
                weapons[i] = _mounts[i].Spec;
            }

            return weapons;
        }

        // 定義の値の誤りで乗り物ごと使えなくなるより、既定の爆発で動かして誤りをログで知らせるほうを選ぶ。
        private ExplosionSpec DefinitionExplosion(VehicleDefinition definition)
        {
            if (definition == null)
            {
                return null;
            }

            try
            {
                return definition.WreckExplosion();
            }
            catch (VehicleDefinitionException e)
            {
                Debug.LogError($"{LogTag} '{Vehicle.name}' の定義の爆発を使えないので既定の爆発を使います: {e.Message}", this);
                return null;
            }
        }

        private void OnSeatsRefreshed(Vehicle vehicle)
        {
            CollectMounts();
        }

        // 当て直したのが同じ定義でも元の定義を覚えたままにしないのは、定義の値を書き換えてから当て直したときに、前の爆発が残らないようにするため。
        private void OnDefinitionApplied(Vehicle vehicle)
        {
            _explosionSource = null;
            _combat = null;
        }

        private void OnVehicleDestroyed(Vehicle vehicle)
        {
            if (_exploded)
            {
                Exploded?.Invoke(vehicle, _blast);
            }
        }

        private void OnPartHit(Hitbox hitbox, int damage)
        {
            if (_exploded || !_partHitboxes.TryGetValue(hitbox, out var part) || part == null)
            {
                return;
            }

            Vehicle.ReportPartDamage(part, damage);
        }

        private void OnDamaged(Damageable damageable, DamageReport report)
        {
            RememberAttribution();
            Damaged?.Invoke(report.Amount);
        }

        private void OnHealthReset(Health _)
        {
            Restored?.Invoke();
        }

        private void OnDied(Damageable _)
        {
            RememberAttribution();
            Depleted?.Invoke();
        }

        private void RememberAttribution()
        {
            var attribution = CombatEvents.CurrentAttribution;
            if (attribution.HasValue)
            {
                _lastAttribution = attribution;
            }
        }
    }
}
