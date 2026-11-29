using UnityEngine;
using UnityEngine.Rendering;

namespace GameKit.Runtime
{
    // 差し替えの参照が空のときの仮の形。GameObject.CreatePrimitive を使わないのは、当たりを GameKit.World で持ち、Physics の Collider を付けたくないため。
    // 色はキットごとに違うので持たず、呼ぶ側が渡す。
    public static class StandInShapes
    {
        public const string LogTag = "[StandIn]";

        public const string CubeMesh = "Cube.fbx";
        public const string CapsuleMesh = "Capsule.fbx";

        public const float BuiltinCapsuleHeight = 2f;
        public const float BuiltinCapsuleRadius = 0.5f;

        public const string FallbackMaterialName = "StandInFallback";

        private static readonly string[] _builtinShaders = { "Standard", "Unlit/Color" };
        private static readonly string[] _pipelineShaders = { "Universal Render Pipeline/Lit", "HDRP/Lit", "Universal Render Pipeline/Unlit" };

        private static Material _fallbackMaterial;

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
    }
}
