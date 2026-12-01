using System;
using Unity.Collections;
using Unity.Mathematics;

namespace GameKit.Cloth
{
    // 接触ごとの押し出しを粒子ごとに足して平均する (Jacobi)。GPU は接触を並列に解くので、Gauss-Seidel では CPU と結果がそろわない。
    internal struct ClothSelfCollision : IDisposable
    {
        [ReadOnly]
        public NativeArray<int3> Triangles;

        [ReadOnly]
        public NativeArray<int2> Edges;

        [ReadOnly]
        public NativeArray<float3> RestPositions;

        [ReadOnly]
        public NativeArray<int3> OtherTriangles;

        [ReadOnly]
        public NativeArray<int2> OtherEdges;

        [ReadOnly]
        public NativeArray<float3> OtherRestPositions;

        [ReadOnly]
        public NativeArray<float3> OtherPositions;

        public ClothSelfCollisionBvh TriangleTree;
        public ClothSelfCollisionBvh EdgeTree;
        public ClothSelfCollisionBvh OtherTriangleTree;
        public ClothSelfCollisionBvh OtherEdgeTree;
        public NativeList<float3> LeafMin;
        public NativeList<float3> LeafMax;
        public NativeList<int> Hits;
        public NativeList<ClothSelfContact> Contacts;
        public NativeArray<int4> Sums;
        public float Thickness;

        // 焼いた形 (ローカル空間) と比べる厚み。
        public float RestThickness;

        public static ClothSelfCollision Create(int3[] triangles, int2[] edges, float3[] restPositions, float thickness)
        {
            var self = new ClothSelfCollision { Thickness = thickness, RestThickness = thickness };
            try
            {
                self.Triangles = new NativeArray<int3>(triangles, Allocator.Persistent);
                self.Edges = new NativeArray<int2>(edges, Allocator.Persistent);
                self.RestPositions = new NativeArray<float3>(restPositions, Allocator.Persistent);
                self.Sums = new NativeArray<int4>(restPositions.Length, Allocator.Persistent);
                self.OtherTriangles = new NativeArray<int3>(0, Allocator.Persistent);
                self.OtherEdges = new NativeArray<int2>(0, Allocator.Persistent);
                self.OtherRestPositions = new NativeArray<float3>(0, Allocator.Persistent);
                self.OtherPositions = new NativeArray<float3>(0, Allocator.Persistent);
                self.TriangleTree = ClothSelfCollisionBvh.Create(Allocator.Persistent);
                self.EdgeTree = ClothSelfCollisionBvh.Create(Allocator.Persistent);
                self.OtherTriangleTree = ClothSelfCollisionBvh.Create(Allocator.Persistent);
                self.OtherEdgeTree = ClothSelfCollisionBvh.Create(Allocator.Persistent);
                self.LeafMin = new NativeList<float3>(Allocator.Persistent);
                self.LeafMax = new NativeList<float3>(Allocator.Persistent);
                self.Hits = new NativeList<int>(Allocator.Persistent);
                self.Contacts = new NativeList<ClothSelfContact>(Allocator.Persistent);
            }
            catch
            {
                self.Dispose();
                throw;
            }

            return self;
        }

        public bool HasOthers => OtherTriangles.IsCreated && OtherTriangles.Length > 0;

        public int ContactCount => Contacts.IsCreated ? Contacts.Length : 0;

        public void SetOthers(int3[] triangles, int2[] edges, float3[] restPositions)
        {
            Replace(ref OtherTriangles, triangles);
            Replace(ref OtherEdges, edges);
            Replace(ref OtherRestPositions, restPositions);
            Replace(ref OtherPositions, restPositions);
        }

        public void MoveOthers(NativeArray<float3> worldPositions)
        {
            NativeArray<float3>.Copy(worldPositions, OtherPositions);
        }

