using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class Rope : MonoBehaviour
    {
        // 両端が重なると Cook に渡せる長さが無いので、それより短いときはこの距離で作る。
        public const float MinCookDistance = 0.001f;

        [SerializeField, Tooltip("縄の始点。空なら Show で渡した位置を使う")]
        private Transform _startPoint;

        [SerializeField, Tooltip("縄の終点。空なら Show で渡した位置を使う")]
        private Transform _endPoint;

        [SerializeField]
        private RopeSetting _setting;

        [SerializeField, Tooltip("縄を押し出すコライダー")]
        private ClothCollider[] _colliders = Array.Empty<ClothCollider>();

        private readonly List<ClothColliderShape> _shapeList = new List<ClothColliderShape>();
        private LineRenderer _line;
        private ClothCpuSolver _solver;
        private NativeArray<float3> _targets;
        private NativeArray<float3> _positions;
        private NativeArray<ClothColliderShape> _shapes;
        private Vector3[] _linePoints = Array.Empty<Vector3>();
        private Vector3 _startPosition;
        private Vector3 _endPosition;
        private bool _hasGivenPositions;
        private bool _hidden;

        public Transform StartPoint
        {
            get => _startPoint;
            set => _startPoint = value;
        }

        public Transform EndPoint
        {
            get => _endPoint;
            set => _endPoint = value;
        }

        public RopeSetting Setting
        {
            get => _setting;
            set
            {
                _setting = value;
                Release();
            }
        }

        public IReadOnlyList<ClothCollider> Colliders => _colliders ?? Array.Empty<ClothCollider>();

        public bool IsShown => !_hidden;

        public bool IsBuilt => _solver != null && _solver.IsInitialized;

        public IClothSolver Solver => _solver;

        // 作り直すかは、静止の長さでなく作ったときの両端の距離と今の距離の比で決める。
        public float CookedEndDistance { get; private set; }

        public LineRenderer Line => _line != null ? _line : _line = GetComponent<LineRenderer>();

        public void SetColliders(IEnumerable<ClothCollider> colliders)
        {
            if (colliders == null)
            {
                throw new ArgumentNullException(nameof(colliders));
            }

            var list = new List<ClothCollider>();
            foreach (var collider in colliders)
            {
                if (collider == null)
                {
                    throw new ArgumentException("a collider is missing", nameof(colliders));
                }

                list.Add(collider);
            }

            _colliders = list.ToArray();
        }

        // コードから毎フレーム呼んで端を動かしてもよい。両端の Transform は外れる。
        public void Show(Vector3 start, Vector3 end)
        {
            RequireFinite(start, nameof(start));
            RequireFinite(end, nameof(end));
            _startPoint = null;
            _endPoint = null;
            _startPosition = start;
            _endPosition = end;
            _hasGivenPositions = true;
            _hidden = false;
        }

        public void Show(Transform start, Transform end)
        {
            if (start == null)
            {
                throw new ArgumentNullException(nameof(start));
            }

            if (end == null)
            {
                throw new ArgumentNullException(nameof(end));
            }

            _startPoint = start;
            _endPoint = end;
            _hasGivenPositions = false;
            _hidden = false;
        }

        public void Hide()
        {
            _hidden = true;
            Release();
            HideLine();
        }

        public void Tick(float deltaTime)
        {
            if (!(deltaTime >= 0f) || float.IsInfinity(deltaTime))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaTime), deltaTime, "must be finite and not negative");
            }

            // 端の Transform が壊されたときなど、描く先が無い間は縄を消してソルバーも持たない。
            if (!enabled || _hidden || !TryGetEnds(out var start, out var end))
            {
                Release();
                HideLine();
                return;
            }

            if (_setting == null)
            {
                throw new InvalidOperationException($"rope '{name}' has no RopeSetting");
            }

            var distance = Vector3.Distance(start, end);
            if (!IsBuilt || _targets.Length != _setting.Spec.ParticleCount
                || _setting.Spec.NeedsRebuild(CookedEndDistance, Mathf.Max(distance, MinCookDistance)))
            {
                Build(distance);
            }

            RopeTargets.Fill(start, end, _targets);
            CollectShapes();
            _solver.Step(deltaTime, _targets, _shapes);
            if (_solver.TryCopyPositions(_positions))
            {
                Draw();
            }
        }

        private void OnDisable()
        {
            Release();
            HideLine();
        }

        private void OnDestroy()
        {
            Release();
        }

        // Inspector で設定を替えても setter を通らないので、次のフレームに縄を作り直させる。
        private void OnValidate()
        {
            Release();
        }

        private void LateUpdate()
        {
            try
            {
                Tick(Time.deltaTime);
            }
            catch (InvalidOperationException e)
            {
                // 設定の誤りは毎フレーム同じ例外になるので、一度だけ知らせて止める。
                Debug.LogError($"[Rope] {e.Message}; disabling '{name}'", this);
                enabled = false;
            }
        }

        private bool TryGetEnds(out Vector3 start, out Vector3 end)
        {
            start = _startPoint != null ? _startPoint.position : _startPosition;
            end = _endPoint != null ? _endPoint.position : _endPosition;
            return _hasGivenPositions || (_startPoint != null && _endPoint != null);
        }

        private void Build(float distance)
        {
            _setting.Validate();
            Release();
            var spec = _setting.Spec;
            var cookDistance = Mathf.Max(distance, MinCookDistance);
            var cooked = RopeCooker.Cook(spec, cookDistance);

            // 縄の太さの半分だけコライダーから離し、線の太さと当たりを揃える。
            var collision = new ClothCollisionSpec { Thickness = spec.Thickness * 0.5f };
            var solver = new ClothCpuSolver(collision);
            try
            {
                solver.Initialize(cooked, spec.Motion);
                _targets = new NativeArray<float3>(cooked.ParticleCount, Allocator.Persistent);
                _positions = new NativeArray<float3>(cooked.ParticleCount, Allocator.Persistent);
            }
            catch
            {
                solver.Dispose();
                Release();
                throw;
            }

            _solver = solver;
            CookedEndDistance = cookDistance;
            if (_linePoints.Length != cooked.ParticleCount)
            {
                _linePoints = new Vector3[cooked.ParticleCount];
            }

            var line = Line;
            line.useWorldSpace = true;
            line.startWidth = spec.Thickness;
            line.endWidth = spec.Thickness;
            line.sharedMaterial = _setting.ResolveLineMaterial();
        }

        private void CollectShapes()
        {
            _shapeList.Clear();
            foreach (var collider in Colliders)
            {
                if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy)
                {
                    _shapeList.Add(collider.GetWorldShape());
                }
            }

            if (_shapeList.Count == 0)
            {
                DisposeIfCreated(ref _shapes);
                return;
            }

            if (!_shapes.IsCreated || _shapes.Length != _shapeList.Count)
            {
                DisposeIfCreated(ref _shapes);
                _shapes = new NativeArray<ClothColliderShape>(_shapeList.Count, Allocator.Persistent);
            }

            for (var i = 0; i < _shapeList.Count; i++)
            {
                _shapes[i] = _shapeList[i];
            }
        }

        private void Draw()
        {
            for (var i = 0; i < _linePoints.Length; i++)
            {
                _linePoints[i] = _positions[i];
            }

            var line = Line;
            line.positionCount = _linePoints.Length;
            line.SetPositions(_linePoints);
            line.enabled = true;
        }

        // 壊される途中の OnDisable では LineRenderer が先に消えていることがある。
        private void HideLine()
        {
            var line = Line;
            if (line != null)
            {
                line.enabled = false;
            }
        }

        private void Release()
        {
            if (_solver != null)
            {
                _solver.Dispose();
                _solver = null;
            }

            CookedEndDistance = 0f;
            DisposeIfCreated(ref _targets);
            DisposeIfCreated(ref _positions);
            DisposeIfCreated(ref _shapes);
        }

        private static void RequireFinite(Vector3 value, string name)
        {
            if (!math.all(math.isfinite((float3)value)))
            {
                throw new ArgumentOutOfRangeException(name, value, "must be finite");
            }
        }

        private static void DisposeIfCreated<T>(ref NativeArray<T> array)
            where T : struct
        {
            if (array.IsCreated)
            {
                array.Dispose();
            }

            array = default;
        }
    }
}
