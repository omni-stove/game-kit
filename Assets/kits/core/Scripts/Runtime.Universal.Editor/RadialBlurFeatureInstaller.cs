using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal.Editor
{
    public static class RadialBlurFeatureInstaller
    {
        public const string MenuPath = "Tools/Game Kit/Install Radial Blur Feature";
        public const string LogTag = "[RadialBlur]";

        private const string FeaturesProperty = "m_RendererFeatures";
        private const string FeatureMapProperty = "m_RendererFeatureMap";
        private const string ShaderProperty = "_shader";

        [MenuItem(MenuPath)]
        public static void InstallAll()
        {
            var added = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(UniversalRendererData)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
                if (data != null && Install(data))
                {
                    added.Add(path);
                }
            }

            AssetDatabase.SaveAssets();
            foreach (var path in added)
            {
                Debug.Log($"{LogTag} Added {nameof(RadialBlurFeature)} to {path}");
            }

            Debug.Log($"{LogTag} Installed {nameof(RadialBlurFeature)} on {added.Count} renderer(s)");
        }

        public static bool Install(UniversalRendererData data)
        {
            if (data.rendererFeatures.Exists(feature => feature is RadialBlurFeature))
            {
                return false;
            }

            var feature = ScriptableObject.CreateInstance<RadialBlurFeature>();
            feature.name = nameof(RadialBlurFeature);

            // 名前で探すだけではビルドにシェーダーが入らないので、アセットの参照として持たせる。
            var shader = Shader.Find(RadialBlurFeature.ShaderName);
            if (shader != null)
            {
                var featureObject = new SerializedObject(feature);
                featureObject.FindProperty(ShaderProperty).objectReferenceValue = shader;
                featureObject.ApplyModifiedPropertiesWithoutUndo();
            }

            if (EditorUtility.IsPersistent(data))
            {
                AssetDatabase.AddObjectToAsset(feature, data);
            }

            // URP の Renderer の Inspector が足すときと同じく、機能の一覧と、機能のアセット内の Id の一覧を揃えて書く。揃っていないと URP が一覧を作り直す。
            var dataObject = new SerializedObject(data);
            var features = dataObject.FindProperty(FeaturesProperty);
            var map = dataObject.FindProperty(FeatureMapProperty);
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = feature;
            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId))
            {
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
            }

            dataObject.ApplyModifiedPropertiesWithoutUndo();
            data.SetDirty();
            EditorUtility.SetDirty(data);
            return true;
        }
    }
}
