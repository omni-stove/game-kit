using System;
using System.Collections.Generic;
using GameKit.World;
using Unity.Mathematics;
using UnityEngine;

namespace GameKit.Cloth
{
    public sealed class ClothGeometryImageLayout : IClothTexelLayout
    {
        public const int DefaultUvChannel = 0;
        public const int MaxUvChannel = 7;
        public const int DefaultMaxTextureSize = 4096;
        public const float DefaultSeamDistance = 1e-5f;
        public const int DefaultMaxShiftTexels = 2;
        public const float DefaultMaxTexelsPerVertex = 4f;

        // 1 回で大きくしすぎると余白が増えて圧縮が効かなくなり、小さすぎると試す回数が増える間を取った倍率。
        private const double GrowthFactor = 1.25;

        // 格子の UV を数えた面積は float の誤差でわずかに 1 を超えることがあり、そのまま切り上げると 1 列余計に増えるので差し引く。
        private const double SizeEpsilon = 1e-3;

        // UV の幅が 0 の向きでも割り算で無限にならないよう、幅だけはこれより小さくしない。
        private const double MinimumSpan = 1e-9;

        // 面積が UV の外接矩形に比べてこれより小さいメッシュは、float の誤差で 0 にならなかっただけの潰れた UV と見なす。
        private const double MinimumCoverage = 1e-9;

        // 距離 0 でも同じ位置の頂点は同じ升に落とせるよう、升の大きさだけは 0 にしない。
        private const float MinimumCellSize = 1e-6f;

        private static readonly int[] NeighborOffsets = { -1, 0, 1 };

        private readonly int _uvChannel;
        private readonly int _maxTextureSize;
        private readonly float _seamDistance;
        private readonly int _maxShiftTexels;
        private readonly float _maxTexelsPerVertex;

        public ClothGeometryImageLayout(
            int uvChannel = DefaultUvChannel,
            int maxTextureSize = DefaultMaxTextureSize,
            float seamDistance = DefaultSeamDistance,
            int maxShiftTexels = DefaultMaxShiftTexels,
            float maxTexelsPerVertex = DefaultMaxTexelsPerVertex)
        {
            if (uvChannel < 0 || uvChannel > MaxUvChannel)
            {
                throw new ArgumentOutOfRangeException(nameof(uvChannel), uvChannel, $"must be between 0 and {MaxUvChannel}");
            }

            if (maxTextureSize < 1 || maxTextureSize > ClothLinearTexelLayout.MaxTextureSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxTextureSize), maxTextureSize, $"must be between 1 and {ClothLinearTexelLayout.MaxTextureSize}");
            }

            if (!(seamDistance >= 0f) || float.IsInfinity(seamDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(seamDistance), seamDistance, "must be finite and not negative");
            }

