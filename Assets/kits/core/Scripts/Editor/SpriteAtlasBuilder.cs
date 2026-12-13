using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using Object = UnityEngine.Object;

namespace GameKit.Editor
{
    public static class SpriteAtlasBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Build Sprite Atlases";
        public const string LogTag = "[SpriteAtlas]";
        public const string AtlasExtension = ".spriteatlas";
        public const string AtlasV2Extension = ".spriteatlasv2";

        private const string DefaultPlatform = "DefaultTexturePlatform";

        // -executeMethod GameKit.Editor.SpriteAtlasBuilder.BuildAll で呼べるよう、引数の無い public static にする。
        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            var settings = SpriteImport.LoadAllSettings();
            if (settings.Count == 0)
            {
                Debug.LogWarning($"{LogTag} No {nameof(SpriteImportSettings)} asset in the project");
                return;
            }

            var v2 = UsesAtlasV2(EditorSettings.spritePackerMode);
            var built = new List<SpriteAtlas>();
            var failed = new List<string>();
            foreach (var folder in AtlasFolders(settings))
            {
                try
                {
                    var atlas = Build(settings, folder, v2);
                    if (atlas != null)
                    {
                        built.Add(atlas);
                    }
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    failed.Add(folder.Folder);
                }
            }

            AssetDatabase.SaveAssets();
            if (built.Count > 0)
            {
                SpriteAtlasUtility.PackAtlases(built.ToArray(), EditorUserBuildSettings.activeBuildTarget);
            }

            Debug.Log($"{LogTag} Built {built.Count} atlas(es)");

