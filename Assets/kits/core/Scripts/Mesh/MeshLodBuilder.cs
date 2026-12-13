using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityMesh = UnityEngine.Mesh;
using UnityObject = UnityEngine.Object;

namespace GameKit.Meshes
{
    // meshopt で LOD を作る。どの段も index だけを替え、頂点は元のメッシュと同じものを同じ並びで持つ
    // (焼いた布の位置テクスチャのように、頂点の番号で引くデータをどの段でもそのまま使うため)。
    public static class MeshLodBuilder
    {
        // meshopt が使えなければ、元のメッシュそのものを LOD0 だけにして返し、入れ方を [Mesh] の行で出す。
        public static MeshLodResult Build(UnityMesh source, MeshLodSpec spec)
        {
            if (!source)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            spec.Validate();
            var native = MeshoptLibrary.Load(spec.LibraryFolder, out var failure);
            if (native == null)
            {
                Debug.LogWarning(MeshLog.LibraryMissing(source.name, failure), source);
                return new MeshLodResult(new[] { new MeshLod(0, source, CountTriangles(source), 0f, 1f) }, failure);
            }

            return Build(source, spec, native);
        }

        public static MeshLodResult Build(UnityMesh source, MeshLodSpec spec, MeshoptNative native)
        {
            if (!source)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (native == null)
            {
                throw new ArgumentNullException(nameof(native));
            }

            spec.Validate();
            if (!source.isReadable && !Application.isEditor)
            {
                throw new ArgumentException($"'{source.name}' is not readable; turn on Read/Write in its import settings", nameof(source));
            }

            var vertexCount = source.vertexCount;
            var positions = Positions(source);
            var subMeshCount = source.subMeshCount;
            var sources = new uint[subMeshCount][];
            var allTriangles = true;
            for (var s = 0; s < subMeshCount; s++)
            {
                if (source.GetTopology(s) != MeshTopology.Triangles)
                {
                    allTriangles = false;
                    Debug.LogWarning(MeshLog.NonTriangleSubMesh(source.name, s), source);
                    continue;
                }

                sources[s] = ToUnsigned(source.GetIndices(s, true));
            }

            var levelCount = spec.Levels.Count + 1;
            var indices = new uint[levelCount][][];
            var errors = new float[levelCount];
            var ratios = new float[levelCount];
            ratios[0] = 1f;
            indices[0] = new uint[subMeshCount][];
            for (var s = 0; s < subMeshCount; s++)
            {
                if (sources[s] != null)
                {
                    indices[0][s] = Optimize(native, spec, sources[s], positions, vertexCount);
                }
            }

            var options = spec.LockBorder ? MeshoptNative.SimplifyLockBorder : 0u;
            for (var level = 1; level < levelCount; level++)
            {
                var levelSpec = spec.Levels[level - 1];
                ratios[level] = levelSpec.Ratio;
                indices[level] = new uint[subMeshCount][];
                for (var s = 0; s < subMeshCount; s++)
                {
                    if (sources[s] == null)
                    {
                        continue;
                    }

                    // 前の段からでなく元から減らすのは、段を重ねるごとに誤差が積もらないようにするため。
                    var simplified = sources[s];
                    if (simplified.Length != 0)
                    {
                        var target = TargetIndexCount(simplified.Length, levelSpec.Ratio);
                        simplified = native.Simplify(simplified, positions, target, levelSpec.MaxError, options, out var error);
                        errors[level] = Math.Max(errors[level], error);
                    }

                    indices[level][s] = Optimize(native, spec, simplified, positions, vertexCount);
                }
            }

            var shared = source;
            UnityMesh reordered = null;
            if (spec.OptimizeVertexFetch)
            {
                if (source.blendShapeCount > 0 || !allTriangles)
                {
                    Debug.LogWarning(MeshLog.VertexFetchSkipped(source.name, source.blendShapeCount > 0), source);
                }
                else
                {
                    reordered = ReorderVertices(source, native, indices, vertexCount);
                    shared = reordered;
                }
            }

            var levels = new MeshLod[levelCount];
            try
            {
                for (var level = 0; level < levelCount; level++)
                {
                    var mesh = UnityObject.Instantiate(shared);
                    mesh.name = $"{source.name}_LOD{level}";
                    var triangles = 0;
                    for (var s = 0; s < subMeshCount; s++)
                    {
                        if (indices[level][s] == null)
                        {
                            continue;
                        }

                        mesh.SetIndices(ToSigned(indices[level][s]), MeshTopology.Triangles, s, true, 0);
                        triangles += indices[level][s].Length / 3;
                    }

                    levels[level] = new MeshLod(level, mesh, triangles, errors[level], ratios[level]);
                }
            }
            catch
            {
                foreach (var lod in levels)
                {
                    if (lod != null)
                    {
                        UnityObject.DestroyImmediate(lod.Mesh);
                    }
                }

                throw;
            }
            finally
            {
                if (reordered)
                {
                    UnityObject.DestroyImmediate(reordered);
                }
            }

            return new MeshLodResult(levels, null);
        }

