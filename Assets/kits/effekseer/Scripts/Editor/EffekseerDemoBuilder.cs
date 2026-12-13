using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Efk = global::Effekseer;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;
// EffekseerDemoBuilder.ScenePathArgument という定数と名前がぶつかるので、別名で呼ぶ。
using ScenePaths = GameKit.Editor.ScenePathArgument;

namespace GameKit.Effekseer.Editor
{
    // シーンを手で組まずこのスクリプトで組むのは、Effekseer の版を上げて見本が増減しても組み直すだけで並びがそろうようにするため。
    public static class EffekseerDemoBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Effekseer Demo/Build Scene";
        public const string ScenePathArgument = "-effekseerDemoScenePath";
        public const string DefaultScenePath = "Assets/GameKitEffekseerDemo/EffekseerDemo.unity";
        public const string EffectsFolderName = "Effects";
        public const string AssetExtension = ".asset";
        public const string SceneKind = "effekseer demo";
        public const string LogTag = EffekseerShowcase.LogTag;
        public const string SamplesRoot = "Assets/Samples";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string ShowcaseName = "Effekseer Showcase";
        public const string MainCameraTag = "MainCamera";

        public const float CameraTargetHeight = 1f;
        public const float CameraMargin = 6f;

        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod GameKit.Effekseer.Editor.EffekseerDemoBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return ScenePaths.Resolve(args, ScenePathArgument, DefaultScenePath);
        }

        public static string EffectsFolder(string scenePath)
        {
            return SceneBuilderSteps.FolderOf(scenePath) + "/" + EffectsFolderName;
        }

        public static Scene BuildScene(string path)
        {
            var folder = SceneBuilderSteps.FolderOf(path);
            SceneBuilderSteps.RefuseInPlayMode(SceneKind);
            var samples = FindSampleEffects();
            if (samples.Count == 0)
            {
                throw new InvalidOperationException(
                    "no Effekseer effect was found in " + string.Join(", ", SearchFolders()) + "; import the samples of the Effekseer package from the Package Manager and build again");
            }

            SceneBuilderSteps.EnsureFolder(folder);
            var effects = SaveEffectAssets(samples, EffectsFolder(path));
            var scene = SceneBuilderSteps.NewEmptyScene();
            PopulateScene(scene, effects);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{LogTag} built '{path}' with {effects.Count} sample effects; press Play and watch the Console for the effects played");
            return scene;
        }

        // Effekseer のパッケージの中と、Package Manager から取り込んだその見本の置き場から探す。
        public static string[] SearchFolders()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(Efk.EffekseerEffectAsset).Assembly);
            if (package == null)
            {
                throw new InvalidOperationException("Effekseer is not installed as a package; add it to Packages/manifest.json as the README says");
            }

            var folders = new List<string> { package.assetPath };
            var imported = SamplesRoot + "/" + package.displayName;
            if (AssetDatabase.IsValidFolder(imported))
            {
                folders.Add(imported);
            }

            return folders.ToArray();
        }

        public static IReadOnlyList<Efk.EffekseerEffectAsset> FindSampleEffects()
        {
            // 型で探すと、この kit の同じ名前の型も引っかかるので、読み込んだ型で Effekseer のものだけに絞る。
            return AssetDatabase.FindAssets("t:" + typeof(Efk.EffekseerEffectAsset).Name, SearchFolders())
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Efk.EffekseerEffectAsset>)
                .Where(effect => effect != null)
                .ToArray();
        }

        // 見本は別のフォルダに同じ名前のものがあり得るので、ファイル名がぶつかったら後ろに番号を付ける。
        public static string[] AssetFileNames(IReadOnlyList<string> names)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            var invalid = Path.GetInvalidFileNameChars();
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new string[names.Count];
            for (var i = 0; i < names.Count; i++)
            {
                var stem = new string((names[i] ?? string.Empty).Select(c => Array.IndexOf(invalid, c) >= 0 || c == '/' ? '_' : c).ToArray()).Trim();
                if (stem.Length == 0)
                {
                    stem = "Effect";
                }

                var candidate = stem;
                for (var n = 2; !used.Add(candidate); n++)
                {
                    candidate = stem + "_" + n;
                }

                result[i] = candidate + AssetExtension;
            }

            return result;
        }

        // 組み直しても、既にあるアセットは Inspector で変えた速さ・大きさ・色ごと使い続け、エフェクトだけを差し直す。
        public static IReadOnlyList<EffekseerEffectAsset> SaveEffectAssets(IReadOnlyList<Efk.EffekseerEffectAsset> samples, string folder)
        {
            if (samples == null)
            {
                throw new ArgumentNullException(nameof(samples));
            }

            SceneBuilderSteps.EnsureFolder(folder);
            var files = AssetFileNames(samples.Select(sample => sample == null ? null : sample.name).ToArray());
            var saved = new List<EffekseerEffectAsset>(samples.Count);
            for (var i = 0; i < samples.Count; i++)
            {
                if (samples[i] == null)
                {
                    throw new ArgumentException("sample " + i + " is missing", nameof(samples));
                }

                var path = folder + "/" + files[i];
                var asset = AssetDatabase.LoadAssetAtPath<EffekseerEffectAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<EffekseerEffectAsset>();
                    asset.Effect = samples[i];
                    AssetDatabase.CreateAsset(asset, path);
                }
                else if (asset.Effect != samples[i])
                {
                    asset.Effect = samples[i];
                    EditorUtility.SetDirty(asset);
                }

                saved.Add(asset);
            }

            AssetDatabase.SaveAssets();
            return saved;
        }

        public static EffekseerShowcase PopulateScene(Scene scene, IReadOnlyList<EffectAsset> effects)
        {
            SceneBuilderSteps.RequireLoaded(scene);
            if (effects == null)
            {
                throw new ArgumentNullException(nameof(effects));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the effekseer demo scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var showcase = new GameObject(ShowcaseName).AddComponent<EffekseerShowcase>();
            showcase.Effects = effects.Select(effect => new EffectReference(effect)).ToArray();
            SceneManager.MoveGameObjectToScene(showcase.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.transform.position = CameraPosition(effects.Count, showcase.Columns, showcase.Spacing);
            camera.transform.LookAt(new Vector3(0f, CameraTargetHeight, 0f), Vector3.up);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return showcase;
        }

        // 並びの広い方の幅に応じて手前へ引き、斜め上から全体が入るようにする。
        public static Vector3 CameraPosition(int count, int columns, float spacing)
        {
            var extent = 0f;
            if (count > 0)
            {
                var first = EffekseerShowcase.SlotOffset(0, count, columns, spacing);
                var last = EffekseerShowcase.SlotOffset(count - 1, count, columns, spacing);
                extent = Mathf.Max(Mathf.Abs(first.x) * 2f, Mathf.Abs(last.z - first.z));
            }

            var distance = extent + CameraMargin;
            return new Vector3(0f, CameraTargetHeight + (distance * 0.5f), -distance);
        }
    }
}
