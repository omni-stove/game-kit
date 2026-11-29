using System;
using System.Collections.Generic;
using TopDown.Core;
using TopDown.Editor;
using TopDown.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class TopDownDemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Top Down Demo/Build Scene";
        public const string AssemblyName = "TopDown.Samples.Demo.Editor";
        public const string ScenePathArgument = "-topDownDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "TopDownDemo.unity";
        public const string ResourcesFolder = "TopDownDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the Top-Down Action Kit from the Package Manager first");
                return root + "/" + ScenesFolderName + "/" + SceneFileName;
            }
        }

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod TopDown.Samples.Demo.Editor.TopDownDemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return TopDownSceneBuilder.ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
        }

        public static string RootOf(string asmdefPath)
        {
            if (string.IsNullOrWhiteSpace(asmdefPath))
            {
                return null;
            }

            var folder = asmdefPath.Replace('\\', '/');
            for (var i = 0; i <= _asmdefDepth; i++)
            {
                var slash = folder.LastIndexOf('/');
                if (slash <= 0)
                {
                    return null;
                }

                folder = folder.Substring(0, slash);
            }

            return folder.StartsWith("Assets/", StringComparison.Ordinal) ? folder : null;
        }

        // 1 つでも欠けていればキットのファイルで黙って組まれてしまうので、組む前に断る。
        public static TopDownFiles LoadFiles()
        {
            var files = TopDownFiles.FromResources(ResourcesFolder);
            var missing = new List<string>();
            Check(files.Tuning, TopDownResources.TuningFile, missing);
            Check(files.Stamina, TopDownResources.StaminaFile, missing);
            Check(files.Enemies, TopDownResources.EnemiesFile, missing);
            Check(files.Behaviors, TopDownResources.BehaviorsFile, missing);
            Check(files.Rooms, TopDownResources.RoomsFile, missing);
            Check(files.InputActions, TopDownResources.InputActionsFile, missing);
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample is missing " + string.Join(", ", missing) + " under Resources/" + ResourcesFolder + "; import the sample again");
            }

            return files;
        }

        public static TopDownContent LoadContent()
        {
            return TopDownSceneBuilder.LoadContent(LoadFiles());
        }

        public static Scene BuildScene(string path)
        {
            return TopDownSceneBuilder.BuildScene(path, LoadFiles());
        }

        public static TopDownBootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            return TopDownSceneBuilder.PopulateScene(scene, TopDownSceneBuilder.LoadContent(files), files);
        }

        private static void Check(TextAsset asset, string file, List<string> missing)
        {
            if (asset == null)
            {
                missing.Add(file + ".json");
            }
        }
    }
}