        public static int TargetIndexCount(int indexCount, float ratio)
        {
            if (indexCount <= 0)
            {
                return 0;
            }

            var triangles = (int)Math.Round(indexCount / 3 * (double)ratio, MidpointRounding.AwayFromZero);
            return Math.Max(1, triangles) * 3;
        }

        public static int CountTriangles(UnityMesh mesh)
        {
            if (!mesh)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            var triangles = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) == MeshTopology.Triangles)
                {
                    triangles += (int)(mesh.GetIndexCount(s) / 3);
                }
            }

            return triangles;
        }

        private static uint[] Optimize(MeshoptNative native, MeshLodSpec spec, uint[] indices, float[] positions, int vertexCount)
        {
            if (indices.Length == 0)
            {
                return indices;
            }

            var result = indices;
            if (spec.OptimizeVertexCache)
            {
                result = native.OptimizeVertexCache(result, vertexCount);
            }

            // meshopt の勧める順で、重なりの並べ替えは頂点キャッシュの並べ替えの後にかける。
            if (spec.OptimizeOverdraw)
            {
                result = native.OptimizeOverdraw(result, positions, spec.OverdrawThreshold);
            }

            return result;
        }

        // LOD0 の index で頂点の並びを決め、同じ並びをどの段にも当てて、段どうしで頂点を共有したままにする。
        private static UnityMesh ReorderVertices(UnityMesh source, MeshoptNative native, uint[][][] indices, int vertexCount)
        {
            var total = 0;
            foreach (var subMesh in indices[0])
            {
                total += subMesh.Length;
            }

            var joined = new uint[total];
            var offset = 0;
            foreach (var subMesh in indices[0])
            {
                Array.Copy(subMesh, 0, joined, offset, subMesh.Length);
                offset += subMesh.Length;
            }

            var order = native.OptimizeVertexFetchOrder(joined, vertexCount);
            var newIndexOf = new uint[vertexCount];
            for (var i = 0; i < order.Length; i++)
            {
                newIndexOf[order[i]] = (uint)i;
            }

            foreach (var level in indices)
            {
                foreach (var subMesh in level)
                {
                    for (var i = 0; i < subMesh.Length; i++)
                    {
                        subMesh[i] = newIndexOf[subMesh[i]];
                    }
                }
            }

            var reordered = new UnityMesh { name = source.name, indexFormat = source.indexFormat };
            using (var readArray = UnityMesh.AcquireReadOnlyMeshData(source))
            {
                var read = readArray[0];
                var writeArray = UnityMesh.AllocateWritableMeshData(1);
                var write = writeArray[0];
                write.SetVertexBufferParams(order.Length, source.GetVertexAttributes());
                for (var stream = 0; stream < read.vertexBufferCount; stream++)
                {
                    var stride = read.GetVertexBufferStride(stream);
                    var from = read.GetVertexData<byte>(stream);
                    var to = write.GetVertexData<byte>(stream);
                    for (var i = 0; i < order.Length; i++)
                    {
                        NativeArray<byte>.Copy(from, (int)order[i] * stride, to, i * stride, stride);
                    }
                }

                write.SetIndexBufferParams(0, source.indexFormat);
                write.subMeshCount = 0;
                UnityMesh.ApplyAndDisposeWritableMeshData(writeArray, reordered, MeshUpdateFlags.DontRecalculateBounds);
            }

            reordered.subMeshCount = source.subMeshCount;
            reordered.bindposes = source.bindposes;
            reordered.bounds = source.bounds;
            return reordered;
        }

        private static float[] Positions(UnityMesh mesh)
        {
            var vertices = new List<Vector3>(mesh.vertexCount);
            mesh.GetVertices(vertices);
            var positions = new float[vertices.Count * 3];
            for (var i = 0; i < vertices.Count; i++)
            {
                positions[(i * 3) + 0] = vertices[i].x;
                positions[(i * 3) + 1] = vertices[i].y;
                positions[(i * 3) + 2] = vertices[i].z;
            }

            return positions;
        }

        private static uint[] ToUnsigned(int[] values)
        {
            var result = new uint[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                result[i] = (uint)values[i];
            }

            return result;
        }

        private static int[] ToSigned(uint[] values)
        {
            var result = new int[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                result[i] = (int)values[i];
            }

            return result;
        }
    }
}
