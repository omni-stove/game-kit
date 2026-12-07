using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GameKit.Editor
{
    // 取り込みのたびに当てるので、同じ項目をインスペクターで変えても上書きされる。
    public sealed class HumanoidModelImport : AssetPostprocessor
    {
        private static readonly Lazy<HashSet<string>> KitLoopedClips = new Lazy<HashSet<string>>(
            () => CollectLoopedClips(ExtensionPoints.CreateAll<IHumanoidLoopedClips>(_ => 0)));

        public static IReadOnlyCollection<string> LoopedClips => KitLoopedClips.Value;

        public static HashSet<string> CollectLoopedClips(IEnumerable<IHumanoidLoopedClips> sources)
        {
            if (sources == null)
            {
                throw new ArgumentNullException(nameof(sources));
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in sources)
            {
                foreach (var name in source?.LoopedClipNames ?? Array.Empty<string>())
                {
                    if (!string.IsNullOrEmpty(name))
                    {
                        names.Add(name);
                    }
                }
            }

            return names;
        }

        // 設定の形を変えたら上げて、取り込み直させる。
        public override uint GetVersion() => 1;

        // 深いフォルダの設定を、浅いフォルダの設定より先に当てる。
        public static HumanoidModelFolder Match(IEnumerable<HumanoidModelImportSettings> settings, string assetPath)
        {
            if (settings == null || string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            return settings.Where(s => s != null)
                .SelectMany(s => s.Folders ?? Array.Empty<HumanoidModelFolder>())
                .Where(f => f != null && !string.IsNullOrEmpty(f.Folder) && assetPath.StartsWith(Normalize(f.Folder), StringComparison.Ordinal))
                .OrderByDescending(f => Normalize(f.Folder).Length)
                .FirstOrDefault();
        }

        public static bool Loops(HumanoidModelFolder folder, string assetPath)
        {
            return Loops(folder, assetPath, LoopedClips);
        }

        public static bool Loops(HumanoidModelFolder folder, string assetPath, IEnumerable<string> loopedClips)
        {
            if (folder == null)
            {
                return false;
            }

            var name = Path.GetFileNameWithoutExtension(assetPath);
            return (loopedClips ?? Array.Empty<string>()).Concat(folder.ExtraLoopedClips ?? Array.Empty<string>())
                .Any(c => string.Equals(c, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsNormalMap(HumanoidModelFolder folder, string assetPath) =>
            folder != null && !string.IsNullOrEmpty(folder.NormalMapSuffix)
            && Path.GetFileNameWithoutExtension(assetPath).EndsWith(folder.NormalMapSuffix, StringComparison.Ordinal);

        public static bool CopiesAvatar(HumanoidModelFolder folder, string assetPath) =>
            folder != null && !string.IsNullOrEmpty(folder.AvatarSourcePath) && assetPath != folder.AvatarSourcePath;

        private void OnPreprocessModel()
        {
            var folder = MatchFor(assetPath);
            if (folder == null)
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            if (!CopiesAvatar(folder, assetPath))
            {
                return;
            }

            // 元の依存と違い、成果物への依存はアバターの元を先に取り込ませるので、フォルダを並べて取り込んでもここで読める。
            context.DependsOnArtifact(folder.AvatarSourcePath);
            var source = AssetDatabase.LoadAssetAtPath<Avatar>(folder.AvatarSourcePath);
            if (source != null)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = source;
            }
        }

        private void OnPreprocessTexture()
        {
            if (IsNormalMap(MatchFor(assetPath), assetPath))
            {
                ((TextureImporter)assetImporter).textureType = TextureImporterType.NormalMap;
            }
        }

        private void OnPreprocessAnimation()
        {
            if (!Loops(MatchFor(assetPath), assetPath))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.loopTime = true;

                // キットのリグは根の動きを当てないので、これが無いとしゃがみの高さと向きが失われる。
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.keepOriginalOrientation = true;
                clip.keepOriginalPositionY = true;
            }

            importer.clipAnimations = clips;
        }

        private HumanoidModelFolder MatchFor(string path)
        {
            var settings = new List<HumanoidModelImportSettings>();
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(HumanoidModelImportSettings)))
            {
                var settingsPath = AssetDatabase.GUIDToAssetPath(guid);
                var loaded = AssetDatabase.LoadAssetAtPath<HumanoidModelImportSettings>(settingsPath);
                if (loaded != null)
                {
                    settings.Add(loaded);
                    paths.Add(settingsPath);
                }
            }

            var matched = Match(settings, path);

            // どのフォルダにも当たらないアセットまで取り込み直さないよう、当たったフォルダを持つ設定にだけ依存する。
            if (matched != null)
            {
                for (var i = 0; i < settings.Count; i++)
                {
                    if ((settings[i].Folders ?? Array.Empty<HumanoidModelFolder>()).Contains(matched))
                    {
                        context.DependsOnSourceAsset(paths[i]);
                    }
                }
            }

            return matched;
        }

        private static string Normalize(string folder) => folder.EndsWith("/", StringComparison.Ordinal) ? folder : folder + "/";
    }
}