        // ほかの布は自分の Step の間は動かないので、木は Step の始めに一度だけ作る。
        public void BuildOtherTrees()
        {
            if (!HasOthers)
            {
                OtherTriangleTree.LeafCount = 0;
                OtherEdgeTree.LeafCount = 0;
                return;
            }

            FillTriangleLeaves(OtherTriangles, OtherPositions, OtherPositions);
            OtherTriangleTree.Build(LeafMin.AsArray(), LeafMax.AsArray());
            FillEdgeLeaves(OtherEdges, OtherPositions, OtherPositions);
            OtherEdgeTree.Build(LeafMin.AsArray(), LeafMax.AsArray());
        }

        // 反復ごとに木を作り直すと GPU の dispatch が反復の数だけ増えるので、サブステップの始めと積分した位置を囲む箱で一度だけ組を集め、反復ではその組を解く。
        public void Gather(NativeArray<float3> positions, NativeArray<float3> starts, NativeArray<float> inverseMasses)
        {
            Contacts.Clear();
            FillTriangleLeaves(Triangles, starts, positions);
            TriangleTree.Build(LeafMin.AsArray(), LeafMax.AsArray());
            FillEdgeLeaves(Edges, starts, positions);
            EdgeTree.Build(LeafMin.AsArray(), LeafMax.AsArray());

            for (var p = 0; p < positions.Length; p++)
            {
                GatherVertex(p, positions, starts, inverseMasses);
            }

            for (var e = 0; e < Edges.Length; e++)
            {
                GatherEdge(e, positions, starts, inverseMasses);
            }
        }

        public void Solve(NativeArray<float3> positions, NativeArray<float> inverseMasses)
        {
            if (Contacts.Length == 0)
            {
                return;
            }

            for (var i = 0; i < Sums.Length; i++)
            {
                Sums[i] = int4.zero;
            }

            for (var c = 0; c < Contacts.Length; c++)
            {
                Accumulate(Contacts[c], positions, inverseMasses);
            }

            for (var i = 0; i < Sums.Length; i++)
            {
                var sum = Sums[i];
                if (sum.w > 0)
                {
                    positions[i] += ClothSelfCollisionMath.Averaged(sum);
                }
            }
        }

        public void Dispose()
        {
            DisposeIfCreated(ref Triangles);
            DisposeIfCreated(ref Edges);
            DisposeIfCreated(ref RestPositions);
            DisposeIfCreated(ref OtherTriangles);
            DisposeIfCreated(ref OtherEdges);
            DisposeIfCreated(ref OtherRestPositions);
            DisposeIfCreated(ref OtherPositions);
            DisposeIfCreated(ref Sums);
            TriangleTree.Dispose();
            EdgeTree.Dispose();
            OtherTriangleTree.Dispose();
            OtherEdgeTree.Dispose();
            if (LeafMin.IsCreated)
            {
                LeafMin.Dispose();
            }

            if (LeafMax.IsCreated)
            {
                LeafMax.Dispose();
            }

            if (Hits.IsCreated)
            {
                Hits.Dispose();
            }

            if (Contacts.IsCreated)
            {
                Contacts.Dispose();
            }
        }

        private void GatherVertex(int p, NativeArray<float3> positions, NativeArray<float3> starts, NativeArray<float> w)
        {
            var start = starts[p];
            var min = math.min(start, positions[p]) - Thickness;
            var max = math.max(start, positions[p]) + Thickness;
            TriangleTree.Query(min, max, ref Hits);
            for (var h = 0; h < Hits.Length; h++)
            {
                var t = Hits[h];
                var tri = Triangles[t];
                if (tri.x == p || tri.y == p || tri.z == p)
                {
                    continue;
                }

                if (w[p] + w[tri.x] + w[tri.y] + w[tri.z] == 0f)
                {
                    continue;
                }

                if (ClothSelfCollisionMath.VertexTriangleDistance(RestPositions[p], RestPositions[tri.x], RestPositions[tri.y], RestPositions[tri.z]) < RestThickness)
                {
                    continue;
                }

                if (!ClothSelfCollisionMath.TryVertexTriangleSide(start, starts[tri.x], starts[tri.y], starts[tri.z], out var side))
                {
                    continue;
                }

                Contacts.Add(new ClothSelfContact { Kind = ClothSelfContactKind.SelfVertexTriangle, A = p, B = tri.x, C = tri.y, D = tri.z, Normal = side });
            }

            if (!HasOthers || w[p] == 0f)
            {
                return;
            }

            OtherTriangleTree.Query(min, max, ref Hits);
            for (var h = 0; h < Hits.Length; h++)
            {
                var tri = OtherTriangles[Hits[h]];
                if (ClothSelfCollisionMath.VertexTriangleDistance(
                        RestPositions[p],
                        OtherRestPositions[tri.x],
                        OtherRestPositions[tri.y],
                        OtherRestPositions[tri.z]) < RestThickness)
                {
                    continue;
                }

                if (!ClothSelfCollisionMath.TryVertexTriangleSide(start, OtherPositions[tri.x], OtherPositions[tri.y], OtherPositions[tri.z], out var side))
                {
                    continue;
                }

                Contacts.Add(new ClothSelfContact { Kind = ClothSelfContactKind.OtherVertexTriangle, A = p, B = tri.x, C = tri.y, D = tri.z, Normal = side });
            }
        }

