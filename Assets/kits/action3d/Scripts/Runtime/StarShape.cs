using System.Collections.Generic;
using GameKit.Runtime;
using UnityEngine;

namespace Action3D.Runtime
{
    // 星の差し替えが空のときの仮の形。core の StandInShapes は箱とカプセルしか作らないので、星の板をここで作る。
    // 当たりは Game が持つので、StandInShapes と同じく Collider は付けない。
    public static class StarShape
    {
        public const int Points = 5;

        // 尖った先の半径に対する、くぼみの半径の割合。
        public const float InnerRatio = 0.45f;

        // 尖った先の半径に対する、厚みの割合。
        public const float DepthRatio = 0.35f;

        public const string MeshName = "Action3DStar";

        private static Mesh _mesh;

        // 中心を原点にし、XY の面に立てた、尖った先の半径 radius の星。
        public static GameObject Create(string name, Transform parent, float radius, Color color, Material material)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.transform.localScale = Vector3.one * radius;
            shape.AddComponent<MeshFilter>().sharedMesh = SharedMesh();
            var renderer = shape.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var tint = shape.AddComponent<StandInTint>();
            tint.Color = color;
            tint.Apply();
            return shape;
        }

        // 保存しない仮の網にするのは、StandInShapes の仮の材質と同じく、シーンやアセットに書き出さないため。
        public static Mesh SharedMesh()
        {
            if (_mesh != null)
            {
                return _mesh;
            }

            _mesh = Build(1f, InnerRatio, DepthRatio);
            _mesh.name = MeshName;
            _mesh.hideFlags = HideFlags.DontSave;
            return _mesh;
        }

        // 縁の 10 点を表と裏の中心へつなぐ。面ごとに頂点を分けるのは、角の立った陰にするため。
        public static Mesh Build(float radius, float innerRatio, float depthRatio)
        {
            var ring = new Vector3[Points * 2];
            for (var i = 0; i < ring.Length; i++)
            {
                var angle = (Mathf.PI / 2f) + (i * Mathf.PI / Points);
                var r = (i % 2 == 0) ? radius : radius * innerRatio;
                ring[i] = new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r, 0f);
            }

            var half = radius * depthRatio * 0.5f;
            var front = new Vector3(0f, 0f, half);
            var back = new Vector3(0f, 0f, -half);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i < ring.Length; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % ring.Length];
                AddOutward(vertices, triangles, front, a, b);
                AddOutward(vertices, triangles, back, a, b);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // 星は中心から見てどの面も外を向くので、面の中心の向きと法線が逆なら頂点の順を入れ替えて表を外へ向ける。
        private static void AddOutward(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a);
            var centroid = (a + b + c) / 3f;
            if (Vector3.Dot(normal, centroid) < 0f)
            {
                (b, c) = (c, b);
            }

            var start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }
}
