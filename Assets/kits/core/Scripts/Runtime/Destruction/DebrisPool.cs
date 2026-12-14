using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 時間を Tick で自分で数えるのは、Update が走らない Edit Mode のテストでも直接進められるようにするため。
    // 破片の GameObject を使い回さず出すたびに作るのは、出すたびに見た目・重さ・後から付けられる部品が違い、前の破片の状態を残さないようにするため。
    // PresentationPool が使い回すのは、破片を入れる枠 (Slot) だけにする。
    [DisallowMultipleComponent]
    public sealed class DebrisPool : MonoBehaviour
    {
        public const string DefaultObjectName = "DebrisPool";
        public const string DebrisName = "Debris";
        public const int DefaultCapacity = 200;
        public const float DefaultLifetime = 4f;

        // GameKit.Runtime はジャンルのキットを参照しないので、shooter のキャラクターの落下の下限 (ConnectAcceptedMessage.DefaultKillPlaneY) と同じ値をここにも持つ。
        public const float DefaultKillPlaneY = -50f;
        public const float DefaultMaxTravel = 100f;
        public const float DefaultDensity = 100f;
        public const float DefaultMinMass = 0.05f;

        // Ignore Raycast は Physics.DefaultRaycastLayers に含まれないので、破片が既定の Raycast (射撃など) や爆発の範囲 (StructureDamage) に拾われない。
        public const int DebrisLayer = 2;

        private static DebrisPool _instance;

        [SerializeField, Min(0), Tooltip("同時に存在できる破片の数。超えたら古い物から消す")]
        private int _capacity = DefaultCapacity;

        [SerializeField, Min(0.01f), Tooltip("破片が消えるまでの秒数")]
        private float _lifetime = DefaultLifetime;

        [SerializeField, Tooltip("破片がこの高さ (m) より下へ落ちたら、寿命を待たずに消す")]
        private float _killPlaneY = DefaultKillPlaneY;

        [SerializeField, Min(0f), Tooltip("破片が出た位置からこの距離 (m) より遠くへ行ったら、寿命を待たずに消す。0 なら距離では消さない")]
        private float _maxTravel = DefaultMaxTravel;

        [SerializeField, Min(0f), Tooltip("破片の密度 (kg/m³)。破片の体積に掛けて重さにする。重いほど当たったものを強く押す")]
        private float _density = DefaultDensity;

        [SerializeField, Min(0.001f), Tooltip("破片の重さの下限 (kg)。小さな破片がほとんど重さを持たないのを防ぐ")]
        private float _minMass = DefaultMinMass;

        [SerializeField, Tooltip("破片の見た目。大きさ 1m の形にする (出すときに破片の大きさへ拡大する)。当たり判定が無ければ箱の当たり判定を足す。空なら仮の箱を作る")]
        private GameObject _debrisPrefab;

        // PresentationPool は上限 1 以上しか持てないので、上限 0 のあいだは null にする。
        private PresentationPool<Slot> _pool;
        private int _poolCapacity;
        private readonly List<Slot> _scratch = new List<Slot>();
        private double _clock;

        public GameObject DebrisPrefab
        {
            get => _debrisPrefab;
            set => _debrisPrefab = value;
        }

        public int Capacity
        {
            get => _capacity;
            set
            {
                _capacity = SpecGuard.NonNegative(value, nameof(value));
                Prune();
                Resize(_capacity);
            }
        }

        public float Lifetime
        {
            get => _lifetime;
            set => _lifetime = SpecGuard.PositiveFinite(value, nameof(value));
        }

        public float KillPlaneY
        {
            get => _killPlaneY;
            set
            {
                if (float.IsNaN(value))
                {
                    throw new System.ArgumentOutOfRangeException(nameof(value), value, "KillPlaneY must not be NaN");
                }

                _killPlaneY = value;
            }
        }

        public float MaxTravel
        {
            get => _maxTravel;
            set => _maxTravel = SpecGuard.NonNegativeFinite(value, nameof(value));
        }

        public float Density
        {
            get => _density;
            set => _density = SpecGuard.NonNegativeFinite(value, nameof(value));
        }

        // Rigidbody は重さ 0 を受け付けないので、下限は 0 より大きくする。
        public float MinMass
        {
            get => _minMass;
            set => _minMass = SpecGuard.PositiveFinite(value, nameof(value));
        }

        public int Count
        {
            get
            {
                Prune();
                return _pool != null ? _pool.ActiveCount : 0;
            }
        }

        public static DebrisPool GetOrCreate()
        {
            if (_instance != null)
            {
                return _instance;
            }

            _instance = FindAnyObjectByType<DebrisPool>();
            if (_instance == null)
            {
                _instance = new GameObject(DefaultObjectName).AddComponent<DebrisPool>();
            }

            return _instance;
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation, Vector3 size, Material material, Vector3 velocity)
        {
            if (!(size.x > 0f) || !(size.y > 0f) || !(size.z > 0f))
            {
                throw new System.ArgumentOutOfRangeException(nameof(size), size, "size must be positive on every axis");
            }

            if (_capacity == 0)
            {
                return null;
            }

            Prune();
            var pool = EnsurePool();
            var expiresAt = (float)(_clock + _lifetime);

            // 満杯なら Rent がいちばん古い破片を消してから枠を渡すので、新しい破片を作る前に上限へ収まる。
            var slot = pool.Rent(expiresAt);
            GameObject debris = null;
            try
            {
                debris = _debrisPrefab != null
                    ? VisualPrefab.Instantiate(_debrisPrefab, transform, DebrisName, stripColliders: false)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                debris.name = DebrisName;
                VisualPrefab.SetLayer(debris, DebrisLayer);
                debris.transform.SetParent(transform, false);
                debris.transform.SetPositionAndRotation(position, rotation);
                debris.transform.localScale = size;
                if (_debrisPrefab != null)
                {
                    // 当たり判定が無いと床をすり抜けて落ち続け、下敷きのような当たったときの処理も起きない。
                    if (debris.GetComponentInChildren<Collider>(true) == null)
                    {
                        debris.AddComponent<BoxCollider>();
                    }
                }
                else if (material != null)
                {
                    debris.GetComponent<Renderer>().sharedMaterial = material;
                }

                var body = debris.GetComponent<Rigidbody>();
                if (body == null)
                {
                    body = debris.AddComponent<Rigidbody>();
                }

                body.mass = Mathf.Max(_minMass, size.x * size.y * size.z * _density);
                body.linearVelocity = velocity;
            }
            catch
            {
                UnityObjects.DestroySafely(debris);
                pool.Release(slot);
                throw;
            }

            slot.Fill(debris, position, expiresAt);
            return debris;
        }

        public int Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            _clock += deltaSeconds;
            if (_pool == null)
            {
                return 0;
            }

            var removed = 0;
            var fell = 0;
            var strayed = 0;
            _pool.CopyActive(_scratch);
            foreach (var slot in _scratch)
            {
                if (slot.Debris == null)
                {
                    _pool.Release(slot);
                    continue;
                }

                var position = slot.Debris.transform.position;
                var below = position.y < _killPlaneY;
                var away = !below && _maxTravel > 0f && (position - slot.Origin).sqrMagnitude > _maxTravel * _maxTravel;
                if (below || away)
                {
                    _pool.Release(slot);
                    removed++;
                    if (below)
                    {
                        fell++;
                    }
                    else
                    {
                        strayed++;
                    }
                }
            }

            _scratch.Clear();
            removed += _pool.ReleaseDue((float)_clock);

            if (fell > 0 || strayed > 0)
            {
                Debug.Log(FormatOutOfBoundsLog(fell, strayed), this);
            }

            return removed;
        }

        public static string FormatOutOfBoundsLog(int fell, int strayed)
        {
            return $"{DestructibleStructure.LogTag} debris removed out of bounds fell={fell} strayed={strayed}";
        }

        public void Clear()
        {
            _pool?.Clear(null);
        }

        private PresentationPool<Slot> EnsurePool()
        {
            if (_pool == null || _poolCapacity != _capacity)
            {
                Resize(_capacity);
            }

            return _pool;
        }

        // PresentationPool の上限は作るときに決まるので、上限が変わったら作り直し、残す破片を古い順に移す。
        private void Resize(int capacity)
        {
            if (_pool != null && _poolCapacity == capacity)
            {
                return;
            }

            _pool?.CopyActive(_scratch);
            var keepFrom = System.Math.Max(0, _scratch.Count - capacity);
            for (var i = 0; i < keepFrom; i++)
            {
                _pool.Release(_scratch[i]);
            }

            var next = capacity > 0 ? new PresentationPool<Slot>(capacity, () => new Slot(), deactivate: slot => slot.Empty()) : null;
            for (var i = keepFrom; i < _scratch.Count; i++)
            {
                var kept = _scratch[i];
                next.Rent(kept.ExpiresAt).Fill(kept.Debris, kept.Origin, kept.ExpiresAt);
            }

            _scratch.Clear();
            _pool = next;
            _poolCapacity = capacity;
        }

        private void Prune()
        {
            if (_pool == null)
            {
                return;
            }

            _pool.CopyActive(_scratch);
            foreach (var slot in _scratch)
            {
                if (slot.Debris == null)
                {
                    _pool.Release(slot);
                }
            }

            _scratch.Clear();
        }

        private sealed class Slot
        {
            public GameObject Debris { get; private set; }

            public Vector3 Origin { get; private set; }

            // 上限が変わって PresentationPool を作り直すときに、消える時刻を移すために持つ。
            public float ExpiresAt { get; private set; }

            public void Fill(GameObject debris, Vector3 origin, float expiresAt)
            {
                Debris = debris;
                Origin = origin;
                ExpiresAt = expiresAt;
            }

            public void Empty()
            {
                UnityObjects.DestroySafely(Debris);
                Debris = null;
            }
        }
    }
}