        private void GatherEdge(int e, NativeArray<float3> positions, NativeArray<float3> starts, NativeArray<float> w)
        {
            var edge = Edges[e];
            var min = math.min(math.min(starts[edge.x], positions[edge.x]), math.min(starts[edge.y], positions[edge.y])) - Thickness;
            var max = math.max(math.max(starts[edge.x], positions[edge.x]), math.max(starts[edge.y], positions[edge.y])) + Thickness;
            EdgeTree.Query(min, max, ref Hits);
            for (var h = 0; h < Hits.Length; h++)
            {
                var f = Hits[h];
                if (f <= e)
                {
                    continue;
                }

                var other = Edges[f];
                if (edge.x == other.x || edge.x == other.y || edge.y == other.x || edge.y == other.y)
                {
                    continue;
                }

                if (w[edge.x] + w[edge.y] + w[other.x] + w[other.y] == 0f)
                {
                    continue;
                }

                if (ClothSelfCollisionMath.EdgeEdgeDistance(RestPositions[edge.x], RestPositions[edge.y], RestPositions[other.x], RestPositions[other.y]) < RestThickness)
                {
                    continue;
                }

                if (!ClothSelfCollisionMath.TryEdgeEdgeSide(starts[edge.x], starts[edge.y], starts[other.x], starts[other.y], out var side))
                {
                    continue;
                }

                Contacts.Add(new ClothSelfContact { Kind = ClothSelfContactKind.SelfEdgeEdge, A = edge.x, B = edge.y, C = other.x, D = other.y, Normal = side });
            }

            if (!HasOthers || w[edge.x] + w[edge.y] == 0f)
            {
                return;
            }

            OtherEdgeTree.Query(min, max, ref Hits);
            for (var h = 0; h < Hits.Length; h++)
            {
                var other = OtherEdges[Hits[h]];
                if (ClothSelfCollisionMath.EdgeEdgeDistance(
                        RestPositions[edge.x],
                        RestPositions[edge.y],
                        OtherRestPositions[other.x],
                        OtherRestPositions[other.y]) < RestThickness)
                {
                    continue;
                }

                if (!ClothSelfCollisionMath.TryEdgeEdgeSide(
                        starts[edge.x],
                        starts[edge.y],
                        OtherPositions[other.x],
                        OtherPositions[other.y],
                        out var side))
                {
                    continue;
                }

                Contacts.Add(new ClothSelfContact { Kind = ClothSelfContactKind.OtherEdgeEdge, A = edge.x, B = edge.y, C = other.x, D = other.y, Normal = side });
            }
        }

