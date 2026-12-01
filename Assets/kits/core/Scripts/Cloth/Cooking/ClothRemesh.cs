using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameKit.Cloth
{
    // リダクションの後、揺れる領域だけを分割・縮約・辺の反転・平滑化で作り直す (Botsch と Kobbelt の等方リメッシュ)。
    // 固定の粒子と縁の粒子は元の位置から動かさないので、固定の領域と縁の形はリダクションの結果のまま残る。
    // 動かした粒子と新しい粒子は元の粒子と位置が違うので Sources を NewParticle にし、Cooker に面への結び直しを任せる。
    public sealed class ClothRemesh : IClothReducer
    {
        public const float DefaultMinFreePin = 0.5f;
        public const float DefaultBoundaryTolerance = 0.1f;
        public const float DefaultMinNormalDot = ClothReduction.DefaultMinNormalDot;
        public const float DefaultFlipNormalDot = 0.9f;

        public static readonly ClothRemesh Instance = new ClothRemesh();

        public ClothRemesh(
            float minFreePin = DefaultMinFreePin,
            float boundaryTolerance = DefaultBoundaryTolerance,
            float minNormalDot = DefaultMinNormalDot,
            float flipNormalDot = DefaultFlipNormalDot)
        {
            if (!(minFreePin >= ClothPart.FixedWeight && minFreePin <= ClothPart.FreeWeight))
            {
                throw new ArgumentOutOfRangeException(nameof(minFreePin), minFreePin, "must be between 0 and 1");
            }

            if (!(boundaryTolerance >= 0f) || float.IsInfinity(boundaryTolerance))
            {
                throw new ArgumentOutOfRangeException(nameof(boundaryTolerance), boundaryTolerance, "must be finite and not negative");
            }

            if (!(minNormalDot >= -1f && minNormalDot <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(minNormalDot), minNormalDot, "must be between -1 and 1");
            }

            if (!(flipNormalDot >= -1f && flipNormalDot <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(flipNormalDot), flipNormalDot, "must be between -1 and 1");
            }

            MinFreePin = minFreePin;
            BoundaryTolerance = boundaryTolerance;
            MinNormalDot = minNormalDot;
            FlipNormalDot = flipNormalDot;
        }

        public float MinFreePin { get; }

        public float BoundaryTolerance { get; }

        public float MinNormalDot { get; }

        // 折り目の辺を反転すると布の形が変わるので、辺を挟む 2 枚の法線の内積がこれ以上の所だけ反転する。
        public float FlipNormalDot { get; }

        public ClothParticleMesh Reduce(ClothParticleMesh welded, ClothPart part)
        {
            if (welded == null)
            {
                throw new ArgumentNullException(nameof(welded));
            }

            if (part == null)
            {
                throw new ArgumentNullException(nameof(part));
            }

            var reduced = ClothReduction.Instance.Reduce(welded, part);
            var remesher = new Remesher(reduced, PinnedParticles(reduced, welded, part), this);
            if (!remesher.TrySetTarget(part.RemeshEdgeScale, welded))
            {
                return reduced;
            }

            for (var i = 0; i < part.RemeshIterations; i++)
            {
                remesher.Iterate();
            }

            return remesher.Build();
        }

        // ClothReduction と同じく、粒子の代表の頂点の重みで決める。
        private bool[] PinnedParticles(ClothParticleMesh reduced, ClothParticleMesh welded, ClothPart part)
        {
            var pinned = new bool[reduced.ParticleCount];
            for (var i = 0; i < pinned.Length; i++)
            {
                var particle = reduced.Sources[i];
                if (particle == ClothParticleMesh.NewParticle)
                {
                    continue;
                }

                if (particle >= welded.ParticleCount)
                {
                    throw new InvalidOperationException($"the reduction made particle {i} keep particle {particle} of {welded.ParticleCount}");
                }

                var vertex = welded.Sources[particle];
                if (vertex == ClothParticleMesh.NewParticle)
                {
                    continue;
                }

                var pin = part.PinWeightAt(vertex);
                pinned[i] = part.SimulationWeightAt(vertex) <= ClothPart.FixedWeight
                    || pin <= ClothPart.FixedWeight
                    || pin < MinFreePin;
            }

            return pinned;
        }

        private enum VertexKind
        {
            Free,
            Border,
            Pinned,
        }

        private sealed class Remesher
        {
            // 分割と縮約が互いの結果を打ち消して往復しないよう、目標の長さの 4/3 と 4/5 を境にする (Botsch と Kobbelt の値)。
            private const float _splitRatio = 4f / 3f;
            private const float _collapseRatio = 4f / 5f;
            private const int _maxSplitPasses = 16;
            private const float _sliverAreaRatio = 1e-6f;
            private const int _interiorValence = 6;
            private const int _boundaryValence = 4;

            private readonly List<Vector3> _positions = new List<Vector3>();
            private readonly List<int> _sources = new List<int>();
            private readonly List<VertexKind> _kinds = new List<VertexKind>();
            private readonly List<bool> _onBoundary = new List<bool>();
            private readonly List<bool> _vertexAlive = new List<bool>();
            private readonly List<List<int>> _vertexTriangles = new List<List<int>>();
            private readonly List<int> _triangles = new List<int>();
            private readonly List<bool> _triangleAlive = new List<bool>();
            private readonly List<int> _shared = new List<int>();
            private readonly List<int> _neighborsOfFrom = new List<int>();
            private readonly List<int> _neighborsOfTo = new List<int>();
            private readonly List<int> _boundaryNeighbors = new List<int>();
            private readonly List<int> _valenceNeighbors = new List<int>();
            private readonly ClothRemesh _settings;
            private int _aliveTriangles;
            private float _length;
            private float _splitLength;
            private float _collapseLength;
            private float _minDoubleArea;
            private SurfaceProjector _surface;

            public Remesher(ClothParticleMesh mesh, bool[] pinned, ClothRemesh settings)
            {
                _settings = settings;
                for (var i = 0; i < mesh.ParticleCount; i++)
                {
                    _positions.Add(mesh.Positions[i]);
                    _sources.Add(mesh.Sources[i]);
                    _vertexAlive.Add(true);
                    _vertexTriangles.Add(new List<int>());
                }

                for (var t = 0; t < mesh.TriangleCount; t++)
                {
                    AddTriangle(mesh.Triangles[t * 3], mesh.Triangles[t * 3 + 1], mesh.Triangles[t * 3 + 2]);
                }

                Classify(pinned);
            }

            public bool TrySetTarget(float edgeScale, ClothParticleMesh reference)
            {
                var sum = 0.0;
                var count = 0;
                foreach (var (a, b) in Edges())
                {
                    if (_kinds[a] == VertexKind.Pinned && _kinds[b] == VertexKind.Pinned)
                    {
                        continue;
                    }

                    sum += Vector3.Distance(_positions[a], _positions[b]);
                    count++;
                }

                if (count == 0 || !(sum > 0.0))
                {
                    return false;
                }

                _length = (float)(sum / count) * edgeScale;
                _splitLength = _length * _splitRatio;
                _collapseLength = _length * _collapseRatio;
                _minDoubleArea = _sliverAreaRatio * _length * _length;
                _surface = new SurfaceProjector(reference, _length);
                return true;
            }

            public void Iterate()
            {
                SplitLongEdges();
                CollapseShortEdges();
                FlipEdges();
                Smooth();
            }

            public ClothParticleMesh Build()
            {
                var map = new int[_positions.Count];
                var positions = new List<Vector3>();
                var sources = new List<int>();
                for (var v = 0; v < map.Length; v++)
                {
                    if (!_vertexAlive[v] || _vertexTriangles[v].Count == 0)
                    {
                        map[v] = ClothParticleMesh.NewParticle;
                        continue;
                    }

                    map[v] = positions.Count;
                    positions.Add(_positions[v]);
                    sources.Add(_sources[v]);
                }

                var triangles = new List<int>(_aliveTriangles * 3);
                for (var t = 0; t < _triangleAlive.Count; t++)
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

            // 3 枚以上に挟まれた辺や縁が分かれた粒子は、周りの向きを決められないので固定と同じく触らない。
            private void Classify(bool[] pinned)
            {
                var edgeCounts = new Dictionary<(int, int), int>();
                var irregular = new bool[_positions.Count];
                for (var t = 0; t < _triangleAlive.Count; t++)
                {
                    var a = _triangles[t * 3];
                    var b = _triangles[t * 3 + 1];
                    var c = _triangles[t * 3 + 2];
                    if (a == b || b == c || c == a)
                    {
                        irregular[a] = true;
                        irregular[b] = true;
                        irregular[c] = true;
                        continue;
                    }

                    for (var corner = 0; corner < 3; corner++)
                    {
                        var key = EdgeKey(_triangles[t * 3 + corner], _triangles[t * 3 + (corner + 1) % 3]);
                        edgeCounts.TryGetValue(key, out var count);
                        edgeCounts[key] = count + 1;
                    }
                }

                var boundaryEdges = new int[_positions.Count];
                foreach (var pair in edgeCounts)
                {
                    var (a, b) = pair.Key;
                    if (pair.Value == 1)
                    {
                        boundaryEdges[a]++;
                        boundaryEdges[b]++;
                    }
                    else if (pair.Value > 2)
                    {
                        irregular[a] = true;
                        irregular[b] = true;
                    }
                }

                for (var v = 0; v < _positions.Count; v++)
                {
                    var onBoundary = boundaryEdges[v] > 0;
                    _onBoundary.Add(onBoundary);
                    if (pinned[v] || irregular[v] || _vertexTriangles[v].Count == 0 || (onBoundary && boundaryEdges[v] != 2))
                    {
                        _kinds.Add(VertexKind.Pinned);
                    }
                    else
                    {
                        _kinds.Add(onBoundary ? VertexKind.Border : VertexKind.Free);
                    }
                }
            }

            private void SplitLongEdges()
            {
                for (var pass = 0; pass < _maxSplitPasses; pass++)
                {
                    var split = false;
                    foreach (var (a, b) in Edges())
                    {
                        if (_kinds[a] == VertexKind.Pinned && _kinds[b] == VertexKind.Pinned)
                        {
                            continue;
                        }

                        if (Vector3.Distance(_positions[a], _positions[b]) > _splitLength && TrySplit(a, b))
                        {
                            split = true;
                        }
                    }

                    if (!split)
                    {
                        return;
                    }
                }
            }

            private bool TrySplit(int a, int b)
            {
                SharedTriangles(a, b, _shared);
                if (_shared.Count == 0 || _shared.Count > 2)
                {
                    return false;
                }

                // 縁の辺の中点は縁の折れ線の上に乗るので、縁の形を変えずに縁の粒子として足せる。
                var alongBoundary = _shared.Count == 1;
                var middle = AddVertex(
                    (_positions[a] + _positions[b]) * 0.5f,
                    alongBoundary ? VertexKind.Border : VertexKind.Free,
                    alongBoundary);
                foreach (var t in _shared.ToArray())
                {
                    AddTriangle(
                        Replace(_triangles[t * 3], a, middle),
                        Replace(_triangles[t * 3 + 1], a, middle),
                        Replace(_triangles[t * 3 + 2], a, middle));
                    ReplaceCorner(t, b, middle);
                }

                return true;
            }

            private void CollapseShortEdges()
            {
                foreach (var (a, b) in Edges())
                {
                    if (!_vertexAlive[a] || !_vertexAlive[b])
                    {
                        continue;
                    }

                    if (Vector3.Distance(_positions[a], _positions[b]) >= _collapseLength)
                    {
                        continue;
                    }

                    if (!TryCollapse(a, b))
                    {
                        TryCollapse(b, a);
                    }
                }
            }

            private bool TryCollapse(int from, int to)
            {
                var kind = _kinds[from];
                if (kind == VertexKind.Pinned)
                {
                    return false;
                }

                SharedTriangles(from, to, _shared);
                if (_shared.Count == 0 || _shared.Count > 2 || _aliveTriangles - _shared.Count < 1)
                {
                    return false;
                }

                // 縁の粒子は縁に沿ってだけ縮め、内側の粒子は縁の辺を縮めない。どちらも縁が内側へ食い込むのを防ぐ。
                var alongBoundary = _shared.Count == 1;
                if ((kind == VertexKind.Border) != alongBoundary)
                {
                    return false;
                }

                var moveTo = kind == VertexKind.Free && _kinds[to] == VertexKind.Free;
                var target = moveTo ? (_positions[from] + _positions[to]) * 0.5f : _positions[to];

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

                if (common != _shared.Count)
                {
                    return false;
                }

                foreach (var t in _shared)
                {
                    if (_vertexTriangles[Opposite(t, from, to)].Count <= 1)
                    {
                        return false;
                    }
                }

                if (kind == VertexKind.Border)
                {
                    var previous = OtherBoundaryNeighbor(from, to);
                    if (previous < 0
                        || DistanceToSegment(_positions[from], _positions[previous], target) > _settings.BoundaryTolerance * _length)
                    {
                        return false;
                    }
                }

                // 縮めた後の辺が分割の長さを超えると、次の分割でまた割られて往復する。
                foreach (var neighbor in _neighborsOfFrom)
                {
                    if (neighbor != to && Vector3.Distance(_positions[neighbor], target) > _splitLength)
                    {
                        return false;
                    }
                }

                if (moveTo)
                {
                    foreach (var neighbor in _neighborsOfTo)
                    {
                        if (neighbor != from && Vector3.Distance(_positions[neighbor], target) > _splitLength)
                        {
                            return false;
                        }
                    }
                }

                foreach (var t in _vertexTriangles[from])
                {
                    if (!Contains(t, to) && FlipsWhenMoved(t, from, moveTo ? to : -1, target))
                    {
                        return false;
                    }
                }

                if (moveTo)
                {
                    foreach (var t in _vertexTriangles[to])
                    {
                        if (!Contains(t, from) && FlipsWhenMoved(t, to, -1, target))
                        {
                            return false;
                        }
                    }
                }

                Collapse(from, to);
                if (moveTo)
                {
                    SetPosition(to, target);
                }

                return true;
            }

            private void Collapse(int from, int to)
            {
                foreach (var t in _vertexTriangles[from].ToArray())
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
                                _vertexTriangles[particle].Remove(t);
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

                    _vertexTriangles[to].Add(t);
                }

                _vertexTriangles[from].Clear();
                _vertexAlive[from] = false;
            }

            private void FlipEdges()
            {
                foreach (var (a, b) in Edges())
                {
                    TryFlip(a, b);
                }
            }

            private bool TryFlip(int a, int b)
            {
                if (_kinds[a] == VertexKind.Pinned && _kinds[b] == VertexKind.Pinned)
                {
                    return false;
                }

                SharedTriangles(a, b, _shared);
                if (_shared.Count != 2)
                {
                    return false;
                }

                var first = _shared[0];
                var second = _shared[1];
                if (!Follows(first, a, b))
                {
                    (a, b) = (b, a);
                }

                // 向きの揃っていない 2 枚は、反転した後の向きを決められない。
                if (!Follows(first, a, b) || !Follows(second, b, a))
                {
                    return false;
                }

                var c = Opposite(first, a, b);
                var d = Opposite(second, a, b);
                if (c == d)
                {
                    return false;
                }

                CollectNeighbors(c, _neighborsOfFrom);
                if (_neighborsOfFrom.Contains(d))
                {
                    return false;
                }

                var valenceA = Valence(a);
                var valenceB = Valence(b);
                if (valenceA <= MinValence(a) || valenceB <= MinValence(b))
                {
                    return false;
                }

                var valenceC = Valence(c);
                var valenceD = Valence(d);
                var before = Square(valenceA - TargetValence(a)) + Square(valenceB - TargetValence(b))
                    + Square(valenceC - TargetValence(c)) + Square(valenceD - TargetValence(d));
                var after = Square(valenceA - 1 - TargetValence(a)) + Square(valenceB - 1 - TargetValence(b))
                    + Square(valenceC + 1 - TargetValence(c)) + Square(valenceD + 1 - TargetValence(d));
                if (after >= before)
                {
                    return false;
                }

                var pa = _positions[a];
                var pb = _positions[b];
                var pc = _positions[c];
                var pd = _positions[d];
                var normalFirst = ClothVertexBinder.NormalOf(pa, pb, pc);
                var normalSecond = ClothVertexBinder.NormalOf(pb, pa, pd);
                if (Vector3.Dot(normalFirst, normalSecond) < _settings.FlipNormalDot)
                {
                    return false;
                }

                var crossFirst = Vector3.Cross(pd - pa, pc - pa);
                var crossSecond = Vector3.Cross(pb - pd, pc - pd);
                if (crossFirst.magnitude <= _minDoubleArea || crossSecond.magnitude <= _minDoubleArea)
                {
                    return false;
                }

                var average = (normalFirst + normalSecond).normalized;
                var flippedFirst = crossFirst.normalized;
                var flippedSecond = crossSecond.normalized;
                if (Vector3.Dot(flippedFirst, flippedSecond) < _settings.MinNormalDot
                    || Vector3.Dot(flippedFirst, average) < _settings.MinNormalDot
                    || Vector3.Dot(flippedSecond, average) < _settings.MinNormalDot)
                {
                    return false;
                }

                SetTriangle(first, a, d, c);
                SetTriangle(second, d, b, c);
                _vertexTriangles[a].Remove(second);
                _vertexTriangles[b].Remove(first);
                _vertexTriangles[c].Add(second);
                _vertexTriangles[d].Add(first);
                return true;
            }

            // 隣の重心へ面に沿ってだけ寄せ、元の面へ投影し直して、布の形を変えずに粒子の間隔を揃える。
            private void Smooth()
            {
                for (var v = 0; v < _positions.Count; v++)
                {
                    if (!_vertexAlive[v] || _kinds[v] != VertexKind.Free)
                    {
                        continue;
                    }

                    CollectNeighbors(v, _neighborsOfFrom);
                    if (_neighborsOfFrom.Count == 0)
                    {
                        continue;
                    }

                    var centroid = Vector3.zero;
                    foreach (var neighbor in _neighborsOfFrom)
                    {
                        centroid += _positions[neighbor];
                    }

                    centroid /= _neighborsOfFrom.Count;
                    var normal = Vector3.zero;
                    foreach (var t in _vertexTriangles[v])
                    {
                        var a = _positions[_triangles[t * 3]];
                        normal += Vector3.Cross(_positions[_triangles[t * 3 + 1]] - a, _positions[_triangles[t * 3 + 2]] - a);
                    }

                    if (normal.sqrMagnitude <= 0f)
                    {
                        continue;
                    }

                    normal.Normalize();
                    var position = _positions[v];
                    var tangential = centroid + normal * Vector3.Dot(normal, position - centroid);
                    var projected = _surface.Closest(tangential, Vector3.Distance(tangential, position) + _length);

                    var flips = false;
                    foreach (var t in _vertexTriangles[v])
                    {
                        if (FlipsWhenMoved(t, v, -1, projected))
                        {
                            flips = true;
                            break;
                        }
                    }

                    if (!flips)
                    {
                        SetPosition(v, projected);
                    }
                }
            }

            private bool FlipsWhenMoved(int triangle, int moved, int alsoMoved, Vector3 target)
            {
                var a = _triangles[triangle * 3];
                var b = _triangles[triangle * 3 + 1];
                var c = _triangles[triangle * 3 + 2];
                var pa = _positions[a];
                var pb = _positions[b];
                var pc = _positions[c];
                var ma = a == moved || a == alsoMoved ? target : pa;
                var mb = b == moved || b == alsoMoved ? target : pb;
                var mc = c == moved || c == alsoMoved ? target : pc;

                var after = Vector3.Cross(mb - ma, mc - ma);
                var afterLength = after.magnitude;
                if (afterLength <= _minDoubleArea)
                {
                    return true;
                }

                var before = Vector3.Cross(pb - pa, pc - pa);
                var beforeLength = before.magnitude;
                if (beforeLength <= 0f)
                {
                    return false;
                }

                return Vector3.Dot(before / beforeLength, after / afterLength) < _settings.MinNormalDot;
            }

            private void SetPosition(int vertex, Vector3 position)
            {
                var current = _positions[vertex];
                if (current.x == position.x && current.y == position.y && current.z == position.z)
                {
                    return;
                }

                _positions[vertex] = position;
                _sources[vertex] = ClothParticleMesh.NewParticle;
            }

            private int AddVertex(Vector3 position, VertexKind kind, bool onBoundary)
            {
                _positions.Add(position);
                _sources.Add(ClothParticleMesh.NewParticle);
                _kinds.Add(kind);
                _onBoundary.Add(onBoundary);
                _vertexAlive.Add(true);
                _vertexTriangles.Add(new List<int>());
                return _positions.Count - 1;
            }

            private void AddTriangle(int a, int b, int c)
            {
                var t = _triangleAlive.Count;
                _triangles.Add(a);
                _triangles.Add(b);
                _triangles.Add(c);
                _triangleAlive.Add(true);
                _aliveTriangles++;
                _vertexTriangles[a].Add(t);
                if (b != a)
                {
                    _vertexTriangles[b].Add(t);
                }

                if (c != a && c != b)
                {
                    _vertexTriangles[c].Add(t);
                }
            }

            private void ReplaceCorner(int triangle, int from, int to)
            {
                for (var corner = 0; corner < 3; corner++)
                {
                    if (_triangles[triangle * 3 + corner] == from)
                    {
                        _triangles[triangle * 3 + corner] = to;
                    }
                }

                _vertexTriangles[from].Remove(triangle);
                _vertexTriangles[to].Add(triangle);
            }

            private void SetTriangle(int triangle, int a, int b, int c)
            {
                _triangles[triangle * 3] = a;
                _triangles[triangle * 3 + 1] = b;
                _triangles[triangle * 3 + 2] = c;
            }

            // 辺を三角形の並びで初めて出てきた順に返し、同じ入力から同じ順で処理されるようにする。
            private List<(int, int)> Edges()
            {
                var seen = new HashSet<(int, int)>();
                var edges = new List<(int, int)>();
                for (var t = 0; t < _triangleAlive.Count; t++)
                {
                    if (!_triangleAlive[t])
                    {
                        continue;
                    }

                    for (var corner = 0; corner < 3; corner++)
                    {
                        var a = _triangles[t * 3 + corner];
                        var b = _triangles[t * 3 + (corner + 1) % 3];
                        if (a == b)
                        {
                            continue;
                        }

                        var key = EdgeKey(a, b);
                        if (seen.Add(key))
                        {
                            edges.Add(key);
                        }
                    }
                }

                return edges;
            }

            private void SharedTriangles(int a, int b, List<int> into)
            {
                into.Clear();
                foreach (var t in _vertexTriangles[a])
                {
                    if (Contains(t, b))
                    {
                        into.Add(t);
                    }
                }
            }

            private int SharedCount(int a, int b)
            {
                var count = 0;
                foreach (var t in _vertexTriangles[a])
                {
                    if (Contains(t, b))
                    {
                        count++;
                    }
                }

                return count;
            }

            private int OtherBoundaryNeighbor(int vertex, int except)
            {
                CollectNeighbors(vertex, _boundaryNeighbors);
                foreach (var neighbor in _boundaryNeighbors)
                {
                    if (neighbor != except && SharedCount(vertex, neighbor) == 1)
                    {
                        return neighbor;
                    }
                }

                return -1;
            }

            // HashSet の列挙順に頼らず、三角形の並びで決まる順に隣を集める。
            private void CollectNeighbors(int vertex, List<int> into)
            {
                into.Clear();
                foreach (var t in _vertexTriangles[vertex])
                {
                    for (var corner = 0; corner < 3; corner++)
                    {
                        var other = _triangles[t * 3 + corner];
                        if (other != vertex && !into.Contains(other))
                        {
                            into.Add(other);
                        }
                    }
                }
            }

            private int Valence(int vertex)
            {
                CollectNeighbors(vertex, _valenceNeighbors);
                return _valenceNeighbors.Count;
            }

            private int TargetValence(int vertex)
            {
                return _onBoundary[vertex] ? _boundaryValence : _interiorValence;
            }

            // 反転で隣が 1 つ減っても面が潰れないだけの隣を残す。
            private int MinValence(int vertex)
            {
                return _onBoundary[vertex] ? 2 : 3;
            }

            private bool Follows(int triangle, int a, int b)
            {
                for (var corner = 0; corner < 3; corner++)
                {
                    if (_triangles[triangle * 3 + corner] == a && _triangles[triangle * 3 + (corner + 1) % 3] == b)
                    {
                        return true;
                    }
                }

                return false;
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

            private static int Replace(int particle, int from, int to)
            {
                return particle == from ? to : particle;
            }

            private static int Square(int value)
            {
                return value * value;
            }

            private static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
            {
                var ab = b - a;
                var lengthSqr = ab.sqrMagnitude;
                if (lengthSqr <= 0f)
                {
                    return Vector3.Distance(point, a);
                }

                var along = Mathf.Clamp01(Vector3.Dot(point - a, ab) / lengthSqr);
                return Vector3.Distance(point, a + ab * along);
            }

            private static (int, int) EdgeKey(int a, int b)
            {
                return a < b ? (a, b) : (b, a);
            }
        }

        // 平滑化で面から浮いた粒子を、溶接後の元の面へ戻す。粒子ごとに全三角形を見ると大きなメッシュで遅いので、升で絞る。
        private sealed class SurfaceProjector
        {
            // 大きな三角形が升を埋め尽くさないよう、升は最も大きい三角形の幅のこの割合より小さくしない。
            private const float _largestTriangleShare = 0.25f;
            private const float _minimumCellSize = 1e-6f;

            private readonly List<Vector3> _corners = new List<Vector3>();
            private readonly Dictionary<Vector3Int, List<int>> _cells = new Dictionary<Vector3Int, List<int>>();
            private readonly float _cellSize;

            public SurfaceProjector(ClothParticleMesh mesh, float cellSize)
            {
                var largest = 0f;
                for (var t = 0; t < mesh.TriangleCount; t++)
                {
                    var a = mesh.Positions[mesh.Triangles[t * 3]];
                    var b = mesh.Positions[mesh.Triangles[t * 3 + 1]];
                    var c = mesh.Positions[mesh.Triangles[t * 3 + 2]];
                    if (Vector3.Cross(b - a, c - a).sqrMagnitude <= 0f)
                    {
                        continue;
                    }

                    _corners.Add(a);
                    _corners.Add(b);
                    _corners.Add(c);
                    var size = Vector3.Max(a, Vector3.Max(b, c)) - Vector3.Min(a, Vector3.Min(b, c));
                    largest = Mathf.Max(largest, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
                }

                _cellSize = Mathf.Max(Mathf.Max(cellSize, largest * _largestTriangleShare), _minimumCellSize);
                for (var t = 0; t < _corners.Count / 3; t++)
                {
                    var a = _corners[t * 3];
                    var b = _corners[t * 3 + 1];
                    var c = _corners[t * 3 + 2];
                    var min = Cell(Vector3.Min(a, Vector3.Min(b, c)));
                    var max = Cell(Vector3.Max(a, Vector3.Max(b, c)));
                    for (var x = min.x; x <= max.x; x++)
                    {
                        for (var y = min.y; y <= max.y; y++)
                        {
                            for (var z = min.z; z <= max.z; z++)
                            {
                                var key = new Vector3Int(x, y, z);
                                if (!_cells.TryGetValue(key, out var list))
                                {
                                    list = new List<int>();
                                    _cells.Add(key, list);
                                }

                                list.Add(t);
                            }
                        }
                    }
                }
            }

            // radius の内に面があれば升だけで最も近い点が決まる。見つからなければ全部の三角形を見る。
            public Vector3 Closest(Vector3 point, float radius)
            {
                if (_corners.Count == 0)
                {
                    return point;
                }

                var reach = Vector3.one * radius;
                var min = Cell(point - reach);
                var max = Cell(point + reach);
                var cellCount = (long)(max.x - min.x + 1) * (max.y - min.y + 1) * (max.z - min.z + 1);
                var best = point;
                var bestSqr = float.PositiveInfinity;
                if (cellCount <= _cells.Count)
                {
                    for (var x = min.x; x <= max.x; x++)
                    {
                        for (var y = min.y; y <= max.y; y++)
                        {
                            for (var z = min.z; z <= max.z; z++)
                            {
                                if (!_cells.TryGetValue(new Vector3Int(x, y, z), out var list))
                                {
                                    continue;
                                }

                                foreach (var t in list)
                                {
                                    Consider(t, point, ref best, ref bestSqr);
                                }
                            }
                        }
                    }

                    if (bestSqr <= radius * radius)
                    {
                        return best;
                    }
                }

                for (var t = 0; t < _corners.Count / 3; t++)
                {
                    Consider(t, point, ref best, ref bestSqr);
                }

                return best;
            }

            private void Consider(int triangle, Vector3 point, ref Vector3 best, ref float bestSqr)
            {
                var closest = ClothVertexBinder.ClosestPointOnTriangle(
                    point,
                    _corners[triangle * 3],
                    _corners[triangle * 3 + 1],
                    _corners[triangle * 3 + 2]);
                var distanceSqr = (closest - point).sqrMagnitude;
                if (distanceSqr < bestSqr)
                {
                    best = closest;
                    bestSqr = distanceSqr;
                }
            }

            private Vector3Int Cell(Vector3 point)
            {
                return new Vector3Int(
                    Mathf.FloorToInt(point.x / _cellSize),
                    Mathf.FloorToInt(point.y / _cellSize),
                    Mathf.FloorToInt(point.z / _cellSize));
            }
        }
    }
}
