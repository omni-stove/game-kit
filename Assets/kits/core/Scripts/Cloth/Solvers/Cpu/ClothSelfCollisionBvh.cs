using System;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    // GPU と同じ LBVH (Morton 符号の順に並べた葉から Karras の方法で節を作る) を CPU でも作る。
    // 木の形が違っても重なる組は同じなので、どちらで探しても見つかる接触はそろう。
    // 節の番号は 0 〜 葉の数 - 2 が内側の節、その後ろが葉。根はいつも 0 番。
    public struct ClothSelfCollisionBvh : IDisposable
    {
        // GPU のスレッドが持てる配列の大きさに合わせる。Morton 符号と番号を合わせた 64 bit の鍵では木はこれより深くならない。
        public const int MaxStackDepth = 64;
        public const float MinSceneExtent = 1e-6f;

        public NativeList<ulong> Keys;
        public NativeList<int> Left;
        public NativeList<int> Right;
        public NativeList<int> Parents;
        public NativeList<int> Visits;
        public NativeList<int> LeafPrimitives;
        public NativeList<float3> NodeMin;
        public NativeList<float3> NodeMax;
        public int LeafCount;

        public static ClothSelfCollisionBvh Create(Allocator allocator)
        {
            return new ClothSelfCollisionBvh
            {
                Keys = new NativeList<ulong>(allocator),
                Left = new NativeList<int>(allocator),
                Right = new NativeList<int>(allocator),
                Parents = new NativeList<int>(allocator),
                Visits = new NativeList<int>(allocator),
                LeafPrimitives = new NativeList<int>(allocator),
                NodeMin = new NativeList<float3>(allocator),
                NodeMax = new NativeList<float3>(allocator),
            };
        }

        public bool IsCreated => Keys.IsCreated;

        public void Dispose()
        {
            if (Keys.IsCreated)
            {
                Keys.Dispose();
                Left.Dispose();
                Right.Dispose();
                Parents.Dispose();
                Visits.Dispose();
                LeafPrimitives.Dispose();
                NodeMin.Dispose();
                NodeMax.Dispose();
            }

            LeafCount = 0;
        }

        public void Build(NativeArray<float3> leafMin, NativeArray<float3> leafMax)
        {
            var n = leafMin.Length;
            LeafCount = n;
            if (n == 0)
            {
                return;
            }

            var firstLeaf = n - 1;
            var nodeCount = 2 * n - 1;
            Keys.ResizeUninitialized(n);
            Left.ResizeUninitialized(math.max(1, n - 1));
            Right.ResizeUninitialized(math.max(1, n - 1));
            Visits.ResizeUninitialized(math.max(1, n - 1));
            Parents.ResizeUninitialized(nodeCount);
            LeafPrimitives.ResizeUninitialized(n);
            NodeMin.ResizeUninitialized(nodeCount);
            NodeMax.ResizeUninitialized(nodeCount);

            var sceneMin = leafMin[0];
            var sceneMax = leafMax[0];
            for (var i = 1; i < n; i++)
            {
                sceneMin = math.min(sceneMin, leafMin[i]);
                sceneMax = math.max(sceneMax, leafMax[i]);
            }

            var extent = math.max(sceneMax - sceneMin, MinSceneExtent);
            for (var i = 0; i < n; i++)
            {
                var center = (leafMin[i] + leafMax[i]) * 0.5f;
                Keys[i] = ((ulong)Morton(center, sceneMin, extent) << 32) | (uint)i;
            }

            Keys.AsArray().Sort();
            for (var k = 0; k < n; k++)
            {
                var primitive = (int)(Keys[k] & 0xFFFFFFFFUL);
                LeafPrimitives[k] = primitive;
                NodeMin[firstLeaf + k] = leafMin[primitive];
                NodeMax[firstLeaf + k] = leafMax[primitive];
            }

            Parents[0] = -1;
            for (var i = 0; i < n - 1; i++)
            {
                BuildInternal(i, n);
                Visits[i] = 0;
            }

            // GPU では葉から根へ同時に登り、2 番目に着いたスレッドが節を囲む。CPU も同じ登り方で囲み、節の箱を GPU とそろえる。
            for (var k = 0; k < n; k++)
            {
                var node = firstLeaf + k;
                while (node != 0)
                {
                    var parent = Parents[node];
                    var visits = Visits[parent];
                    Visits[parent] = visits + 1;
                    if (visits == 0)
                    {
                        break;
                    }

                    NodeMin[parent] = math.min(NodeMin[Left[parent]], NodeMin[Right[parent]]);
                    NodeMax[parent] = math.max(NodeMax[Left[parent]], NodeMax[Right[parent]]);
                    node = parent;
                }
            }
        }

        public void Query(float3 min, float3 max, ref NativeList<int> hits)
        {
            hits.Clear();
            if (LeafCount == 0)
            {
                return;
            }

            var firstLeaf = LeafCount - 1;
            var stack = new FixedList512Bytes<int>();
            stack.Add(0);
            while (stack.Length > 0)
            {
                var node = stack[stack.Length - 1];
                stack.RemoveAt(stack.Length - 1);
                if (math.any(NodeMax[node] < min) || math.any(NodeMin[node] > max))
                {
                    continue;
                }

                if (node >= firstLeaf)
                {
                    hits.Add(LeafPrimitives[node - firstLeaf]);
                    continue;
                }

                if (stack.Length + 2 <= MaxStackDepth)
                {
                    stack.Add(Left[node]);
                    stack.Add(Right[node]);
                }
            }
        }

        public static uint Morton(float3 center, float3 sceneMin, float3 extent)
        {
            var unit = math.saturate((center - sceneMin) / extent);
            var cell = math.min((uint3)(unit * 1024f), new uint3(1023u));
            return (Spread(cell.x) << 2) | (Spread(cell.y) << 1) | Spread(cell.z);
        }

        private static uint Spread(uint v)
        {
            v = (v * 0x00010001u) & 0xFF0000FFu;
            v = (v * 0x00000101u) & 0x0F00F00Fu;
            v = (v * 0x00000011u) & 0xC30C30C3u;
            v = (v * 0x00000005u) & 0x49249249u;
            return v;
        }

        private int Delta(int i, int j, int n)
        {
            if (j < 0 || j >= n)
            {
                return -1;
            }

            return math.lzcnt(Keys[i] ^ Keys[j]);
        }

        private void BuildInternal(int i, int n)
        {
            var firstLeaf = n - 1;
            var direction = Delta(i, i + 1, n) - Delta(i, i - 1, n) >= 0 ? 1 : -1;
            var minDelta = Delta(i, i - direction, n);
            var maxLength = 2;
            while (Delta(i, i + maxLength * direction, n) > minDelta)
            {
                maxLength *= 2;
            }

            var length = 0;
            for (var t = maxLength / 2; t >= 1; t /= 2)
            {
                if (Delta(i, i + (length + t) * direction, n) > minDelta)
                {
                    length += t;
                }
            }

            var j = i + length * direction;
            var nodeDelta = Delta(i, j, n);
            var split = 0;
            var step = length;
            do
            {
                step = (step + 1) >> 1;
                if (Delta(i, i + (split + step) * direction, n) > nodeDelta)
                {
                    split += step;
                }
            }
            while (step > 1);

            var gamma = i + split * direction + math.min(direction, 0);
            var left = math.min(i, j) == gamma ? firstLeaf + gamma : gamma;
            var right = math.max(i, j) == gamma + 1 ? firstLeaf + gamma + 1 : gamma + 1;
            Left[i] = left;
            Right[i] = right;
            Parents[left] = i;
            Parents[right] = i;
        }
    }
}
