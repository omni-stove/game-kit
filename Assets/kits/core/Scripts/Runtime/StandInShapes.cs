using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Runtime
{
    // 差し替えの参照が空のときの仮の形。GameObject.CreatePrimitive を使わないのは、当たりを GameKit.World で持ち、Physics の Collider を付けたくないため。
    // 色はキットごとに違うので持たず、呼ぶ側が渡す。
    public static class StandInShapes
    {
        // 以前の adv と rpg が持っていた色と同じ色を出すため、この初めの値と掛ける数に固定している。
        public const uint IdHashOffset = 2166136261u;
        public const uint IdHashPrime = 16777619u;

        // 同じ Id には毎回同じ色相を付け、場所や人物が替わったことが仮の形でも分かるようにする。
        public static Color IdColor(string id, float saturation, float value)
        {
            return Color.HSVToRGB((IdHash(id) % 360u) / 360f, saturation, value);
        }

        // string.GetHashCode を使わないのは、実行ごとに値が変わる実装があり、Play のたびに色が替わるため。
        public static uint IdHash(string id)
        {
            var hash = IdHashOffset;
            foreach (var c in id ?? string.Empty)
            {
                hash = (hash ^ c) * IdHashPrime;
            }

            return hash;
        }

        public const string LogTag = "[StandIn]";

        public const string CubeMesh = "Cube.fbx";
        public const string CapsuleMesh = "Capsule.fbx";

        public const float BuiltinCapsuleHeight = 2f;
        public const float BuiltinCapsuleRadius = 0.5f;

        public const string FallbackMaterialName = "StandInFallback";
        public const string UnlitMaterialName = "StandInUnlit";

        public const int CircleSegments = 24;
        public const string CircleMeshName = "StandInCircle";
        public const string TriangleMeshName = "StandInTriangle";
        public const string QuadMeshName = "StandInQuad";

        public const int StarPoints = 5;

        // 尖った先の半径に対する、くぼみの半径の割合。
        public const float StarInnerRatio = 0.45f;

        // 尖った先の半径に対する、厚みの割合。
        public const float StarDepthRatio = 0.35f;

        public const string StarMeshName = "StandInStar";

        private static readonly string[] _builtinShaders = { "Standard", "Unlit/Color" };
        private static readonly string[] _pipelineShaders = { "Universal Render Pipeline/Lit", "HDRP/Lit", "Universal Render Pipeline/Unlit" };

        // 光の当たらない材質を先に探すのは、2D の画面に光源が無くても平らな仮の形が黒くならないようにするため。
        private static readonly string[] _builtinUnlitShaders = { "Sprites/Default", "Unlit/Color" };
        private static readonly string[] _pipelineUnlitShaders = { "Universal Render Pipeline/Unlit", "HDRP/Unlit" };

        private static Material _fallbackMaterial;
        private static Material _unlitMaterial;
        private static Mesh _circle;
        private static Mesh _triangle;
        private static Mesh _quad;
        private static Mesh _star;

        // 中心を原点にした size の箱。
        public static GameObject Box(string name, Transform parent, Vector3 size, Color color, Material material)
        {
            var shape = Create(name, parent, Resources.GetBuiltinResource<Mesh>(CubeMesh), color, material);
            shape.transform.localScale = size;
            return shape;
        }

        // 中心を原点にした、半径 radius・高さ height のカプセル。
        public static GameObject Capsule(string name, Transform parent, float radius, float height, Color color, Material material)
        {
            var shape = Create(name, parent, Resources.GetBuiltinResource<Mesh>(CapsuleMesh), color, material);
            var width = radius / BuiltinCapsuleRadius;
            shape.transform.localScale = new Vector3(width, height / BuiltinCapsuleHeight, width);
            return shape;
        }

        // 平らな形 (Circle・Triangle・Quad) を置く。真上から見下ろす正射影では箱やカプセルの陰影が見分けにくいので、
        // 光を受けない材質で塗り、影も落とさない。material が空なら UnlitMaterial を使う。
        public static GameObject Flat(string name, Transform parent, Mesh mesh, Color color, Material material)
        {
            var shape = Create(name, parent, mesh, color, UnlitMaterial(material));
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return shape;
        }

        // 中心を原点にし、XY の面に立てた、尖った先の半径 radius の星。
        public static GameObject Star(string name, Transform parent, float radius, Color color, Material material)
        {
            var shape = Create(name, parent, StarMesh(), color, material);
            shape.transform.localScale = Vector3.one * radius;
            return shape;
        }

        // 中心を原点にした直径 1 の平らな円。-Z (カメラ) の側を表にする。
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

            _circle = BuildFlat(CircleMeshName, vertices, triangles);
            return _circle;
        }

        // 頂点を +Y に向けた、幅と高さ 1 の平らな三角。向きのある物の前を見せるため。
        public static Mesh Triangle()
        {
            if (_triangle != null)
            {
                return _triangle;
            }

            var vertices = new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, -0.5f, 0f) };
            _triangle = BuildFlat(TriangleMeshName, vertices, new[] { 0, 1, 2 });
            return _triangle;
        }

        // 中心を原点にした一辺 1 の平らな四角。
        public static Mesh Quad()
        {
            if (_quad != null)
            {
                return _quad;
            }

            var vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f) };
            _quad = BuildFlat(QuadMeshName, vertices, new[] { 0, 1, 2, 0, 2, 3 });
            return _quad;
        }

        // 尖った先の半径 1 の星。保存しない網にするのは、仮の材質と同じく、シーンやアセットに書き出さないため。
        public static Mesh StarMesh()
        {
            if (_star != null)
            {
                return _star;
            }

            _star = BuildStar(1f, StarInnerRatio, StarDepthRatio);
            _star.name = StarMeshName;
            _star.hideFlags = HideFlags.DontSave;
            return _star;
        }

        // 縁の点を表と裏の中心へつなぐ。面ごとに頂点を分けるのは、角の立った陰にするため。
        public static Mesh BuildStar(float radius, float innerRatio, float depthRatio)
        {
            var ring = new Vector3[StarPoints * 2];
            for (var i = 0; i < ring.Length; i++)
            {
                var angle = (Mathf.PI / 2f) + (i * Mathf.PI / StarPoints);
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

        // 保存しない仮の材質にするのは、シーンやアセットに書き出さず、開くたびに今の描画の仕組みに合う物で作り直すため。
        public static Material FallbackMaterial()
        {
            if (_fallbackMaterial != null)
            {
                return _fallbackMaterial;
            }

            var shader = FindShader(GraphicsSettings.currentRenderPipeline != null ? _pipelineShaders : _builtinShaders);
            if (shader == null)
            {
                Debug.LogWarning($"{LogTag} no shader for the stand-in shapes was found; set a material on the bootstrap to see them");
                return null;
            }

            _fallbackMaterial = new Material(shader) { name = FallbackMaterialName, hideFlags = HideFlags.DontSave };
            return _fallbackMaterial;
        }

        // 渡された材質があればそれを使い、無ければ光の当たらない仮の材質を返す。光の当たらない物が無い描画の仕組みでは FallbackMaterial に戻す。
        // 束ねて描く仮の形 (弾など) にも使うので、インスタンシングを有効にしておく。
        public static Material UnlitMaterial(Material set)
        {
            if (set != null)
            {
                return set;
            }

            if (_unlitMaterial != null)
            {
                return _unlitMaterial;
            }

            foreach (var name in GraphicsSettings.currentRenderPipeline != null ? _pipelineUnlitShaders : _builtinUnlitShaders)
            {
                var shader = Shader.Find(name);
                if (shader != null && shader.isSupported)
                {
                    _unlitMaterial = new Material(shader) { name = UnlitMaterialName, hideFlags = HideFlags.DontSave, enableInstancing = true };
                    return _unlitMaterial;
                }
            }

            _unlitMaterial = FallbackMaterial();
            return _unlitMaterial;
        }

        private static Shader FindShader(string[] names)
        {
            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (shader != null)
                {
                    return shader;
                }
            }

            return null;
        }

        private static GameObject Create(string name, Transform parent, Mesh mesh, Color color, Material material)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shape.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var tint = shape.AddComponent<StandInTint>();
            tint.Color = color;
            tint.Apply();
            return shape;
        }

        private static Mesh BuildFlat(string name, Vector3[] vertices, int[] triangles)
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
