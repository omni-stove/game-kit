using System;
using UnityEngine;

namespace GameKit.Cloth.Tests
{
    public static class ClothTestMeshes
    {
        public const int BoneCount = 2;
        public const int DefaultPlaneColumns = 8;
        public const int DefaultPlaneRows = 8;
        public const float DefaultPlaneWidth = 1f;
        public const float DefaultPlaneHeight = 1f;
        public const int DefaultSkirtSegments = 16;
        public const int DefaultSkirtRings = 6;
        public const float DefaultSkirtTopRadius = 0.15f;
        public const float DefaultSkirtBottomRadius = 0.35f;
        public const float DefaultSkirtHeight = 0.5f;

        public static Mesh CreatePlane(
            int columns = DefaultPlaneColumns,
            int rows = DefaultPlaneRows,
            float width = DefaultPlaneWidth,
            float height = DefaultPlaneHeight)
        {
            CheckGrid(columns, rows, height);
            var stride = columns + 1;
            var vertices = new Vector3[stride * (rows + 1)];
            var uvs = new Vector2[vertices.Length];
            for (var row = 0; row <= rows; row++)
            {
                for (var column = 0; column <= columns; column++)
                {
                    var u = (float)column / columns;
                    var v = (float)row / rows;
                    vertices[row * stride + column] = new Vector3((u - 0.5f) * width, -v * height, 0f);
                    uvs[row * stride + column] = new Vector2(u, 1f - v);
                }
            }

            var triangles = new int[columns * rows * 6];
            var t = 0;
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var a = row * stride + column;
                    var b = a + 1;
                    var c = a + stride;
                    var d = c + 1;
                    t = Quad(triangles, t, a, b, d, c);
                }
            }

            return Build("ClothTestPlane", vertices, uvs, triangles, rows, stride, height);
        }

        // 円錐台の側面。縫い目の列 (column 0 と column segments) は同じ位置に別の頂点として置き、実際のメッシュの UV の継ぎ目を真似る。
        public static Mesh CreateSkirt(
            int segments = DefaultSkirtSegments,
            int rings = DefaultSkirtRings,
            float topRadius = DefaultSkirtTopRadius,
            float bottomRadius = DefaultSkirtBottomRadius,
            float height = DefaultSkirtHeight)
        {
            if (segments < 3)
            {
                throw new ArgumentOutOfRangeException(nameof(segments), segments, "a skirt needs at least 3 segments");
            }

            CheckGrid(segments, rings, height);
            if (!(topRadius > 0f) || !(bottomRadius > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(topRadius), "both radii must be positive");
            }

            var stride = segments + 1;
            var vertices = new Vector3[stride * (rings + 1)];
            var uvs = new Vector2[vertices.Length];
            for (var ring = 0; ring <= rings; ring++)
            {
                var v = (float)ring / rings;
                var radius = Mathf.Lerp(topRadius, bottomRadius, v);
                for (var column = 0; column <= segments; column++)
                {
                    var u = (float)column / segments;
                    var angle = u * 2f * Mathf.PI;
                    vertices[ring * stride + column] = new Vector3(Mathf.Sin(angle) * radius, -v * height, Mathf.Cos(angle) * radius);
                    uvs[ring * stride + column] = new Vector2(u, 1f - v);
                }
            }

            var triangles = new int[segments * rings * 6];
            var t = 0;
            for (var ring = 0; ring < rings; ring++)
            {
                for (var column = 0; column < segments; column++)
                {
                    var a = ring * stride + column;
                    var b = a + 1;
                    var c = a + stride;
                    var d = c + 1;
                    t = Quad(triangles, t, b, a, c, d);
                }
            }

            return Build("ClothTestSkirt", vertices, uvs, triangles, rings, stride, height);
        }

        public static int VertexIndex(int row, int column, int columns)
        {
            return row * (columns + 1) + column;
        }

        public static float LowerBoneWeightAtRow(int row, int rows)
        {
            return (float)row / rows;
        }

        public static ClothTestRig CreateRig(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            var root = new GameObject("ClothTestRig");
            var bones = new Transform[mesh.bindposes.Length];
            for (var i = 0; i < bones.Length; i++)
            {
                var bone = new GameObject("Bone" + i).transform;
                bone.SetParent(i == 0 ? root.transform : bones[i - 1], false);
                var world = mesh.bindposes[i].inverse;
                bone.SetPositionAndRotation(world.GetColumn(3), world.rotation);
                bones[i] = bone;
            }

            var renderer = root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones;
            renderer.rootBone = bones.Length > 0 ? bones[0] : root.transform;
            return new ClothTestRig(root, renderer, bones, mesh);
        }

        private static void CheckGrid(int columns, int rows, float height)
        {
            if (columns < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(columns), columns, "must be at least 1");
            }

            if (rows < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(rows), rows, "must be at least 1");
            }

            if (!(height > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "must be positive");
            }
        }

        private static int Quad(int[] triangles, int t, int topLeft, int topRight, int bottomRight, int bottomLeft)
        {
            triangles[t++] = topLeft;
            triangles[t++] = topRight;
            triangles[t++] = bottomRight;
            triangles[t++] = topLeft;
            triangles[t++] = bottomRight;
            triangles[t++] = bottomLeft;
            return t;
        }

        private static Mesh Build(string name, Vector3[] vertices, Vector2[] uvs, int[] triangles, int rows, int stride, float height)
        {
            var weights = new BoneWeight[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var lower = LowerBoneWeightAtRow(i / stride, rows);
                // Unity は重みの大きい骨から並べることを求めるので、重い方を 0 番に置く。
                weights[i] = lower > 0.5f
                    ? new BoneWeight { boneIndex0 = 1, weight0 = lower, boneIndex1 = 0, weight1 = 1f - lower }
                    : new BoneWeight { boneIndex0 = 0, weight0 = 1f - lower, boneIndex1 = 1, weight1 = lower };
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.boneWeights = weights;
            mesh.bindposes = new[]
            {
                Matrix4x4.identity,
                Matrix4x4.Translate(new Vector3(0f, height, 0f)),
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public sealed class ClothTestRig : IDisposable
    {
        public ClothTestRig(GameObject root, SkinnedMeshRenderer renderer, Transform[] bones, Mesh mesh)
        {
            Root = root;
            Renderer = renderer;
            Bones = bones;
            Mesh = mesh;
        }

        public GameObject Root { get; }

        public SkinnedMeshRenderer Renderer { get; }

        public Transform[] Bones { get; }

        public Mesh Mesh { get; }

        public void Dispose()
        {
            if (Root != null)
            {
                UnityEngine.Object.DestroyImmediate(Root);
            }

            if (Mesh != null)
            {
                UnityEngine.Object.DestroyImmediate(Mesh);
            }
        }
    }
}
