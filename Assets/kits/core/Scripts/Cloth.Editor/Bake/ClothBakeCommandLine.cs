using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameKit.Cloth.Editor
{
    public sealed class ClothBakeCommandLine
    {
        public const string TargetArgument = "-clothBakeTarget";
        public const string OutArgument = "-clothBakeOut";
        public const string SpecArgument = "-clothBakeSpec";
        public const string PrefabExtension = ".prefab";
        public const string SceneExtension = ".unity";

        public ClothBakeCommandLine(string targetPath, string outPath, string specPath)
        {
            TargetPath = targetPath;
            OutPath = outPath;
            SpecPath = specPath;
        }

        public string TargetPath { get; }

        public string OutPath { get; }

        public string SpecPath { get; }

        // -executeMethod GameKit.Cloth.Editor.ClothBakeCommandLine.Run で呼べるよう、引数の無い public static にする。
        public static void Run()
        {
            var command = Parse(Environment.GetCommandLineArgs());
            Bake(command.TargetPath, command.OutPath, ReadSpec(command.SpecPath));
        }

        public static ClothBakeCommandLine Parse(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            var target = ClothCommandLine.ReadPath(args, TargetArgument, true);
            if (!target.EndsWith(PrefabExtension, StringComparison.OrdinalIgnoreCase) && !target.EndsWith(SceneExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{TargetArgument} must be a {PrefabExtension} or {SceneExtension} file: '{target}'", nameof(args));
            }

            var outPath = ClothCommandLine.ReadPath(args, OutArgument, true);
            ClothAssetPaths.ValidateAssetPath(outPath);
            return new ClothBakeCommandLine(target, outPath, ClothCommandLine.ReadPath(args, SpecArgument, false));
        }

        public static ClothBakeSpec ReadSpec(string specPath)
        {
            if (specPath == null)
            {
                return new ClothBakeSpec();
            }

            if (!File.Exists(specPath))
            {
                throw new ArgumentException($"there is no cloth bake spec at '{specPath}'", nameof(specPath));
            }

            return ParseSpec(File.ReadAllText(specPath), specPath);
        }

        public static ClothBakeSpec ParseSpec(string json, string sourceName)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException($"the cloth bake spec '{sourceName}' is empty", nameof(json));
            }

            var spec = new ClothBakeSpec();
            try
            {
                JsonUtility.FromJsonOverwrite(json, spec);
                spec.Validate();
            }
            catch (ArgumentException e)
            {
                throw new ArgumentException($"the cloth bake spec '{sourceName}' is not valid: {e.Message}", nameof(json), e);
            }

            return spec;
        }

        public static ClothBakedClip Bake(string targetPath, string outPath, ClothBakeSpec spec)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("the cloth bake target path is empty", nameof(targetPath));
            }

            ClothAssetPaths.ValidateAssetPath(outPath);
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return targetPath.EndsWith(SceneExtension, StringComparison.OrdinalIgnoreCase)
                ? BakeScene(targetPath, outPath, spec)
                : BakePrefab(targetPath, outPath, spec);
        }

        public static ClothDeformer FindDeformer(IEnumerable<GameObject> roots, string targetPath)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            var found = new List<ClothDeformer>();
            foreach (var root in roots)
            {
                if (root != null)
                {
                    found.AddRange(root.GetComponentsInChildren<ClothDeformer>(true));
                }
            }

            if (found.Count == 1)
            {
                return found[0];
            }

            if (found.Count == 0)
            {
                throw new ArgumentException($"'{targetPath}' has no {nameof(ClothDeformer)} to bake", nameof(roots));
            }

            var names = new List<string>();
            foreach (var deformer in found)
            {
                names.Add(deformer.name);
            }

            throw new ArgumentException(
                $"'{targetPath}' has {found.Count} {nameof(ClothDeformer)}s ({string.Join(", ", names)}); keep one in the target to bake it", nameof(roots));
        }

        private static ClothBakedClip BakePrefab(string targetPath, string outPath, ClothBakeSpec spec)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(targetPath);
            if (prefab == null)
            {
                throw new ArgumentException($"there is no prefab at '{targetPath}'", nameof(targetPath));
            }

            // プレハブのアセットを直に揺らすと骨の Transform が書き換わって保存されかねないので、写しを置いて焼く。
            var instance = UnityEngine.Object.Instantiate(prefab);
            instance.hideFlags = HideFlags.DontSave;
            try
            {
                return ClothBaker.BakeAndSave(FindDeformer(new[] { instance }, targetPath), spec, outPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static ClothBakedClip BakeScene(string targetPath, string outPath, ClothBakeSpec spec)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(targetPath) == null)
            {
                throw new ArgumentException($"there is no scene at '{targetPath}'", nameof(targetPath));
            }

            var scene = SceneManager.GetSceneByPath(targetPath);
            var opened = !scene.isLoaded;
            if (opened)
            {
                scene = EditorSceneManager.OpenScene(targetPath, OpenSceneMode.Additive);
            }

            try
            {
                return ClothBaker.BakeAndSave(FindDeformer(scene.GetRootGameObjects(), targetPath), spec, outPath);
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
