using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    // 辺 (u, v) を v の位置へ縮める half-edge collapse で粒子を減らす。残る粒子は元の位置のままなので、
    // 残った粒子に乗る描画頂点は静止姿勢をそのまま再現でき、消えた粒子の頂点だけを Cooker が面へ結び直せばよい。
    public sealed class ClothReduction : IClothReducer
    {
        public const float DefaultBoundaryWeight = 1000f;
        public const float DefaultMinNormalDot = 0.2f;
        public const int MinParticleCount = 3;

        public static readonly ClothReduction Instance = new ClothReduction();

        public ClothReduction(float boundaryWeight = DefaultBoundaryWeight, float minNormalDot = DefaultMinNormalDot)
        {
            if (!(boundaryWeight >= 0f) || float.IsInfinity(boundaryWeight))
            {
                throw new ArgumentOutOfRangeException(nameof(boundaryWeight), boundaryWeight, "must be finite and not negative");
            }

            if (!(minNormalDot >= -1f && minNormalDot <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(minNormalDot), minNormalDot, "must be between -1 and 1");
            }

            BoundaryWeight = boundaryWeight;
            MinNormalDot = minNormalDot;
        }

        public float BoundaryWeight { get; }

        public float MinNormalDot { get; }

        public static ClothReduction For(ClothPart part)
        {
            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            return new ClothReduction(part.ReductionBoundaryWeight, part.ReductionMinNormalDot);
        }

        public static int TargetCount(int particleCount, float ratio)
        {
            if (particleCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(particleCount), particleCount, "must not be negative");
            }

            if (!(ratio > 0f && ratio <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(ratio), ratio, "must be above 0 and at most 1");
            }

            var target = Mathf.RoundToInt(particleCount * ratio);
            return Mathf.Clamp(target, Mathf.Min(MinParticleCount, particleCount), particleCount);
        }

        public ClothParticleMesh Reduce(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
        {
            CheckInput(welded, weldedPins, part);
            var target = TargetCount(welded.ParticleCount, part.ReductionRatio);
            var collapser = new Collapser(welded, FixedParticles(weldedPins), BoundaryWeight, MinNormalDot);
            collapser.Run(target);
            return collapser.Build();
        }

        internal static void CheckInput(ClothParticleMesh welded, IReadOnlyList<float> weldedPins, ClothPart part)
        {
            if (welded == null)
            {
                throw new ArgumentNullException(nameof(welded));
            }

            if (weldedPins == null)
            {
                throw new ArgumentNullException(nameof(weldedPins));
            }

            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            if (weldedPins.Count != welded.ParticleCount)
            {
                throw new ArgumentException($"{weldedPins.Count} pin weights for {welded.ParticleCount} particles", nameof(weldedPins));
            }
        }

        private static bool[] FixedParticles(IReadOnlyList<float> weldedPins)
        {
            var isFixed = new bool[weldedPins.Count];
            for (var i = 0; i < isFixed.Length; i++)
            {
                isFixed[i] = weldedPins[i] <= ClothPart.FixedWeight;
            }

            return isFixed;
        }

        private struct Quadric
        {
            private double _xx, _xy, _xz, _xw, _yy, _yz, _yw, _zz, _zw, _ww;

            public static Quadric FromPlane(Vector3 normal, Vector3 point, double weight)
            {
                double a = normal.x, b = normal.y, c = normal.z;
                var d = -(a * point.x + b * point.y + c * point.z);
                return new Quadric
                {
                    _xx = weight * a * a,
                    _xy = weight * a * b,
                    _xz = weight * a * c,
                    _xw = weight * a * d,
                    _yy = weight * b * b,
                    _yz = weight * b * c,
                    _yw = weight * b * d,
                    _zz = weight * c * c,
                    _zw = weight * c * d,
                    _ww = weight * d * d,
                };
            }

            public void Add(Quadric other)
            {
                _xx += other._xx;
                _xy += other._xy;
                _xz += other._xz;
                _xw += other._xw;
                _yy += other._yy;
                _yz += other._yz;
                _yw += other._yw;
                _zz += other._zz;
                _zw += other._zw;
                _ww += other._ww;
            }

            public double Error(Vector3 p)
            {
                double x = p.x, y = p.y, z = p.z;
                var error = _xx * x * x + 2.0 * _xy * x * y + 2.0 * _xz * x * z + 2.0 * _xw * x
                    + _yy * y * y + 2.0 * _yz * y * z + 2.0 * _yw * y
                    + _zz * z * z + 2.0 * _zw * z
                    + _ww;
                // 丸めで負になると縮約の順が入力の誤差で入れ替わるので、0 で止める。
                return Math.Max(0.0, error);
            }
        }

        private readonly struct Candidate
        {
            public Candidate(int tier, double cost, int from, int to, int fromVersion, int toVersion)
            {
                Tier = tier;
                Cost = cost;
                From = from;
                To = to;
                FromVersion = fromVersion;
                ToVersion = toVersion;
            }

            public int Tier { get; }

            public double Cost { get; }

            public int From { get; }

            public int To { get; }

            public int FromVersion { get; }

            public int ToVersion { get; }

            // 同じコストの辺でも縮める順が入力だけで決まるよう、粒子の添字まで比べる。
            public bool IsBefore(Candidate other)
            {
                if (Tier != other.Tier)
                {
                    return Tier < other.Tier;
                }

                if (Cost != other.Cost)
                {
                    return Cost < other.Cost;
                }

                if (From != other.From)
                {
                    return From < other.From;
                }

                return To < other.To;
            }
        }

        // .NET Standard 2.1 には PriorityQueue が無いので、二分ヒープを持つ。
        private sealed class CandidateHeap
        {
            private readonly List<Candidate> _items = new List<Candidate>();

            public int Count => _items.Count;

            public void Push(Candidate candidate)
            {
                _items.Add(candidate);
                var i = _items.Count - 1;
                while (i > 0)
                {
                    var parent = (i - 1) / 2;
                    if (!_items[i].IsBefore(_items[parent]))
                    {
                        break;
                    }

                    (_items[i], _items[parent]) = (_items[parent], _items[i]);
                    i = parent;
                }
            }

            public Candidate Pop()
            {
                var top = _items[0];
                var last = _items.Count - 1;
                _items[0] = _items[last];
                _items.RemoveAt(last);
                var i = 0;
                while (true)
                {
                    var left = i * 2 + 1;
                    if (left >= _items.Count)
                    {
                        break;
                    }

                    var right = left + 1;
                    var smaller = right < _items.Count && _items[right].IsBefore(_items[left]) ? right : left;
                    if (!_items[smaller].IsBefore(_items[i]))
                    {
                        break;
                    }

                    (_items[i], _items[smaller]) = (_items[smaller], _items[i]);
                    i = smaller;
                }

                return top;
            }
        }

        private sealed class Collapser
        {
            private const int _ordinaryTier = 0;
            private const int _featureTier = 1;

            private readonly IReadOnlyList<Vector3> _positions;
            private readonly int[] _triangles;
            private readonly bool[] _triangleAlive;
            private readonly List<int>[] _particleTriangles;
            private readonly bool[] _particleAlive;
            private readonly int[] _versions;
            private readonly bool[] _fixed;
            private readonly bool[] _openEdge;
            private readonly bool[] _pinBorder;
            private readonly Quadric[] _quadrics;
            private readonly float _minNormalDot;
            private readonly CandidateHeap _heap = new CandidateHeap();
            private readonly HashSet<int> _neighborsOfFrom = new HashSet<int>();
            private readonly HashSet<int> _neighborsOfTo = new HashSet<int>();
            private int _aliveParticles;
            private int _aliveTriangles;

            public Collapser(ClothParticleMesh mesh, bool[] isFixed, float boundaryWeight, float minNormalDot)
            {
                var count = mesh.ParticleCount;
                _positions = mesh.Positions;
                _triangles = new int[mesh.Triangles.Count];
                for (var i = 0; i < _triangles.Length; i++)
                {
                    _triangles[i] = mesh.Triangles[i];
                }

                _triangleAlive = new bool[mesh.TriangleCount];
                _particleTriangles = new List<int>[count];
                _particleAlive = new bool[count];
                _versions = new int[count];
                _fixed = isFixed;
                _openEdge = new bool[count];
                _pinBorder = new bool[count];
                _quadrics = new Quadric[count];
                _minNormalDot = minNormalDot;
                _aliveParticles = count;
                _aliveTriangles = _triangleAlive.Length;

                for (var i = 0; i < count; i++)
                {
                    _particleTriangles[i] = new List<int>();
                    _particleAlive[i] = true;
                }

                for (var t = 0; t < _triangleAlive.Length; t++)
                {
                    _triangleAlive[t] = true;
                    for (var corner = 0; corner < 3; corner++)
                    {
                        _particleTriangles[_triangles[t * 3 + corner]].Add(t);
                    }
                }

                var edgeTriangles = EdgeTriangles();
                MarkFeatures(edgeTriangles);
                BuildQuadrics(edgeTriangles, boundaryWeight);
            }

            public void Run(int target)
            {
                for (var particle = 0; particle < _particleAlive.Length; particle++)
                {
                    PushEdgesFrom(particle);
                }

                while (_aliveParticles > target && _heap.Count > 0)
                {
                    var candidate = _heap.Pop();
                    var from = candidate.From;
                    var to = candidate.To;
                    if (!_particleAlive[from] || !_particleAlive[to]
                        || _versions[from] != candidate.FromVersion || _versions[to] != candidate.ToVersion)
                    {
                        continue;
                    }

                    if (CanCollapse(from, to))
                    {
                        Collapse(from, to);
                    }
                }
            }

            public ClothParticleMesh Build()
            {
                var map = new int[_particleAlive.Length];
                var positions = new List<Vector3>(_aliveParticles);
                var sources = new List<int>(_aliveParticles);
                for (var i = 0; i < map.Length; i++)
                {
                    if (!_particleAlive[i])
                    {
                        map[i] = ClothParticleMesh.NewParticle;
                        continue;
                    }

                    map[i] = positions.Count;
                    positions.Add(_positions[i]);
                    sources.Add(i);
                }

                var triangles = new List<int>(_aliveTriangles * 3);
                for (var t = 0; t < _triangleAlive.Length; t++)
                {
                    if (!_triangleAlive[t])
                    {
                        continue;
                    }

                    for (var corner = 0; corner < 3; corner++)
                    {
                        triangles.Add(map[_triangles[t * 3 + corner]]);
                    }
                }

                return new ClothParticleMesh(positions, triangles, sources);
            }

            private Dictionary<(int, int), List<int>> EdgeTriangles()
            {
                var edges = new Dictionary<(int, int), List<int>>();
                for (var t = 0; t < _triangleAlive.Length; t++)
                {
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var key = EdgeKey(_triangles[t * 3 + corner], _triangles[t * 3 + (corner + 1) % 3]);
                        if (!edges.TryGetValue(key, out var list))
                        {
                            list = new List<int>(2);
                            edges.Add(key, list);
                        }

                        list.Add(t);
                    }
                }

                return edges;
            }

            private void MarkFeatures(Dictionary<(int, int), List<int>> edgeTriangles)
            {
                foreach (var pair in edgeTriangles)
                {
                    var (a, b) = pair.Key;
                    if (pair.Value.Count == 1)
                    {
                        _openEdge[a] = true;
                        _openEdge[b] = true;
                    }

                    if (_fixed[a] != _fixed[b])
                    {
                        _pinBorder[a] = true;
                        _pinBorder[b] = true;
                    }
                }
            }

            // 平らな所の縁や Pin の境目は面の誤差だけでは動かしても 0 になるので、線に沿って面に垂直な平面を重く足す。
            private void BuildQuadrics(Dictionary<(int, int), List<int>> edgeTriangles, float boundaryWeight)
            {
                for (var t = 0; t < _triangleAlive.Length; t++)
                {
                    var a = _triangles[t * 3];
                    var b = _triangles[t * 3 + 1];
                    var c = _triangles[t * 3 + 2];
                    var cross = Vector3.Cross(_positions[b] - _positions[a], _positions[c] - _positions[a]);
                    var length = cross.magnitude;
                    if (length <= 0f)
                    {
                        continue;
                    }

                    var plane = Quadric.FromPlane(cross / length, _positions[a], length * 0.5);
                    _quadrics[a].Add(plane);
                    _quadrics[b].Add(plane);
                    _quadrics[c].Add(plane);
                }

                if (boundaryWeight <= 0f)
                {
                    return;
                }

                foreach (var pair in edgeTriangles)
                {
                    var (a, b) = pair.Key;
                    var alongOpenEdge = pair.Value.Count == 1;
                    var alongPinBorder = _pinBorder[a] && _pinBorder[b] && _fixed[a] == _fixed[b];
                    if (!alongOpenEdge && !alongPinBorder)
                    {
                        continue;
                    }

                    var edge = _positions[b] - _positions[a];
                    foreach (var t in pair.Value)
                    {
                        var normal = ClothVertexBinder.NormalOf(
                            _positions[_triangles[t * 3]],
                            _positions[_triangles[t * 3 + 1]],
                            _positions[_triangles[t * 3 + 2]]);
                        var side = Vector3.Cross(edge, normal);
                        var length = side.magnitude;
                        if (length <= 0f)
                        {
                            continue;
                        }

                        var plane = Quadric.FromPlane(side / length, _positions[a], (double)boundaryWeight * edge.sqrMagnitude);
                        _quadrics[a].Add(plane);
                        _quadrics[b].Add(plane);
                    }
                }
            }

            private bool IsFeature(int particle)
            {
                return _openEdge[particle] || _pinBorder[particle];
            }

            // 粒子ごとに変わらない条件はここで落とし、周りの形で変わる条件は取り出した時に CanCollapse で見る。
            private bool MayEverCollapse(int from, int to)
            {
                if (_fixed[from] != _fixed[to])
                {
                    return false;
                }

                if (_openEdge[from] && !_openEdge[to])
                {
                    return false;
                }

                return !_pinBorder[from] || _pinBorder[to];
            }

            private void PushEdgesFrom(int particle)
            {
                CollectNeighbors(particle, _neighborsOfFrom);
                foreach (var neighbor in _neighborsOfFrom)
                {
                    Push(particle, neighbor);
                }
            }

            private void Push(int from, int to)
            {
                if (!MayEverCollapse(from, to))
                {
                    return;
                }

                var quadric = _quadrics[from];
                quadric.Add(_quadrics[to]);
                var tier = IsFeature(from) ? _featureTier : _ordinaryTier;
                _heap.Push(new Candidate(tier, quadric.Error(_positions[to]), from, to, _versions[from], _versions[to]));
            }

            private bool CanCollapse(int from, int to)
            {
                var shared = 0;
                foreach (var t in _particleTriangles[from])
                {
                    if (Contains(t, to))
                    {
                        shared++;
                    }
                }

                if (shared == 0 || shared > 2 || _aliveTriangles - shared < 1)
                {
                    return false;
                }

                if (_openEdge[from] && shared != 1)
                {
                    return false;
                }

                // 両端に共通する隣が、辺を挟む三角形の向かいの粒子以外にあると、縮めた後に辺が 3 枚以上の面に挟まれる。
                CollectNeighbors(from, _neighborsOfFrom);
                CollectNeighbors(to, _neighborsOfTo);
                var common = 0;
                foreach (var neighbor in _neighborsOfFrom)
                {
                    if (_neighborsOfTo.Contains(neighbor))
                    {
                        common++;
                    }
                }

                if (common != shared)
                {
                    return false;
                }

                foreach (var t in _particleTriangles[from])
                {
                    if (Contains(t, to))
                    {
                        var opposite = Opposite(t, from, to);
                        if (_particleTriangles[opposite].Count <= 1)
                        {
                            return false;
                        }

                        continue;
                    }

                    if (Flips(t, from, to))
                    {
                        return false;
                    }
                }

                return true;
            }

            private bool Flips(int triangle, int from, int to)
            {
                var a = _triangles[triangle * 3];
                var b = _triangles[triangle * 3 + 1];
                var c = _triangles[triangle * 3 + 2];
                var pa = _positions[a];
                var pb = _positions[b];
                var pc = _positions[c];
                var ma = a == from ? _positions[to] : pa;
                var mb = b == from ? _positions[to] : pb;
                var mc = c == from ? _positions[to] : pc;

                var after = Vector3.Cross(mb - ma, mc - ma);
                var afterLength = after.magnitude;
                if (afterLength <= 0f)
                {
                    return true;
                }

                var before = Vector3.Cross(pb - pa, pc - pa);
                var beforeLength = before.magnitude;
                if (beforeLength <= 0f)
                {
                    return false;
                }

                return Vector3.Dot(before / beforeLength, after / afterLength) < _minNormalDot;
            }

            private void Collapse(int from, int to)
            {
                var triangles = _particleTriangles[from].ToArray();
                foreach (var t in triangles)
                {
                    if (Contains(t, to))
                    {
                        _triangleAlive[t] = false;
                        _aliveTriangles--;
                        for (var corner = 0; corner < 3; corner++)
                        {
                            var particle = _triangles[t * 3 + corner];
                            if (particle != from)
                            {
                                _particleTriangles[particle].Remove(t);
                            }
                        }

                        continue;
                    }

                    for (var corner = 0; corner < 3; corner++)
                    {
                        if (_triangles[t * 3 + corner] == from)
                        {
                            _triangles[t * 3 + corner] = to;
                        }
                    }

                    _particleTriangles[to].Add(t);
                }

                _particleTriangles[from].Clear();
                _particleAlive[from] = false;
                _aliveParticles--;
                _quadrics[to].Add(_quadrics[from]);

                // 縮めた先と隣の周りの形が変わるので、そこに触れる辺を古い候補ごと入れ直す。
                var touched = new List<int> { to };
                CollectNeighbors(to, _neighborsOfTo);
                touched.AddRange(_neighborsOfTo);
                foreach (var particle in touched)
                {
                    _versions[particle]++;
                }

                foreach (var particle in touched)
                {
                    CollectNeighbors(particle, _neighborsOfTo);
                    foreach (var neighbor in _neighborsOfTo)
                    {
                        Push(particle, neighbor);
                        Push(neighbor, particle);
                    }
                }
            }

            private void CollectNeighbors(int particle, HashSet<int> into)
            {
                into.Clear();
                foreach (var t in _particleTriangles[particle])
                {
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var other = _triangles[t * 3 + corner];
                        if (other != particle)
                        {
                            into.Add(other);
                        }
                    }
                }
            }

            private bool Contains(int triangle, int particle)
            {
                return _triangles[triangle * 3] == particle
                    || _triangles[triangle * 3 + 1] == particle
                    || _triangles[triangle * 3 + 2] == particle;
            }

            private int Opposite(int triangle, int a, int b)
            {
                for (var corner = 0; corner < 3; corner++)
                {
                    var particle = _triangles[triangle * 3 + corner];
                    if (particle != a && particle != b)
                    {
                        return particle;
                    }
                }

                throw new InvalidOperationException($"triangle {triangle} has no third particle");
            }

            private static (int, int) EdgeKey(int a, int b)
            {
                return a < b ? (a, b) : (b, a);
            }
        }
    }
}