            if (maxShiftTexels < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxShiftTexels), maxShiftTexels, "must not be negative");
            }

            if (!(maxTexelsPerVertex >= 1f) || float.IsInfinity(maxTexelsPerVertex))
            {
                throw new ArgumentOutOfRangeException(nameof(maxTexelsPerVertex), maxTexelsPerVertex, "must be finite and at least 1");
            }

            _uvChannel = uvChannel;
            _maxTextureSize = maxTextureSize;
            _seamDistance = seamDistance;
            _maxShiftTexels = maxShiftTexels;
            _maxTexelsPerVertex = maxTexelsPerVertex;
        }

        public ClothTexelLayoutKind Kind => ClothTexelLayoutKind.GeometryImage;

        public int UvChannel => _uvChannel;

        public int MaxTextureSize => _maxTextureSize;

        public float SeamDistance => _seamDistance;

        public int MaxShiftTexels => _maxShiftTexels;

        public float MaxTexelsPerVertex => _maxTexelsPerVertex;

        public ClothTexelPlacement Place(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (!mesh.isReadable)
            {
                throw new ArgumentException($"mesh {mesh.name} is not readable", nameof(mesh));
            }

            var vertexCount = mesh.vertexCount;
            if (vertexCount < 1)
            {
                throw new ArgumentException($"mesh {mesh.name} has no vertices", nameof(mesh));
            }

            var uvs = new List<Vector2>(vertexCount);
            mesh.GetUVs(_uvChannel, uvs);
            if (uvs.Count != vertexCount)
            {
                throw new ArgumentException($"mesh {mesh.name} has no UVs in channel {_uvChannel}", nameof(mesh));
            }

            var triangles = new List<int>();
            var indices = new List<int>();
            for (var subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) != MeshTopology.Triangles)
                {
                    continue;
                }

                mesh.GetIndices(indices, subMesh);
                triangles.AddRange(indices);
            }

            return Place(mesh.vertices, uvs, triangles);
        }

        public ClothTexelPlacement Place(IReadOnlyList<Vector3> positions, IReadOnlyList<Vector2> uvs, IReadOnlyList<int> triangles)
        {
            CheckInput(positions, uvs, triangles);

            var groupOf = GroupByPosition(positions, uvs, out var groupUvs);
            var groupCount = groupUvs.Count;

            var min = new double2(double.MaxValue, double.MaxValue);
            var max = new double2(double.MinValue, double.MinValue);
            foreach (var uv in groupUvs)
            {
                min = math.min(min, uv);
                max = math.max(max, uv);
            }

            var span = math.max(max - min, new double2(MinimumSpan, MinimumSpan));
            var area = UvArea(uvs, triangles);
            var allMin = new double2(double.MaxValue, double.MaxValue);
            var allMax = new double2(double.MinValue, double.MinValue);
            foreach (var uv in uvs)
            {
                allMin = math.min(allMin, new double2(uv.x, uv.y));
                allMax = math.max(allMax, new double2(uv.x, uv.y));
            }

            var allSpan = allMax - allMin;
            if (!(area > 0.0) || area < allSpan.x * allSpan.y * MinimumCoverage)
            {
                throw new ArgumentException($"the UVs of {uvs.Count} vertices cover no area", nameof(uvs));
            }

            if ((long)groupCount > (long)_maxTextureSize * _maxTextureSize)
            {
                throw new ArgumentException(
                    $"{groupCount} distinct positions do not fit a {_maxTextureSize}x{_maxTextureSize} texture", nameof(positions));
            }

            var density = Math.Sqrt(groupCount / area);
            var previous = new int2(-1, -1);
            int2[] bestTexels = null;
            var bestSize = int2.zero;

            // 大きくし続けると余白ばかりになって圧縮が効かなくなるので、余白の上限に届いたらずれが残ってもその手前の並びで止める。
            while (true)
            {
                var size = SizeFor(density, span, groupCount);
                density *= GrowthFactor;
                if (size.Equals(previous))
                {
                    continue;
                }

                var tooLarge = size.x > _maxTextureSize || size.y > _maxTextureSize;
                var tooSparse = (long)size.x * size.y > groupCount * (double)_maxTexelsPerVertex;
                if (bestTexels != null && (tooLarge || tooSparse))
                {
                    break;
                }

                if (tooLarge)
                {
                    // 外接矩形が細長いと、テクセルの総数は足りても長い辺だけが上限を超えるので、上限に収めて詰め直す。
                    size = math.min(size, new int2(_maxTextureSize, _maxTextureSize));
                    if ((long)size.x * size.y < groupCount)
                    {
                        throw new ArgumentException(
                            $"{groupCount} distinct positions do not fit a {_maxTextureSize}x{_maxTextureSize} texture", nameof(positions));
                    }
                }

                previous = size;
                bestTexels = Assign(groupUvs, min, span, size, out var shift);
                bestSize = size;
                if (shift <= _maxShiftTexels || tooLarge)
                {
                    break;
                }
            }

            var texels = new int2[positions.Count];
            for (var vertex = 0; vertex < texels.Length; vertex++)
            {
                texels[vertex] = bestTexels[groupOf[vertex]];
            }

            return new ClothTexelPlacement(bestSize.x, bestSize.y, texels, Dilate(bestTexels, bestSize));
        }

        private static void CheckInput(IReadOnlyList<Vector3> positions, IReadOnlyList<Vector2> uvs, IReadOnlyList<int> triangles)
        {
            if (positions == null)
            {
                throw new ArgumentNullException(nameof(positions));
            }

            if (uvs == null)
            {
                throw new ArgumentNullException(nameof(uvs));
            }

            if (triangles == null)
            {
                throw new ArgumentNullException(nameof(triangles));
            }

            if (positions.Count < 1)
            {
                throw new ArgumentException("there are no vertices", nameof(positions));
            }

            if (uvs.Count != positions.Count)
            {
                throw new ArgumentException($"{uvs.Count} UVs for {positions.Count} vertices", nameof(uvs));
            }

            if (triangles.Count % 3 != 0)
            {
                throw new ArgumentException($"{triangles.Count} triangle indices are not a multiple of 3", nameof(triangles));
            }

            for (var i = 0; i < positions.Count; i++)
            {
                var p = positions[i];
                if (!WorldGeometry.IsFinite(p.x) || !WorldGeometry.IsFinite(p.y) || !WorldGeometry.IsFinite(p.z))
                {
                    throw new ArgumentException($"vertex {i} is at {p}", nameof(positions));
                }

                var uv = uvs[i];
                if (!WorldGeometry.IsFinite(uv.x) || !WorldGeometry.IsFinite(uv.y))
                {
                    throw new ArgumentException($"vertex {i} has UV {uv}", nameof(uvs));
                }
            }

            for (var i = 0; i < triangles.Count; i++)
            {
                var vertex = triangles[i];
                if (vertex < 0 || vertex >= positions.Count)
                {
                    throw new ArgumentException($"triangle index {i} points at vertex {vertex} of {positions.Count}", nameof(triangles));
                }
            }
        }

        // 縫い目の両側は位置が同じで UV だけが違うので、位置でまとめて同じテクセルに置き、圧縮しても両側がずれて隙間が開かないようにする。
        // 頂点の添字の小さい順に見るので、まとまりの並びと代表の UV は入力だけで決まる。
        private int[] GroupByPosition(IReadOnlyList<Vector3> positions, IReadOnlyList<Vector2> uvs, out List<double2> groupUvs)
        {
            var cellSize = Mathf.Max(_seamDistance, MinimumCellSize);
            var distanceSqr = _seamDistance * _seamDistance;
            var cells = new Dictionary<(long, long, long), List<int>>();
            var groupPositions = new List<Vector3>();
            groupUvs = new List<double2>();
            var groupOf = new int[positions.Count];
            for (var vertex = 0; vertex < positions.Count; vertex++)
            {
                var position = positions[vertex];
                var cell = CellOf(position, cellSize);
                var group = FindNearby(cells, cell, groupPositions, position, distanceSqr);
                if (group < 0)
                {
                    group = groupPositions.Count;
                    groupPositions.Add(position);
                    groupUvs.Add(new double2(uvs[vertex].x, uvs[vertex].y));
                    if (!cells.TryGetValue(cell, out var members))
                    {
                        members = new List<int>();
                        cells.Add(cell, members);
                    }

                    members.Add(group);
                }

                groupOf[vertex] = group;
            }

            return groupOf;
        }

        private static int FindNearby(
            Dictionary<(long, long, long), List<int>> cells,
            (long X, long Y, long Z) cell,
            List<Vector3> groupPositions,
            Vector3 position,
            float distanceSqr)
        {
            var found = -1;
            foreach (var dx in NeighborOffsets)
            {
                foreach (var dy in NeighborOffsets)
                {
                    foreach (var dz in NeighborOffsets)
                    {
                        if (!cells.TryGetValue((cell.X + dx, cell.Y + dy, cell.Z + dz), out var members))
                        {
                            continue;
                        }

                        foreach (var group in members)
                        {
                            if ((groupPositions[group] - position).sqrMagnitude <= distanceSqr && (found < 0 || group < found))
                            {
                                found = group;
                            }
                        }
                    }
                }
            }

            return found;
        }

        private static (long, long, long) CellOf(Vector3 position, float cellSize)
        {
            return (
                (long)Math.Floor((double)position.x / cellSize),
                (long)Math.Floor((double)position.y / cellSize),
                (long)Math.Floor((double)position.z / cellSize));
        }

        private static double UvArea(IReadOnlyList<Vector2> uvs, IReadOnlyList<int> triangles)
        {
            var area = 0.0;
            for (var i = 0; i < triangles.Count; i += 3)
            {
                var a = uvs[triangles[i]];
                var b = uvs[triangles[i + 1]];
                var c = uvs[triangles[i + 2]];
                var cross = ((double)b.x - a.x) * ((double)c.y - a.y) - ((double)b.y - a.y) * ((double)c.x - a.x);
                area += Math.Abs(cross) * 0.5;
            }

            return area;
        }

        private static int2 SizeFor(double density, double2 span, int count)
        {
            var width = Side(span.x * density);
            var height = Side(span.y * density);

            // 縫い目でまとめた代表の UV は面積を数えた UV より狭く収まることがあり、そのときは足りない分を縦横の比を保って足す。
            while (width * height < count)
            {
                if (width * span.y <= height * span.x)
                {
                    width++;
                }
                else
                {
                    height++;
                }
            }

            return new int2((int)Math.Min(width, int.MaxValue), (int)Math.Min(height, int.MaxValue));
        }

        // 拡大を繰り返して密度が大きくなっても long へ変えるときにあふれないよう、int の上限で止める。
        private static long Side(double texels)
        {
            var side = Math.Ceiling(texels - SizeEpsilon);
            if (double.IsNaN(side) || side < 1.0)
            {
                return 1;
            }

            return side >= int.MaxValue ? int.MaxValue : (long)side;
        }

        private static int2[] Assign(List<double2> groupUvs, double2 min, double2 span, int2 size, out int maxShift)
        {
            var occupied = new bool[size.x * size.y];
            var texels = new int2[groupUvs.Count];
            maxShift = 0;
            for (var group = 0; group < groupUvs.Count; group++)
            {
                var desired = TexelOf(groupUvs[group], min, span, size);
                var index = desired.y * size.x + desired.x;
                if (occupied[index])
                {
                    index = NearestFree(occupied, size, desired);
                    var placed = new int2(index % size.x, index / size.x);
                    var shift = math.abs(placed - desired);
                    maxShift = Math.Max(maxShift, Math.Max(shift.x, shift.y));
                }

                occupied[index] = true;
                texels[group] = new int2(index % size.x, index / size.x);
            }

            return texels;
        }

        private static int2 TexelOf(double2 uv, double2 min, double2 span, int2 size)
        {
            var t = (uv - min) / span;
            var x = size.x == 1 ? 0 : (int)Math.Round(t.x * (size.x - 1), MidpointRounding.AwayFromZero);
            var y = size.y == 1 ? 0 : (int)Math.Round(t.y * (size.y - 1), MidpointRounding.AwayFromZero);
            return new int2(Math.Min(Math.Max(x, 0), size.x - 1), Math.Min(Math.Max(y, 0), size.y - 1));
        }

        // 同じ距離のテクセルが複数あれば行の若い方、同じ行なら列の若い方を選び、結果を入力だけで決める。
        private static int NearestFree(bool[] occupied, int2 size, int2 center)
        {
            var best = -1;
            var bestDistance = long.MaxValue;
            var reach = Math.Max(size.x, size.y);
            for (var r = 1; r <= reach; r++)
            {
                // 輪 r のテクセルは中心から少なくとも r 離れているので、見つけた距離より遠い輪は見なくてよい。
                if (best >= 0 && (long)r * r > bestDistance)
                {
                    break;
                }

                for (var dy = -r; dy <= r; dy++)
                {
                    var y = center.y + dy;
                    if (y < 0 || y >= size.y)
                    {
                        continue;
                    }

                    var step = dy == -r || dy == r ? 1 : 2 * r;
                    for (var dx = -r; dx <= r; dx += step)
                    {
                        var x = center.x + dx;
                        if (x < 0 || x >= size.x)
                        {
                            continue;
                        }

                        var index = y * size.x + x;
                        if (occupied[index])
                        {
                            continue;
                        }

                        var distance = (long)dx * dx + (long)dy * dy;
                        if (distance < bestDistance || (distance == bestDistance && index < best))
                        {
                            best = index;
                            bestDistance = distance;
                        }
                    }
                }
            }

            if (best < 0)
            {
                throw new InvalidOperationException($"no free texel is left in {size.x}x{size.y}");
            }

            return best;
        }

        // ライトマップの dilation と同じく、空きテクセルには一番近い使われているテクセルの値を写すよう、8 近傍で広げる。
        private static ClothTexelFill[] Dilate(int2[] used, int2 size)
        {
            var source = new int[size.x * size.y];
            for (var i = 0; i < source.Length; i++)
            {
                source[i] = -1;
            }

            var queue = new Queue<int>();
            foreach (var texel in used)
            {
                var index = texel.y * size.x + texel.x;
                if (source[index] < 0)
                {
                    source[index] = index;
                    queue.Enqueue(index);
                }
            }

            var usedCount = queue.Count;
            while (queue.Count > 0)
            {
                var index = queue.Dequeue();
                var x = index % size.x;
                var y = index / size.x;
                foreach (var dy in NeighborOffsets)
                {
                    foreach (var dx in NeighborOffsets)
                    {
                        var nx = x + dx;
                        var ny = y + dy;
                        if (nx < 0 || nx >= size.x || ny < 0 || ny >= size.y)
                        {
                            continue;
                        }

                        var neighbor = ny * size.x + nx;
                        if (source[neighbor] >= 0)
                        {
                            continue;
                        }

                        source[neighbor] = source[index];
                        queue.Enqueue(neighbor);
                    }
                }
            }

            var fills = new ClothTexelFill[source.Length - usedCount];
            var f = 0;
            for (var index = 0; index < source.Length; index++)
            {
                if (source[index] == index)
                {
                    continue;
                }

                var from = source[index];
                fills[f++] = new ClothTexelFill(
                    new int2(index % size.x, index / size.x),
                    new int2(from % size.x, from / size.x));
            }

            return fills;
        }
    }
}
