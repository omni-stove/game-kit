using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;

namespace GameKit.Cloth.Editor
{
    public static class ClothPresetLibrary
    {
        public const string AssemblyName = "GameKit.Cloth.Editor";
        public const string PresetsFolderName = "Presets";
        public const string WriteDefaultsMenuPath = "Tools/Game Kit/Cloth/Write Default Presets";
        public const string PresetsFolderArgument = "-clothPresetsFolder";
        public const string LogTag = "[Cloth]";

        // パッケージとして取り込まれると置き場所が変わるので、asmdef の場所から決める。
        public static string DefaultPresetsFolder
        {
            get
            {
                var asmdef = CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName);
                if (string.IsNullOrEmpty(asmdef))
                {
                    return null;
                }

                var folder = Path.GetDirectoryName(asmdef)?.Replace('\\', '/');
                if (string.IsNullOrEmpty(folder))
                {
                    return null;
                }

                // Packages/ の下は読み取り専用で書けないので、パッケージとして入っているときは Assets の下に置く。
                if (!folder.StartsWith(ClothAssetPaths.AssetsRoot + "/", StringComparison.Ordinal))
                {
                    return ClothAssetPaths.AssetsRoot + "/Cloth/" + PresetsFolderName;
                }

                return folder + "/" + PresetsFolderName;
            }
        }

        public static IReadOnlyList<ClothPreset> LoadAssets()
        {
            var presets = new List<ClothPreset>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(ClothPreset)))
            {
                var preset = AssetDatabase.LoadAssetAtPath<ClothPreset>(AssetDatabase.GUIDToAssetPath(guid));
                if (preset != null)
                {
                    presets.Add(preset);
                }
            }

            return presets;
        }

        public static ClothPreset Find(string id)
        {
            return FindIn(LoadAssets(), id);
        }

        // アセットの値を優先し、既定の Id がアセットに無いときだけ既定値で作る。既定値で作ったものはアセットではないので、使い終えたら呼んだ側が捨てる。
        public static ClothPreset FindIn(IEnumerable<ClothPreset> assets, string id)
        {
            if (assets == null)
            {
                throw new ArgumentNullException(nameof(assets));
            }

            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("a cloth preset id is empty", nameof(id));
            }

            ClothPreset found = null;
            foreach (var preset in assets)
            {
                if (preset == null || preset.Id != id)
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException(
                        $"cloth presets '{PathOf(found)}' and '{PathOf(preset)}' both use the id '{id}'");
                }

                found = preset;
            }

            if (found != null)
            {
                return found;
            }

            if (ClothPresetDefaults.Has(id))
            {
                return ClothPresetDefaults.Create(id);
            }

            throw new ArgumentException(
                $"there is no cloth preset with the id '{id}'; known ids are {string.Join(", ", IdsIn(assets))}", nameof(id));
        }

        public static IReadOnlyList<string> Ids()
        {
            return IdsIn(LoadAssets());
        }

        public static IReadOnlyList<string> IdsIn(IEnumerable<ClothPreset> assets)
        {
            var ids = new List<string>(ClothPresetDefaults.Ids);
            foreach (var preset in assets ?? Array.Empty<ClothPreset>())
            {
                if (preset != null && !string.IsNullOrEmpty(preset.Id) && !ids.Contains(preset.Id))
                {
                    ids.Add(preset.Id);
                }
            }

            return ids;
        }

        // 既にアセットのある Id は書かないので、調整した値を上書きせずに何度でも呼べる。
        public static IReadOnlyList<string> WriteDefaults(string folder)
        {
            ClothAssetPaths.ValidateFolder(folder);
            var existing = LoadAssets();
            var written = new List<string>();
            foreach (var id in ClothPresetDefaults.Ids)
            {
                if (HasId(existing, id))
                {
                    continue;
                }

                SceneBuilderSteps.EnsureFolder(folder);
                var path = folder + "/" + id + ClothAssetPaths.AssetExtension;
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                {
                    throw new InvalidOperationException($"'{path}' already holds an asset that is not the cloth preset '{id}'");
                }

                AssetDatabase.CreateAsset(ClothPresetDefaults.Create(id), path);
                written.Add(path);
            }

            AssetDatabase.SaveAssets();
            return written;
        }

        [MenuItem(WriteDefaultsMenuPath)]
        private static void WriteDefaultsFromMenu()
        {
            Log(WriteDefaults(RequireDefaultFolder()));
        }

        // -executeMethod GameKit.Cloth.Editor.ClothPresetLibrary.WriteDefaultsFromCommandLine で呼べるよう、引数の無い public static にする。
        public static void WriteDefaultsFromCommandLine()
        {
            var folder = ClothCommandLine.ReadPath(Environment.GetCommandLineArgs(), PresetsFolderArgument, false);
            Log(WriteDefaults(folder ?? RequireDefaultFolder()));
        }

        private static string RequireDefaultFolder()
        {
            return DefaultPresetsFolder ?? throw new InvalidOperationException(
                $"the {AssemblyName} assembly has no asmdef in the project, so the presets folder is unknown; pass {PresetsFolderArgument}");
        }

        private static void Log(IReadOnlyList<string> written)
        {
            Debug.Log(written.Count == 0
                ? $"{LogTag} every default cloth preset already has an asset"
                : $"{LogTag} wrote {string.Join(", ", written)}");
        }

        private static bool HasId(IEnumerable<ClothPreset> presets, string id)
        {
            foreach (var preset in presets)
            {
                if (preset != null && preset.Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private static string PathOf(ClothPreset preset)
        {
            var path = AssetDatabase.GetAssetPath(preset);
            return string.IsNullOrEmpty(path) ? preset.name : path;
        }
    }
}
