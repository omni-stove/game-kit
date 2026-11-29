using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Project.Rendering.Tests
{
    public static class RenderingAssets
    {
        public const string SettingsFolder = "Assets/Settings";
        public const string AssetExtension = ".asset";

        public static UniversalRenderPipelineAsset LoadPipelineAsset(string fileName)
        {
            return Load<UniversalRenderPipelineAsset>(fileName);
        }

        public static UniversalRendererData LoadRenderer(string fileName)
        {
            return Load<UniversalRendererData>(fileName);
        }

        public static string PathFor(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("A file name is required.", nameof(fileName));
            }

            // パスや区切りを受けると Assets/Settings の外を読めてしまうので、ファイル名だけに限る。
            if (fileName.IndexOfAny(new[] { '/', '\\' }) >= 0)
            {
                throw new ArgumentException($"'{fileName}' must be a file name, not a path.", nameof(fileName));
            }

            var name = fileName.EndsWith(AssetExtension, StringComparison.Ordinal)
                ? fileName
                : fileName + AssetExtension;

            return SettingsFolder + "/" + name;
        }

        public static int QualityLevelIndex(string levelName)
        {
            if (string.IsNullOrWhiteSpace(levelName))
            {
                throw new ArgumentException("A quality level name is required.", nameof(levelName));
            }

            var names = QualitySettings.names;
            for (var i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], levelName, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new ArgumentException(
                $"No quality level is named '{levelName}'. Levels: {string.Join(", ", names)}.",
                nameof(levelName));
        }

        // 品質の段に RP アセットが無いときは GraphicsSettings の既定に落ちるが、その落ち先はここでは返さない。段そのものの設定を確かめるため。
        public static RenderPipelineAsset PipelineAssetForQualityLevel(string levelName)
        {
            return QualitySettings.GetRenderPipelineAssetAt(QualityLevelIndex(levelName));
        }

        private static T Load<T>(string fileName) where T : UnityEngine.Object
        {
            var path = PathFor(fileName);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"No asset at '{path}'.", path);
            }

            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                var actual = AssetDatabase.GetMainAssetTypeAtPath(path);
                throw new InvalidOperationException(
                    $"'{path}' is a {actual?.Name ?? "unknown type"}, not a {typeof(T).Name}.");
            }

            return asset;
        }
    }
}
