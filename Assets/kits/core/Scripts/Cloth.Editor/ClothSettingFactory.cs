using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;

namespace GameKit.Cloth.Editor
{
    public static class ClothSettingFactory
    {
        public const string LogTag = ClothPresetLibrary.LogTag;

        public static ClothSetting Create(SkinnedMeshRenderer renderer, string presetId)
        {
            return Create(MeshOf(renderer), presetId);
        }

        public static ClothSetting Create(Mesh mesh, string presetId)
        {
            var preset = ClothPresetLibrary.Find(presetId);
            try
            {
                return Create(mesh, preset);
            }
            finally
            {
                Release(preset);
            }
        }

        // 保存はしない。どこへ置くかは呼ぶ側が決め、テストやほかのツールからも同じ中身を作れるようにする。
        public static ClothSetting Create(Mesh mesh, ClothPreset preset)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }

            preset.Validate();
            var part = new ClothPart(preset.Id);
            preset.ApplyTo(part);
            part.SetPinWeights(ClothPinPainter.Paint(mesh, preset.Pin));

            var setting = ScriptableObject.CreateInstance<ClothSetting>();
            try
            {
                setting.name = Path.GetFileNameWithoutExtension(ClothAssetPaths.FileNameFor(mesh.name, preset.Id));
                setting.Mesh = mesh;
                setting.SetParts(new[] { part });
                ClothCooker.Cook(setting);
                return setting;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(setting);
                throw;
            }
        }

        public static ClothSetting CreateAsset(SkinnedMeshRenderer renderer, string presetId, string outPath)
        {
            return CreateAsset(MeshOf(renderer), presetId, outPath);
        }

        public static ClothSetting CreateAsset(Mesh mesh, string presetId, string outPath)
        {
            ClothAssetPaths.ValidateAssetPath(outPath);
            CheckPersistent(mesh);
            return Save(Create(mesh, presetId), outPath);
        }

        // 同じ path に ClothSetting があれば中身だけを入れ替え、そのアセットを指している参照を切らない。
        public static ClothSetting Save(ClothSetting setting, string outPath)
        {
            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            ClothAssetPaths.ValidateAssetPath(outPath);
            try
            {
                CheckPersistent(setting.Mesh);
                var existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(outPath);
                if (existing == null)
                {
                    SceneBuilderSteps.EnsureFolder(Path.GetDirectoryName(outPath)?.Replace('\\', '/'));
                    setting.name = Path.GetFileNameWithoutExtension(outPath);
                    AssetDatabase.CreateAsset(setting, outPath);
                    AssetDatabase.SaveAssets();
                    return setting;
                }

                if (!(existing is ClothSetting target))
                {
                    throw new InvalidOperationException(
                        $"'{outPath}' already holds a {existing.GetType().Name}, not a {nameof(ClothSetting)}");
                }

                Undo.RecordObject(target, "Create Cloth Setting");
                EditorUtility.CopySerialized(setting, target);
                target.name = Path.GetFileNameWithoutExtension(outPath);
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssets();
                UnityEngine.Object.DestroyImmediate(setting);
                return target;
            }
            catch
            {
                if (setting != null && !EditorUtility.IsPersistent(setting))
                {
                    UnityEngine.Object.DestroyImmediate(setting);
                }

                throw;
            }
        }

        // -executeMethod GameKit.Cloth.Editor.ClothSettingFactory.CreateFromCommandLine で呼べるよう、引数の無い public static にする。
        public static void CreateFromCommandLine()
        {
            var command = ClothCommandLine.Parse(Environment.GetCommandLineArgs());
            var setting = CreateAsset(ResolveMesh(command.TargetPath, command.RendererPath), command.PresetId, command.OutPath);
            Debug.Log($"{LogTag} wrote '{AssetDatabase.GetAssetPath(setting)}' from '{command.TargetPath}' with the cloth preset '{command.PresetId}'");
        }

        public static Mesh ResolveMesh(string targetPath, string rendererPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("the cloth target path is empty", nameof(targetPath));
            }

            var root = AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            if (root != null)
            {
                return MeshOf(FindRenderer(root, rendererPath));
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(targetPath);
            if (mesh == null)
            {
                throw new ArgumentException($"there is no prefab, model or mesh at '{targetPath}'", nameof(targetPath));
            }

            if (rendererPath != null)
            {
                throw new ArgumentException(
                    $"'{targetPath}' is a mesh, so {ClothCommandLine.RendererArgument} has nothing to choose from", nameof(rendererPath));
            }

            return mesh;
        }

        public static SkinnedMeshRenderer FindRenderer(GameObject root, string rendererPath)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (rendererPath != null)
            {
                var child = rendererPath.Length == 0 ? root.transform : root.transform.Find(rendererPath);
                if (child == null)
                {
                    throw new ArgumentException($"'{root.name}' has no child at '{rendererPath}'", nameof(rendererPath));
                }

                // GetComponent は無いときにエディターで偽の null を返し、?? では捕まえられないので == で比べる。
                var found = child.GetComponent<SkinnedMeshRenderer>();
                if (found == null)
                {
                    throw new ArgumentException($"'{rendererPath}' under '{root.name}' has no {nameof(SkinnedMeshRenderer)}", nameof(rendererPath));
                }

                return found;
            }

            var renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 1)
            {
                return renderers[0];
            }

            if (renderers.Length == 0)
            {
                throw new ArgumentException($"'{root.name}' has no {nameof(SkinnedMeshRenderer)}", nameof(root));
            }

            var paths = new List<string>();
            foreach (var renderer in renderers)
            {
                paths.Add(PathFrom(root.transform, renderer.transform));
            }

            throw new ArgumentException(
                $"'{root.name}' has {renderers.Length} {nameof(SkinnedMeshRenderer)}s; choose one with {ClothCommandLine.RendererArgument} <{string.Join(" | ", paths)}>",
                nameof(rendererPath));
        }

        public static string PathFrom(Transform root, Transform target)
        {
            if (root == null)
            {
                throw new ArgumentNullException(nameof(root));
            }

            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            var names = new List<string>();
            for (var current = target; current != root; current = current.parent)
            {
                if (current == null)
                {
                    throw new ArgumentException($"'{target.name}' is not under '{root.name}'", nameof(target));
                }

                names.Insert(0, current.name);
            }

            return string.Join("/", names);
        }

        public static string DefaultOutPath(Mesh mesh, string presetId, UnityEngine.Object source)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (string.IsNullOrEmpty(presetId))
            {
                throw new ArgumentException("a cloth preset id is empty", nameof(presetId));
            }

            var folder = ClothAssetPaths.DefaultFolderFor(EditorUtility.IsPersistent(mesh) ? mesh : source);
            return AssetDatabase.GenerateUniqueAssetPath(folder + "/" + ClothAssetPaths.FileNameFor(mesh.name, presetId));
        }

        private static Mesh MeshOf(SkinnedMeshRenderer renderer)
        {
            if (renderer == null)
            {
                throw new ArgumentNullException(nameof(renderer));
            }

            return renderer.sharedMesh != null
                ? renderer.sharedMesh
                : throw new ArgumentException($"the {nameof(SkinnedMeshRenderer)} on '{renderer.name}' has no mesh", nameof(renderer));
        }

        // 保存した ClothSetting はメッシュを GUID で指すので、アセットでないメッシュは保存すると参照が切れる。
        private static void CheckPersistent(Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (!EditorUtility.IsPersistent(mesh))
            {
                throw new InvalidOperationException(
                    $"mesh '{mesh.name}' is not saved as an asset, so a saved cloth setting could not point at it");
            }
        }

        internal static void Release(ClothPreset preset)
        {
            if (preset != null && !EditorUtility.IsPersistent(preset))
            {
                UnityEngine.Object.DestroyImmediate(preset);
            }
        }
    }
}
