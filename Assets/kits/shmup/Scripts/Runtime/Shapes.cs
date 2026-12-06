using GameKit.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

namespace Shmup.Runtime
{
    // 差し替えの参照が空のときの仮の形。どれも中心を原点にした直径 1 の平らな形で、-Z (カメラ) の側を表にする。
    // StandInShapes の箱とカプセルを使わないのは、真上から見下ろす正射影では立体の陰影が見分けにくく、円と三角で敵弾と自機の向きを見せたいため。
    public static class Shapes
    {
        public const int CircleSegments = 24;

        // 光の当たらない材質を先に探すのは、2D の画面に光源が無くても仮の形が黒くならないようにするため。
        private static readonly string[] _pipelineShaders = { "Universal Render Pipeline/Unlit", "HDRP/Unlit" };
        private static readonly string[] _builtinShaders = { "Sprites/Default", "Unlit/Color" };

        private static Mesh _circle;
        private static Mesh _triangle;
        private static Mesh _quad;
        private static Material _material;

        public static Mesh Circle()
        {
            if (_circle != null)
            {
                return _circle;
            }

            var vertices = new Vector3[CircleSegments + 1];
            var triangles = new int[CircleSegments * 3];
            vertices[0] = Vector3.zero;
            for (var i = 0; i < CircleSegments; i++)
            {
                // 角度を減らしながら並べて、-Z から見て時計回りにし、表をカメラへ向ける。
                var angle = -2f * Mathf.PI * i / CircleSegments;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * 0.5f, Mathf.Sin(angle) * 0.5f, 0f);
                triangles[(i * 3) + 0] = 0;
                triangles[(i * 3) + 1] = i + 1;
                triangles[(i * 3) + 2] = ((i + 1) % CircleSegments) + 1;
            }

            _circle = Build("ShmupStandInCircle", vertices, triangles);
            return _circle;
        }

        // 頂点を +Y に向けた三角。自機の前を見せるため。
        public static Mesh Triangle()
        {
            if (_triangle != null)
            {
                return _triangle;
            }

            var vertices = new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, -0.5f, 0f) };
            _triangle = Build("ShmupStandInTriangle", vertices, new[] { 0, 1, 2 });
            return _triangle;
        }

        public static Mesh Quad()
        {
            if (_quad != null)
            {
                return _quad;
            }

            var vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            _quad = Build("ShmupStandInQuad", vertices, new[] { 0, 1, 2, 0, 2, 3 });
            return _quad;
        }

        // 渡された材質があればそれを使う。保存しない材質にするのは、シーンやアセットに書き出さず、開くたびに今の描画の仕組みに合う物で作り直すため。
        public static Material StandInMaterial(Material set)
        {
            if (set != null)
            {
                return set;
            }

            if (_material != null)
            {
                return _material;
            }

            foreach (var name in GraphicsSettings.currentRenderPipeline != null ? _pipelineShaders : _builtinShaders)
            {
                var shader = Shader.Find(name);
                if (shader != null && shader.isSupported)
                {
                    _material = new Material(shader) { name = "ShmupStandIn", hideFlags = HideFlags.DontSave, enableInstancing = true };
                    return _material;
                }
            }

            _material = StandInShapes.FallbackMaterial();
            return _material;
        }

        // StandInShapes.Box と同じく Collider を付けない。当たりの正本を Game の 1 か所にするため。
        public static GameObject Create(string name, Transform parent, Mesh mesh, Color color, Material material)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shape.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = StandInMaterial(material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var tint = shape.AddComponent<StandInTint>();
            tint.Color = color;
            tint.Apply();
            return shape;
        }

        private static Mesh Build(string name, Vector3[] vertices, int[] triangles)
        {
            var normals = new Vector3[vertices.Length];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.back;
            }

            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave, vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
