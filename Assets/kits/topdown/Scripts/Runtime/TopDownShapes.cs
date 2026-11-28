using TopDown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TopDown.Runtime
{
    // 差し替えの参照が空のときの仮の形。GameObject.CreatePrimitive を使わないのは、当たりを GameKit.World で持ち、Physics の Collider を付けたくないため。
    // core の Runtime に仮の形を作る型が無いので、Minimal サンプルの MinimalShapes と同じものをここで持つ (README の「core に足りないもの」)。
    public static class TopDownShapes
    {
        public const string CubeMesh = "Cube.fbx";
        public const string CapsuleMesh = "Capsule.fbx";

        public const float BuiltinCapsuleHeight = 2f;
        public const float BuiltinCapsuleRadius = 0.5f;

        public static readonly Color FloorColor = new Color(0.42f, 0.45f, 0.5f);
        public static readonly Color WallColor = new Color(0.25f, 0.27f, 0.32f);
        public static readonly Color DoorColor = new Color(0.75f, 0.55f, 0.2f);
        public static readonly Color PlayerColor = new Color(0.2f, 0.55f, 0.95f);
        public static readonly Color DodgeColor = new Color(0.7f, 0.9f, 1f);
        public static readonly Color EnemyColor = new Color(0.85f, 0.3f, 0.25f);
        public static readonly Color WindupColor = new Color(1f, 0.85f, 0.3f);
        public static readonly Color AfflictedColor = new Color(0.55f, 0.85f, 0.35f);
        public static readonly Color BarColor = new Color(0.3f, 0.95f, 0.4f);
        public static readonly Color FacingColor = new Color(1f, 1f, 1f);

        private static readonly string[] _builtinShaders = { "Standard", "Unlit/Color" };
        private static readonly string[] _pipelineShaders = { "Universal Render Pipeline/Lit", "HDRP/Lit", "Universal Render Pipeline/Unlit" };

        private static Material _fallbackMaterial;

        public static GameObject Box(string name, Transform parent, Vector3 size, Color color, Material material)
        {
            var shape = Create(name, parent, Resources.GetBuiltinResource<Mesh>(CubeMesh), color, material);
            shape.transform.localScale = size;
            return shape;
        }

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
                Debug.LogWarning($"{TopDownLog.Tag} no shader for the stand-in shapes was found; set a material on the bootstrap to see them");
                return null;
            }

            _fallbackMaterial = new Material(shader) { name = "TopDownFallback", hideFlags = HideFlags.DontSave };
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
            var tint = shape.AddComponent<TopDownTint>();
            tint.Color = color;
            tint.Apply();
            return shape;
        }
    }
}
