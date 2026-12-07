using System;
using GameKit.Core;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [DisallowMultipleComponent]
    public sealed partial class Damageable : MonoBehaviour
    {
        public const string LogTag = "[Combat]";
        public const int DefaultMaxHealth = 100;

        [SerializeField, Tooltip("ログに出す識別子。空にはできない")]
        private string _id = string.Empty;

        [SerializeField, Min(1), Tooltip("最大体力。開始時と ResetHealth 時は満タン")]
        private int _maxHealth = DefaultMaxHealth;

        [SerializeField, Tooltip("ダメージの属性ごとの耐性。空なら受けたダメージをそのまま体力から引く")]
        private DamageResistanceSettings[] _resistances = Array.Empty<DamageResistanceSettings>();

        [SerializeField, Tooltip("部位ごとの倍率と壊れるまでの耐久。Hitbox の Part Id がここの Id を指す。空なら部位で倍率を変えない")]
        private DamagePartSettings[] _parts = Array.Empty<DamagePartSettings>();

        private Health _health;
        private DamagePartTracker _partTracker;
        private bool _reportedPartError;
        private DamageResistanceSet _resistanceSet;
        private GameKit.Core.DamageCalculator _damageCalculator;
        private bool _reportedResistanceError;
        private ZoneDamageMultipliers _ruleZoneMultipliers = ZoneDamageMultipliers.Default;

        // ルールの倍率と分けて持つのは、ボスの段階のような上書きを、ルールを効かせる順番 (敵の Start など) に関係なく残すため。
        private ZoneDamageMultipliers _zoneMultipliersOverride;
        private StatusEffectReceiver _statusEffects;

        public event Action<Damageable> Died;

        public event Action<Damageable, DamageReport> Damaged;

        public event Action<Health> HealthReset;

        // 補充や解除を起こさずに Health だけが付け替わったときの知らせ。Health を直に握る部品が握り直す。
        public event Action<Health> HealthSwapped;

        // 引数の文字列は壊れた部位の Id。
        public event Action<Damageable, string> PartBroken;

        public string Id
        {
            get => RequiredId.Of(_id);
            set => _id = value ?? string.Empty;
        }

        // Awake が走らない Edit Mode でも使えるよう、初めて触れたときにも作る。
        public Health Health
        {
            get
            {
                if (_health == null)
                {
                    ResetHealth();
                }

                return _health;
            }
        }

        public int MaxHealth
        {
            get => _maxHealth;
            set
            {
                if (value <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "MaxHealth must be positive");
                }

                _maxHealth = value;
            }
        }

        public bool IsDead => _health != null && _health.IsDead;

        // ネット対戦のダウンはサーバーが持つので、ネット対戦ではここは false のまま。
        public bool IsDowned { get; private set; }

        // 実行時にプレイヤーを組み立てる GameBootstrap が決めるので、シーンには保存しない。
        public bool IsLocalPlayer { get; set; }

        // 置いた盾 (Deployable) のように、壊れてもキルフィードや得点に載せない物があるため。組み立てる側が決めるので、シーンには保存しない。
        public bool ReportsKills { get; set; } = true;

        // シーンに保存しない。ボスの段階のように実行時に組み立てる側が持つ値で、Damageable ごとに Inspector で同じ値を書かせないため。
        public ZoneDamageMultipliers ZoneMultipliers
        {
            get => _zoneMultipliersOverride ?? _ruleZoneMultipliers;
            set => _zoneMultipliersOverride = value ?? throw new ArgumentNullException(nameof(value));
        }

        public DamageResistanceSet Resistances
        {
            get => _resistanceSet ??= DamageResistanceSettings.ToSet(_resistances);
            set
            {
                var set = value ?? throw new ArgumentNullException(nameof(value));
                _resistances = DamageResistanceSettings.From(set);
                _resistanceSet = set;
                _reportedResistanceError = false;
            }
        }

        public DamagePartSet Parts
        {
            get => PartTracker.Parts;
            set
            {
                var set = value ?? throw new ArgumentNullException(nameof(value));
                _parts = DamagePartSettings.From(set);
                _partTracker = new DamagePartTracker(set);
                _reportedPartError = false;
            }
        }

        // 壊れ具合は Damageable ごとに持つ。同じ敵のデータから出た敵どうしで、片方の部位を壊すともう片方まで壊れないようにするため。
        public DamagePartTracker PartTracker
        {
            get
            {
                if (_partTracker != null)
                {
                    return _partTracker;
                }

                // Inspector の書き違い (同じ Id が 2 つなど) で撃ち合いを止めないよう、ログで知らせて部位なしで受ける。
                DamagePartSet set;
                try
                {
                    set = DamagePartSettings.ToSet(_parts);
                }
                catch (ArgumentException e)
                {
                    Debug.LogError($"{LogTag} id={Id} has invalid parts: {e.Message}", this);
                    set = DamagePartSet.None;
                }

                return _partTracker = new DamagePartTracker(set);
            }
        }

        // シーンに保存しない。属性の一覧はゲームに 1 つなので、空なら KitTuning から読む。
        public DamageTypeSpec DamageTypes
        {
            get => Calculator.Spec;
            set
            {
                _damageCalculator = new GameKit.Core.DamageCalculator(value ?? throw new ArgumentNullException(nameof(value)));
                _reportedResistanceError = false;
            }
        }

        private GameKit.Core.DamageCalculator Calculator => _damageCalculator ??= new GameKit.Core.DamageCalculator(KitTuning.DamageTypes);

        public int Resist(int amount, string damageTypeId)
        {
            return Resist(amount, damageTypeId, null);
        }

        // 体力は減らさずに、部位の倍率と属性と耐性を当てた後のダメージを返す。部位の耐久も減らさない。
        public int Resist(int amount, string damageTypeId, string partId)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "amount must not be negative");
            }

            var resistances = Resistances;
            var noPart = string.IsNullOrWhiteSpace(partId);

            // 耐性も属性も部位も無いときに属性の一覧を読みに行かないのは、属性を足す前と同じ量を同じ手間で返すため。
            if (noPart && resistances.Resistances.Count == 0 && string.IsNullOrWhiteSpace(damageTypeId))
            {
                return amount;
            }

            return noPart
                ? Calculator.Calculate(amount, damageTypeId, resistances)
                : Calculator.Calculate(amount, damageTypeId, resistances, PartTracker, partId);
        }

        // 一覧に無い属性の Id は武器か耐性のデータの書き違いなので、撃ち合いを止めずにログで知らせ、耐性を当てずに受ける。
        private int ResistOrReport(int amount, string damageTypeId, string partId)
        {
            if (amount <= 0)
            {
                return amount;
            }

            if (!string.IsNullOrWhiteSpace(partId) && PartTracker.Parts.Find(partId) == null)
            {
                ReportUnknownPart(partId);
                partId = null;
            }

            try
            {
                return Resist(amount, damageTypeId, partId);
            }
            catch (ArgumentException e)
            {
                // 撃たれるたびに同じ書き違いを出さないよう、同じ Damageable では 1 度だけ出す。
                if (!_reportedResistanceError)
                {
                    _reportedResistanceError = true;
                    Debug.LogError($"{LogTag} id={Id} took damage of type '{damageTypeId}' without resistances: {e.Message}", this);
                }

                return amount;
            }
        }

        // 一覧に無い部位の Id は Hitbox か部位のデータの書き違いなので、撃ち合いを止めずにログで知らせ、部位の倍率を掛けずに受ける。
        private void ReportUnknownPart(string partId)
        {
            // 撃たれるたびに同じ書き違いを出さないよう、同じ Damageable では 1 度だけ出す。
            if (_reportedPartError)
            {
                return;
            }

            _reportedPartError = true;
            Debug.LogError($"{LogTag} id={Id} was hit on the part '{partId}', which is not in its parts", this);
        }

        private void OnValidate()
        {
            _resistanceSet = null;
            _reportedResistanceError = false;
            _partTracker = null;
            _reportedPartError = false;
        }

        public void ApplyRules(GameRules rules)
        {
            _ruleZoneMultipliers = (rules ?? throw new ArgumentNullException(nameof(rules))).ZoneDamage;
        }

        public void ApplySceneRules()
        {
            var rules = GameBootstrap.FindSceneRules();
            if (rules != null)
            {
                ApplyRules(rules);
            }
        }

        private void Awake()
        {
            _ = Health;
        }

        // Awake でなく Start で見るのは、実行時に足す側 (GameBootstrap・SecurityCamera など) が AddComponent の直後や自分の Awake で Id を渡すため。
        private void Start()
        {
            RequiredId.Report(_id, LogTag, "damageable", this);
        }

        public void Initialize(string id, int maxHealth)
        {
            MaxHealth = maxHealth;
            _id = id ?? string.Empty;
            ResetHealth();
        }

        // 部位に当たるのは今は銃弾だけなので、kind の既定は Bullet にする。
        public int ApplyHit(
            int baseDamage,
            HitZone zone,
            float distance,
            DamageFalloff falloff,
            Vector3? sourcePosition = null,
            Vector3? direction = null,
            string kind = DamageKinds.Bullet,
            string damageTypeId = null)
        {
            var damage = Shooter.Core.DamageCalculator.Calculate(baseDamage, zone, distance, falloff, ZoneMultipliers);
            return TakeDamageCore(damage, sourcePosition, zone, direction, kind, damageTypeId ?? string.Empty, null);
        }

        // 部位倍率と距離減衰を ImpactResolver が済ませた量を受けるため。ApplyHit に渡すと倍率が二重に掛かる。
        // 当たり判定に当たるのは武器なので、damageTypeId が空でも既定の属性として耐性を当て、当てた後の量を返す。
        // partId は core の部位の Id で、部位の倍率を耐性より先に掛け、当てた後の量で部位の耐久を減らす。
        public int ApplyResolvedHit(
            int damage, HitZone zone, Vector3? sourcePosition, Vector3? direction, string kind, string damageTypeId = null, string partId = null)
        {
            return TakeDamageCore(damage, sourcePosition, zone, direction, kind, damageTypeId ?? string.Empty, partId);
        }

        // 状態異常を受けない物 (壁の的など) に空の受け口を付けて回らないよう、付けるのは状態異常を当てる側が要るときだけにする。
        public StatusEffectReceiver StatusEffects => _statusEffects != null ? _statusEffects : (_statusEffects = GetComponent<StatusEffectReceiver>());

        public StatusEffectReceiver EnsureStatusEffects()
        {
            var receiver = StatusEffects;
            if (receiver == null)
            {
                receiver = gameObject.AddComponent<StatusEffectReceiver>();
                _statusEffects = receiver;
            }

            return receiver;
        }

        public void TakeDamage(int amount, Vector3? sourcePosition = null)
        {
            TakeDamageCore(amount, sourcePosition, null, null, DamageKinds.Other, null, null);
        }

        // damageTypeId が null なら耐性を当てない。落下・水中・Kill のように、属性で減らすと倒せなくなる武器でないダメージがあるため。
        // 空なら既定の属性として当てる。返すのは耐性を当てた後の量。
        public int TakeDamage(int amount, Vector3? sourcePosition, Vector3? direction, string kind, string damageTypeId = null)
        {
            return TakeDamageCore(amount, sourcePosition, null, direction, kind, damageTypeId, null);
        }

        private int TakeDamageCore(int amount, Vector3? sourcePosition, HitZone? zone, Vector3? direction, string kind, string damageTypeId, string partId)
        {
            DamageKinds.Require(kind, nameof(kind));

            // 部位は武器の当たりにだけあるので、耐性を当てないダメージ (damageTypeId が null) では部位も見ない。
            if (damageTypeId != null)
            {
                amount = ResistOrReport(amount, damageTypeId, partId);
            }
            else
            {
                partId = null;
            }

            if (string.IsNullOrWhiteSpace(partId) || PartTracker.Parts.Find(partId) == null)
            {
                partId = null;
            }

            var health = Health;
            var wasAlive = !health.IsDead;
            var before = health.Current;
            health.TakeDamage(amount);
            if (!wasAlive)
            {
                return amount;
            }

            if (ReportsKills)
            {
                RecordForAssists(before - health.Current);
            }

            Damaged?.Invoke(this, new DamageReport(amount, sourcePosition, zone, direction, kind, partId));
            BreakPart(partId, amount);

            if (IsLocalPlayer)
            {
                CombatEvents.RaiseDamageTaken(sourcePosition, amount);
            }

            if (health.IsDead && ReportsKills)
            {
                var entry = KillFeedEntryFor(zone);
                Debug.Log(KillLog.Killed(entry), this);
                CombatEvents.RaiseKilled(entry);
            }

            return amount;
        }

        // 減った体力ではなく渡された量で削るのは、倒す一撃でも部位を壊せるようにするため。
        private void BreakPart(string partId, int amount)
        {
            if (partId == null || !PartTracker.Hit(partId, amount))
            {
                return;
            }

            Debug.Log($"{LogTag} part broken id={Id} part={partId.Trim()}", this);
            PartBroken?.Invoke(this, partId.Trim());
        }

        // 渡された量ではなく減った体力を記録するのは、残り体力を超えた分までアシストの量に数えないため。
        private void RecordForAssists(int dealt)
        {
            var attribution = CombatEvents.CurrentAttribution;
            if (!attribution.HasValue || dealt <= 0)
            {
                return;
            }

            // オフラインの Damageable は陣営を持たないので、味方撃ちは KillFeedEntry と同じく false として扱う。
            KillFeedAssists.Ledger.Record(CombatEvents.OfflineId(gameObject), attribution.Value.KillerId, dealt, friendly: false, KillFeedAssists.Now);
        }

        // 帰属が無い死 (Inspector の Kill・落下など) は、KillFeedEntry の決まりに合わせて自滅として出す。
        // 自滅でも台帳から引くのは、倒れた相手の記録を消すためと、自滅の前に削った人をアシストに載せるため。
        private KillFeedEntry KillFeedEntryFor(HitZone? zone)
        {
            var victimId = CombatEvents.OfflineId(gameObject);
            var attribution = CombatEvents.CurrentAttribution;
            var killerId = attribution.HasValue ? attribution.Value.KillerId : victimId;
            var weaponId = attribution.HasValue ? attribution.Value.WeaponId : string.Empty;
            var assisterIds = KillFeedAssists.Ledger.TakeAssisters(victimId, killerId, KillFeedAssists.Now);
            return new KillFeedEntry(killerId, victimId, weaponId, zone == HitZone.Head, friendly: false, assisterIds);
        }

        [ContextMenu("Kill")]
        public void Kill()
        {
            TakeDamage(Health.Current);
        }

        public Vector3 AimPoint => TryGetBounds(out var bounds) ? bounds.center : transform.position;

        public Vector3 GroundPoint
        {
            get
            {
                if (!TryGetBounds(out var bounds))
                {
                    return transform.position;
                }

                var center = bounds.center;
                return new Vector3(center.x, bounds.min.y, center.z);
            }
        }

        public bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var collider in GetComponentsInChildren<Collider>())
            {
                if (!collider.enabled || collider.isTrigger)
                {
                    continue;
                }

                if (found)
                {
                    bounds.Encapsulate(collider.bounds);
                }
                else
                {
                    bounds = collider.bounds;
                    found = true;
                }
            }

            return found;
        }

        // 体力を変えないのは、ダウンは体力 0 で倒れた後の状態で、起き上がるときはモードが RestoreHealth で戻すため。
        public void SetDowned(bool downed)
        {
            IsDowned = downed;
        }

        public void ResetHealth()
        {
            if (_health != null)
            {
                _health.Died -= OnHealthDied;

                // 倒れずに満たし直したとき (ラウンドの切り替えなど) に、前の撃ち合いの分を次の死のアシストへ持ち越さないため。
                KillFeedAssists.Forget(gameObject);
            }

            // Inspector で 0 以下にされていても Health の例外で落ちないよう 1 に揃える。
            _health = new Health(Math.Max(1, _maxHealth));

            // 体力を満たし直すとき (リスポーン・ラウンドの切り替えなど) は、壊れた部位も直す。
            _partTracker?.Restore();
            _health.Died += OnHealthDied;
            HealthReset?.Invoke(_health);
        }

        public void RestoreHealth(int current)
        {
            if (current <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(current), current, "current must be positive");
            }

            ResetHealth();
            var missing = _health.Max - Math.Min(current, _health.Max);
            if (missing > 0)
            {
                _health.TakeDamage(missing);
            }
        }

        // HealthReset を出さないのは、受け手 (持ち物・グレネード・状態異常など) がそれをリスポーンとして補充や解除をするため。
        // 交代のたびに補充されないよう、最大値と今の値だけを替える。
        public void SwapHealth(int max, int current)
        {
            if (max <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "max must be positive");
            }

            if (current <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(current), current, "current must be positive");
            }

            var wasDead = IsDead;
            if (_health != null)
            {
                _health.Died -= OnHealthDied;
            }

            _maxHealth = max;
            _health = new Health(max);
            _health.Died += OnHealthDied;
            var missing = max - Math.Min(current, max);
            if (missing > 0)
            {
                _health.TakeDamage(missing);
            }

            // 倒れた体を起こす交代は、倒れた姿や操作の取り上げを戻す側が HealthReset を待っているので、起き上がりとして出す。
            HealthSwapped?.Invoke(_health);
            if (wasDead)
            {
                HealthReset?.Invoke(_health);
            }
        }

        private void OnHealthDied()
        {
            Debug.Log($"{LogTag} target died id={Id}", this);
            Died?.Invoke(this);
        }
    }

    public readonly struct DamageReport
    {
        public int Amount { get; }

        public Vector3? SourcePosition { get; }

        // 部位を持たないダメージ (爆発・落下など) を Body と見分けられるよう null にする。
        public HitZone? Zone { get; }

        public Vector3? Direction { get; }

        // 当たった core の部位の Id。部位に当たっていないダメージでは null。
        public string PartId { get; }

        private readonly string _kind;

        // default の DamageReport も列挙だった頃と同じく Other と読めるよう、空のときは Other を返す。
        public string Kind => string.IsNullOrEmpty(_kind) ? DamageKinds.Other : _kind;

        public DamageReport(int amount, Vector3? sourcePosition)
            : this(amount, sourcePosition, null, null, DamageKinds.Other)
        {
        }

        // 向きは長さを揃えて持つ。受け取る側が毎回正規化しなくて済むように。長さが 0 か有限でなければ向きが無いものとして null。
        public DamageReport(int amount, Vector3? sourcePosition, HitZone? zone, Vector3? direction, string kind, string partId = null)
        {
            Amount = amount;
            PartId = string.IsNullOrWhiteSpace(partId) ? null : partId.Trim();
            SourcePosition = sourcePosition;
            Zone = zone;
            Direction = Normalize(direction);
            _kind = kind;
        }

        private static Vector3? Normalize(Vector3? direction)
        {
            if (!direction.HasValue)
            {
                return null;
            }

            var value = direction.Value;
            var sqr = value.sqrMagnitude;
            if (!(sqr > 1e-12f) || float.IsInfinity(sqr))
            {
                return null;
            }

            return value / Mathf.Sqrt(sqr);
        }
    }
}