            // batchmode で呼んだときに終了コードで失敗が分かるよう、ログだけで済ませず投げる。
            if (failed.Count > 0)
            {
                throw new InvalidOperationException($"{LogTag} Failed to build the atlas of {string.Join(", ", failed)}");
            }
        }

        public static bool UsesAtlasV2(SpritePackerMode mode) =>
            mode == SpritePackerMode.SpriteAtlasV2 || mode == SpritePackerMode.SpriteAtlasV2Build;

        // アトラスは画像と一緒に取り込みの対象にならないよう、フォルダの中でなく隣に置く。
        public static string AtlasPath(string folder, bool v2)
        {
            if (string.IsNullOrEmpty(folder))
            {
                return null;
            }

            var trimmed = folder.TrimEnd('/');
            if (trimmed.IndexOf('/') < 0)
            {
                return null;
            }

            return trimmed + (v2 ? AtlasV2Extension : AtlasExtension);
        }

        // 同じフォルダが複数の設定にあれば、SpriteImport.Match と同じく先に見つかった方を使う。
        public static List<SpriteImportFolder> AtlasFolders(IEnumerable<SpriteImportSettings> settings)
        {
            var folders = new List<SpriteImportFolder>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var folder in (settings ?? Array.Empty<SpriteImportSettings>()).Where(s => s != null)
                         .SelectMany(s => s.Folders ?? Array.Empty<SpriteImportFolder>()))
            {
                if (folder == null || string.IsNullOrEmpty(folder.Folder) || !folder.Sprite || !folder.BuildsAtlas)
                {
                    continue;
                }

                if (seen.Add(SpriteImport.NormalizeFolder(folder.Folder)))
                {
                    folders.Add(folder);
                }
            }

            return folders;
        }

        // フォルダごと入れると下のフォルダの Sprite が別のアトラスと重なるので、この設定に当たる画像だけを選ぶ。
        public static bool BelongsTo(IEnumerable<SpriteImportSettings> settings, SpriteImportFolder folder, string texturePath, TextureImporterType textureType) =>
            folder != null && textureType == TextureImporterType.Sprite && SpriteImport.Match(settings, texturePath, textureType) == folder;

        private static SpriteAtlas Build(List<SpriteImportSettings> settings, SpriteImportFolder folder, bool v2)
        {
            var path = AtlasPath(folder.Folder, v2);
            if (path == null)
            {
                throw new ArgumentException($"{LogTag} {folder.Folder} has no parent folder to put the atlas in");
            }

            var searchFolder = folder.Folder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(searchFolder))
            {
                throw new ArgumentException($"{LogTag} {folder.Folder} is not a folder");
            }

            var textures = new List<Object>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(Texture2D), new[] { searchFolder }))
            {
                var texturePath = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(texturePath) is TextureImporter importer
                    && BelongsTo(settings, folder, texturePath, importer.textureType))
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                    if (texture != null)
                    {
                        textures.Add(texture);
                    }
                }
            }

            if (textures.Count == 0)
            {
                Debug.LogWarning($"{LogTag} No sprite in {folder.Folder}");
                return null;
            }

            if (v2)
            {
                WriteV2(path, folder, textures);
            }
            else
            {
                WriteV1(path, folder, textures);
            }

            Debug.Log($"{LogTag} Wrote {path} with {textures.Count} texture(s)");
            return AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
        }

        // 消して作り直すと GUID が変わって参照が切れるので、あるアセットは中身だけ入れ替える。
        private static void WriteV1(string path, SpriteImportFolder folder, List<Object> textures)
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            var created = atlas == null;
            if (created)
            {
                atlas = new SpriteAtlas();
            }
            else
            {
                atlas.Remove(atlas.GetPackables());
            }

            atlas.Add(textures.ToArray());
            atlas.SetIncludeInBuild(true);
            atlas.SetPackingSettings(PackingSettings(folder, atlas.GetPackingSettings()));
            atlas.SetTextureSettings(TextureSettings(folder, atlas.GetTextureSettings()));
            atlas.SetPlatformSettings(PlatformSettings(folder, atlas.GetPlatformSettings(DefaultPlatform)));

            if (created)
            {
                AssetDatabase.CreateAsset(atlas, path);
            }
            else
            {
                EditorUtility.SetDirty(atlas);
            }
        }

        // V2 の中身は Save で同じパスへ書き直すと .meta の GUID が残る。詰め方の設定は .meta の importer が持つ。
        private static void WriteV2(string path, SpriteImportFolder folder, List<Object> textures)
        {
            var asset = new SpriteAtlasAsset();
            try
            {
                asset.Add(textures.ToArray());
                SpriteAtlasAsset.Save(asset, path);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (!(AssetImporter.GetAtPath(path) is SpriteAtlasImporter importer))
            {
                throw new InvalidOperationException($"{LogTag} {path} was not imported as a sprite atlas");
            }

            importer.includeInBuild = true;
            importer.packingSettings = PackingSettings(folder, importer.packingSettings);
            importer.textureSettings = TextureSettings(folder, importer.textureSettings);
            importer.SetPlatformSettings(PlatformSettings(folder, importer.GetPlatformSettings(DefaultPlatform)));
            importer.SaveAndReimport();
        }

        private static SpriteAtlasPackingSettings PackingSettings(SpriteImportFolder folder, SpriteAtlasPackingSettings current)
        {
            current.padding = Mathf.Max(0, folder.AtlasPadding);

            // 回転と形に沿った詰め方は、ドット絵の Sprite のピクセルをずらすので使わない。
            current.enableRotation = false;
            current.enableTightPacking = false;
            return current;
        }

        private static SpriteAtlasTextureSettings TextureSettings(SpriteImportFolder folder, SpriteAtlasTextureSettings current)
        {
            current.filterMode = folder.FilterMode;
            current.generateMipMaps = folder.Mipmaps;
            return current;
        }

        private static TextureImporterPlatformSettings PlatformSettings(SpriteImportFolder folder, TextureImporterPlatformSettings current)
        {
            current = current ?? new TextureImporterPlatformSettings();
            current.name = DefaultPlatform;
            current.textureCompression = folder.Compressed ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            return current;
        }
    }
}