        private void Accumulate(ClothSelfContact contact, NativeArray<float3> positions, NativeArray<float> w)
        {
            switch (contact.Kind)
            {
                case ClothSelfContactKind.SelfVertexTriangle:
                    {
                        ClothSelfCollisionMath.SolveVertexTriangle(
                            positions[contact.A],
                            positions[contact.B],
                            positions[contact.C],
                            positions[contact.D],
                            w[contact.A],
                            w[contact.B],
                            w[contact.C],
                            w[contact.D],
                            contact.Normal,
                            Thickness,
                            out var dp,
                            out var da,
                            out var db,
                            out var dc);
                        ClothSelfCollisionMath.Add(Sums, contact.A, dp);
                        ClothSelfCollisionMath.Add(Sums, contact.B, da);
                        ClothSelfCollisionMath.Add(Sums, contact.C, db);
                        ClothSelfCollisionMath.Add(Sums, contact.D, dc);
                        break;
                    }

                case ClothSelfContactKind.SelfEdgeEdge:
                    {
                        ClothSelfCollisionMath.SolveEdgeEdge(
                            positions[contact.A],
                            positions[contact.B],
                            positions[contact.C],
                            positions[contact.D],
                            w[contact.A],
                            w[contact.B],
                            w[contact.C],
                            w[contact.D],
                            contact.Normal,
                            Thickness,
                            out var d1,
                            out var d2,
                            out var d3,
                            out var d4);
                        ClothSelfCollisionMath.Add(Sums, contact.A, d1);
                        ClothSelfCollisionMath.Add(Sums, contact.B, d2);
                        ClothSelfCollisionMath.Add(Sums, contact.C, d3);
                        ClothSelfCollisionMath.Add(Sums, contact.D, d4);
                        break;
                    }

                case ClothSelfContactKind.OtherVertexTriangle:
                    {
                        ClothSelfCollisionMath.SolveVertexTriangle(
                            positions[contact.A],
                            OtherPositions[contact.B],
                            OtherPositions[contact.C],
                            OtherPositions[contact.D],
                            w[contact.A],
                            0f,
                            0f,
                            0f,
                            contact.Normal,
                            Thickness,
                            out var dp,
                            out _,
                            out _,
                            out _);
                        ClothSelfCollisionMath.Add(Sums, contact.A, dp);
                        break;
                    }

                case ClothSelfContactKind.OtherEdgeEdge:
                    {
                        ClothSelfCollisionMath.SolveEdgeEdge(
                            positions[contact.A],
                            positions[contact.B],
                            OtherPositions[contact.C],
                            OtherPositions[contact.D],
                            w[contact.A],
                            w[contact.B],
                            0f,
                            0f,
                            contact.Normal,
                            Thickness,
                            out var d1,
                            out var d2,
                            out var d3,
                            out var d4);
                        ClothSelfCollisionMath.Add(Sums, contact.A, d1);
                        ClothSelfCollisionMath.Add(Sums, contact.B, d2);
                        break;
                    }
            }
        }

        private void FillTriangleLeaves(NativeArray<int3> triangles, NativeArray<float3> from, NativeArray<float3> to)
        {
            LeafMin.ResizeUninitialized(triangles.Length);
            LeafMax.ResizeUninitialized(triangles.Length);
            for (var t = 0; t < triangles.Length; t++)
            {
                var tri = triangles[t];
                var min = math.min(math.min(from[tri.x], from[tri.y]), from[tri.z]);
                var max = math.max(math.max(from[tri.x], from[tri.y]), from[tri.z]);
                min = math.min(min, math.min(math.min(to[tri.x], to[tri.y]), to[tri.z]));
                max = math.max(max, math.max(math.max(to[tri.x], to[tri.y]), to[tri.z]));
                LeafMin[t] = min;
                LeafMax[t] = max;
            }
        }

        private void FillEdgeLeaves(NativeArray<int2> edges, NativeArray<float3> from, NativeArray<float3> to)
        {
            LeafMin.ResizeUninitialized(edges.Length);
            LeafMax.ResizeUninitialized(edges.Length);
            for (var e = 0; e < edges.Length; e++)
            {
                var edge = edges[e];
                var min = math.min(math.min(from[edge.x], from[edge.y]), math.min(to[edge.x], to[edge.y]));
                var max = math.max(math.max(from[edge.x], from[edge.y]), math.max(to[edge.x], to[edge.y]));
                LeafMin[e] = min;
                LeafMax[e] = max;
            }
        }

        private static void Replace<T>(ref NativeArray<T> array, T[] values)
            where T : struct
        {
            DisposeIfCreated(ref array);
            array = new NativeArray<T>(values, Allocator.Persistent);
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
