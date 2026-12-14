using System;
using System.Collections.Generic;
using System.Text;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class DestructibleStructure : MonoBehaviour, IStructureHittable
    {
        public const string LogTag = "[Destruction]";

        public const float AdjacencyMargin = 0.05f;

        public const int DefaultFragmentsPerDestroyedPiece = 4;

        public const float DefaultMaxFragmentSize = 0.3f;
        public const float DefaultMinFragmentSize = 0.05f;
        public const float DefaultFragmentSizeRatio = 0.5f;
        public const float DefaultFragmentUpwardBias = 0.5f;

        public const float DefaultFragmentSpeed = 3f;

        [SerializeField, Min(0), Tooltip("壊れた部品 1 つから出す破片の数。崩れ落ちた部品は形のまま 1 つで落とす")]
        private int _fragmentsPerDestroyedPiece = DefaultFragmentsPerDestroyedPiece;

        [SerializeField, Min(0f), Tooltip("破片を飛ばす速さ (m/s)。当たった所から離れる向きへ少し上向きに飛ぶ")]
        private float _fragmentSpeed = DefaultFragmentSpeed;

        [SerializeField, Min(0.001f), Tooltip("破片の一辺の最大 (m)")]
        private float _maxFragmentSize = DefaultMaxFragmentSize;

        [SerializeField, Min(0.001f), Tooltip("破片の一辺の最小 (m)")]
        private float _minFragmentSize = DefaultMinFragmentSize;

        [SerializeField, Min(0f), Tooltip("壊れた部品の最も短い辺に掛けて破片の一辺にする比。最小と最大の間に収める")]
        private float _fragmentSizeRatio = DefaultFragmentSizeRatio;

        [SerializeField, Min(0f), Tooltip("破片を飛ばす向きに足す上向きの量。0 なら当たった所から離れる向きのまま飛ぶ")]
        private float _fragmentUpwardBias = DefaultFragmentUpwardBias;

        [SerializeField, Tooltip("弾で壊れるか。false の間は当たっても何もしない")]
        private bool _destructionEnabled;

        [SerializeField, Tooltip("ダメージを計算する側か。false (ネットのクライアント) ならダメージを無視し、同期された状態だけを反映する")]
        private bool _hasAuthority = true;

        [SerializeField, Tooltip("壊れたときに破片を出すか")]
        private bool _spawnDebris = true;

        [SerializeField, Tooltip("破片を出す先。空ならシーンのものを探すか作る")]
        private DebrisPool _debrisPool;

        private StructureIntegrity _integrity;
        private DestructiblePiece[] _pieces = Array.Empty<DestructiblePiece>();
        private readonly Dictionary<Collider, int> _pieceByCollider = new Dictionary<Collider, int>();
        private bool _buildFailed;

        public event Action<StructureDamageResult> PiecesDestroyed;

        // 撃った側の記録など、壊した処理の途中にしか取れない状態を破片へ移せるよう、破片を出したその場で同期して知らせる。
        public event Action<GameObject, DebrisSpawnKind> DebrisSpawned;

        public bool DestructionEnabled
        {
            get => _destructionEnabled;
            set => _destructionEnabled = value;
        }

        public bool HasAuthority
        {
            get => _hasAuthority;
            set => _hasAuthority = value;
        }

        public bool SpawnDebris
        {
            get => _spawnDebris;
            set => _spawnDebris = value;
        }

        public DebrisPool DebrisPool
        {
            get => _debrisPool;
            set => _debrisPool = value;
        }

        public int FragmentsPerDestroyedPiece
        {
            get => _fragmentsPerDestroyedPiece;
            set => _fragmentsPerDestroyedPiece = Mathf.Max(0, value);
        }

        public float FragmentSpeed
        {
            get => _fragmentSpeed;
            set => _fragmentSpeed = Mathf.Max(0f, value);
        }

        public float MaxFragmentSize
        {
            get => _maxFragmentSize;
            set => _maxFragmentSize = SpecGuard.PositiveFinite(value, nameof(value));
        }

        public float MinFragmentSize
        {
            get => _minFragmentSize;
            set => _minFragmentSize = SpecGuard.PositiveFinite(value, nameof(value));
        }

        public float FragmentSizeRatio
        {
            get => _fragmentSizeRatio;
            set => _fragmentSizeRatio = SpecGuard.NonNegativeFinite(value, nameof(value));
        }

        public float FragmentUpwardBias
        {
            get => _fragmentUpwardBias;
            set => _fragmentUpwardBias = SpecGuard.NonNegativeFinite(value, nameof(value));
        }

        // Awake が走らない Edit Mode でも使えるよう、初めて触れたときにも組み立てる。
        public StructureIntegrity Integrity
        {
            get
            {
                if (_integrity == null)
                {
                    Build();
                }

                return _integrity;
            }
        }

        public IReadOnlyList<DestructiblePiece> Pieces
        {
            get
            {
                _ = Integrity;
                return Array.AsReadOnly(_pieces);
            }
        }

        public ulong[] DestroyedBitset => Integrity.ToBitset();

        private void Awake()
        {
            // AddComponent 直後は部品がまだ無いので、ここで失敗扱いにせず最初に触れたときまで組み立てを待つ。
            if (GetComponentInChildren<DestructiblePiece>(true) == null)
            {
                return;
            }

            TryEnsureBuilt();
        }

        public void Build()
        {
            var pieces = CollectPieces();
            foreach (var piece in pieces)
            {
                piece.SetBroken(false);
            }

            // 生成直後や移動直後のコライダーの範囲は、物理側に反映するまで古いことがある。
            Physics.SyncTransforms();
            var layout = CreateLayout(pieces);

            _pieceByCollider.Clear();
            foreach (var piece in pieces)
            {
                _pieceByCollider[piece.Collider] = piece.Index;
            }

            _pieces = pieces;
            _integrity = new StructureIntegrity(layout);
            _buildFailed = false;
        }

        // 部品の設定が不正で組み立てられないときに投げないのは、撃った側を止めないため。エラーを 1 度ログに出して以後は何もしない。
        public void ApplyStructureHit(Collider collider, Vector3 point, int damage)
        {
            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), damage, "damage must not be negative");
            }

            if (!_destructionEnabled || !_hasAuthority || collider == null || !TryEnsureBuilt())
            {
                return;
            }

            if (!TryGetPieceIndex(collider, out var index))
            {
                return;
            }

            var result = _integrity.ApplyDamage(index, damage);
            if (!result.Any)
            {
                return;
            }

            foreach (var destroyed in result.Destroyed)
            {
                BreakPiece(destroyed, point, DebrisSpawnKind.Destroyed);
            }

            foreach (var collapsed in result.Collapsed)
            {
                BreakPiece(collapsed, point, DebrisSpawnKind.Collapsed);
            }

            Debug.Log(FormatDestroyedLog(name, result.Destroyed, result.Collapsed), this);
            PiecesDestroyed?.Invoke(result);
        }

        public void ApplyDestroyedBitset(ulong[] bitset)
        {
            var integrity = Integrity;
            var before = new bool[_pieces.Length];
            for (var i = 0; i < before.Length; i++)
            {
                before[i] = integrity.IsDestroyed(i);
            }

            integrity.ApplyDestroyedSet(bitset);

            var broken = new List<int>();
            var restored = new List<int>();
            for (var i = 0; i < _pieces.Length; i++)
            {
                var now = integrity.IsDestroyed(i);
                if (now == before[i])
                {
                    continue;
                }

                if (now)
                {
                    broken.Add(i);
                    // 同期では直接壊れたか崩落したかが分からないので、どれも小さな破片にする。
                    BreakPiece(i, null, DebrisSpawnKind.Synced);
                }
                else
                {
                    restored.Add(i);
                    if (_pieces[i] != null)
                    {
                        _pieces[i].SetBroken(false);
                    }
                }
            }

            if (broken.Count > 0 || restored.Count > 0)
            {
                Debug.Log(FormatSyncedLog(name, broken, restored), this);
            }
        }

        public static string FormatDestroyedLog(string structureName, IReadOnlyList<int> destroyed, IReadOnlyList<int> collapsed)
        {
            return $"{LogTag} structure={structureName} destroyed={FormatIds(destroyed)} collapsed={FormatIds(collapsed)}";
        }

        public static string FormatSyncedLog(string structureName, IReadOnlyList<int> destroyed, IReadOnlyList<int> restored)
        {
            return $"{LogTag} structure={structureName} synced destroyed={FormatIds(destroyed)} restored={FormatIds(restored)}";
        }

        private static string FormatIds(IReadOnlyList<int> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return "-";
            }

            var builder = new StringBuilder();
            for (var i = 0; i < ids.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(ids[i]);
            }

            return builder.ToString();
        }

        private bool TryEnsureBuilt()
        {
            if (_integrity != null)
            {
                return true;
            }

            if (_buildFailed)
            {
                return false;
            }

            try
            {
                Build();
                return true;
            }
            catch (Exception e)
            {
                _buildFailed = true;
                Debug.LogError($"{LogTag} DestructibleStructure '{name}' の部品の設定が不正です: {e.Message}", this);
                return false;
            }
        }

        private bool TryGetPieceIndex(Collider collider, out int index)
        {
            if (_pieceByCollider.TryGetValue(collider, out index))
            {
                return true;
            }

            // 部品の子に付いた別のコライダーに当たったときは、親の部品が受ける。
            var piece = collider.GetComponentInParent<DestructiblePiece>();
            if (piece != null && piece.Index >= 0 && piece.Index < _pieces.Length && _pieces[piece.Index] == piece)
            {
                index = piece.Index;
                return true;
            }

            index = -1;
            return false;
        }

        private DestructiblePiece[] CollectPieces()
        {
            var found = new List<DestructiblePiece>();
            foreach (var piece in GetComponentsInChildren<DestructiblePiece>(true))
            {
                // 入れ子になった別の建物の部品は、その建物のもの。
                if (piece.GetComponentInParent<DestructibleStructure>(true) == this)
                {
                    found.Add(piece);
                }
            }

            if (found.Count == 0)
            {
                throw new InvalidOperationException("no DestructiblePiece found under the structure");
            }

            var pieces = new DestructiblePiece[found.Count];
            foreach (var piece in found)
            {
                if (piece.Index < 0 || piece.Index >= pieces.Length)
                {
                    throw new InvalidOperationException(
                        $"piece '{piece.name}' has index {piece.Index} but indices must be in 0..{pieces.Length - 1}");
                }

                if (pieces[piece.Index] != null)
                {
                    throw new InvalidOperationException(
                        $"pieces '{pieces[piece.Index].name}' and '{piece.name}' share index {piece.Index}");
                }

                if (piece.Collider == null)
                {
                    throw new InvalidOperationException($"piece '{piece.name}' has no collider");
                }

                pieces[piece.Index] = piece;
            }

            return pieces;
        }

        private static StructureLayout CreateLayout(DestructiblePiece[] pieces)
        {
            var count = pieces.Length;
            var maxHealth = new int[count];
            var grounded = new bool[count];
            var bounds = new Bounds[count];
            var hasBounds = new bool[count];
            for (var i = 0; i < count; i++)
            {
                maxHealth[i] = pieces[i].MaxHealth;
                grounded[i] = pieces[i].Grounded;
                var collider = pieces[i].Collider;

                // 非アクティブなコライダーの範囲は原点の大きさ 0 の箱になり、原点付近の部品と誤って隣接してしまう。
                hasBounds[i] = collider.enabled && collider.gameObject.activeInHierarchy;
                bounds[i] = collider.bounds;
                bounds[i].Expand(AdjacencyMargin * 2f);
            }

            // 部品数は建物 1 つで多くても数百なので、全組を比べる。
            var adjacency = new List<(int A, int B)>();
            for (var a = 0; a < count; a++)
            {
                for (var b = a + 1; b < count; b++)
                {
                    if (hasBounds[a] && hasBounds[b] && bounds[a].Intersects(bounds[b]))
                    {
                        adjacency.Add((a, b));
                    }
                }
            }

            return new StructureLayout(maxHealth, grounded, adjacency);
        }

        private void BreakPiece(int index, Vector3? hitPoint, DebrisSpawnKind kind)
        {
            var piece = _pieces[index];
            if (piece == null)
            {
                return;
            }

            // 破片の大きさは、当たり判定を消す前のコライダーから求める。
            piece.GetBox(out var center, out var rotation, out var size);
            var material = piece.DebrisMaterial;
            piece.SetBroken(true);

            if (!_spawnDebris)
            {
                return;
            }

            var pool = ResolveDebrisPool();
            if (kind == DebrisSpawnKind.Collapsed)
            {
                if (size.x > 0f && size.y > 0f && size.z > 0f)
                {
                    RaiseDebrisSpawned(pool.Spawn(center, rotation, size, material, Vector3.zero), kind);
                }

                return;
            }

            var shortest = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            // 最小と最大は別々に設定できるので、最小が最大を超えたときは最小を優先し、Clamp の範囲を逆にしない。
            var edge = Mathf.Clamp(shortest * _fragmentSizeRatio, _minFragmentSize, Mathf.Max(_minFragmentSize, _maxFragmentSize));
            var fragmentSize = new Vector3(edge, edge, edge);
            for (var i = 0; i < _fragmentsPerDestroyedPiece; i++)
            {
                var offset = Vector3.Scale(size * 0.5f, new Vector3(
                    UnityEngine.Random.Range(-1f, 1f),
                    UnityEngine.Random.Range(-1f, 1f),
                    UnityEngine.Random.Range(-1f, 1f)));
                var position = center + rotation * offset;
                var away = hitPoint.HasValue ? position - hitPoint.Value : rotation * offset;
                var direction = away.sqrMagnitude > 1e-6f ? away.normalized : Vector3.up;
                var velocity = (direction + Vector3.up * _fragmentUpwardBias).normalized * _fragmentSpeed;
                RaiseDebrisSpawned(pool.Spawn(position, UnityEngine.Random.rotation, fragmentSize, material, velocity), kind);
            }
        }

        private void RaiseDebrisSpawned(GameObject debris, DebrisSpawnKind kind)
        {
            if (debris != null)
            {
                DebrisSpawned?.Invoke(debris, kind);
            }
        }

        private DebrisPool ResolveDebrisPool()
        {
            if (_debrisPool == null)
            {
                _debrisPool = DebrisPool.GetOrCreate();
            }

            return _debrisPool;
        }
    }
}
