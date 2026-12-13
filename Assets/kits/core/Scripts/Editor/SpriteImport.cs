using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GameKit.Editor
{
    // 取り込みのたびに当てるので、同じ項目をインスペクターで変えても上書きされる。
    public sealed class SpriteImport : AssetPostprocessor
    {
        // 設定の形を変えたら上げて、取り込み直させる。
        public override uint GetVersion() => 1;

        // HumanoidModelImport (順番 0) が法線マップにした後で見て、その種類のテクスチャを飛ばすため後に回す。
        public override int GetPostprocessOrder() => 1;

        // 深いフォルダの設定を、浅いフォルダの設定より先に当てる。法線マップは別の取り込みが決めた種類なので触らない。
        public static SpriteImportFolder Match(IEnumerable<SpriteImportSettings> settings, string assetPath, TextureImporterType textureType)
        {
            if (settings == null || string.IsNullOrEmpty(assetPath) || textureType == TextureImporterType.NormalMap)
            {
                return null;
            }

            return settings.Where(s => s != null)
                .SelectMany(s => s.Folders ?? Array.Empty<SpriteImportFolder>())
                .Where(f => f != null && !string.IsNullOrEmpty(f.Folder) && assetPath.StartsWith(NormalizeFolder(f.Folder), StringComparison.Ordinal))
                .OrderByDescending(f => NormalizeFolder(f.Folder).Length)
                .FirstOrDefault();
        }

        public static void Apply(SpriteImportFolder folder, TextureImporter importer)
        {
            if (folder == null)
            {
                throw new ArgumentNullException(nameof(folder));
            }

            if (importer == null)
            {
                throw new ArgumentNullException(nameof(importer));
            }

            if (folder.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;

                // 切り分け済みの Multiple を Single に戻さないよう、まだ決まっていないときだけ決める。
                if (importer.spriteImportMode == SpriteImportMode.None)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                }
            }

            importer.filterMode = folder.FilterMode;
            importer.mipmapEnabled = folder.Mipmaps;
            importer.spritePixelsPerUnit = folder.PixelsPerUnit;
            importer.textureCompression = folder.Compressed ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
        }

        public static string NormalizeFolder(string folder) =>
            string.IsNullOrEmpty(folder) || folder.EndsWith("/", StringComparison.Ordinal) ? folder : folder + "/";

        public static List<SpriteImportSettings> LoadAllSettings(List<string> paths = null)
        {
            var settings = new List<SpriteImportSettings>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(SpriteImportSettings)))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var loaded = AssetDatabase.LoadAssetAtPath<SpriteImportSettings>(path);
                if (loaded != null)
                {
                    settings.Add(loaded);
                    paths?.Add(path);
                }
            }

            return settings;
        }

        private void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            var paths = new List<string>();
            var settings = LoadAllSettings(paths);
            var matched = Match(settings, assetPath, importer.textureType);
            if (matched == null)
            {
                return;
            }

            // どのフォルダにも当たらないテクスチャまで取り込み直さないよう、当たったフォルダを持つ設定にだけ依存する。
            for (var i = 0; i < settings.Count; i++)
            {
                if ((settings[i].Folders ?? Array.Empty<SpriteImportFolder>()).Contains(matched))
                {
                    context.DependsOnSourceAsset(paths[i]);
                }
            }

            Apply(matched, importer);
        }
    }
}
