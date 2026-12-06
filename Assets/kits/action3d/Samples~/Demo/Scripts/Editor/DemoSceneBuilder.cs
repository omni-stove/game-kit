using System;
using System.Collections.Generic;
using Action3D.Core;
using Action3D.Editor;
using Action3D.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Action3D.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Action 3D Demo/Build Scene";
        public const string AssemblyName = "Action3D.Samples.Demo.Editor";
        public const string ScenePathArgument = "-action3dDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "Action3DDemo.unity";
        public const string ResourcesFolder = "Action3DDemo";

        // キットと同じ名前のセーブを読むと、キットの星を知らない星として断ったうえでサンプルの星で書き潰すので、名前を分ける。
        public const string SaveSlot = "action3d-demo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the 3D Action Kit from the Package Manager first");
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

        // -executeMethod Action3D.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            if (args == null || Array.IndexOf(args, ScenePathArgument) < 0)
            {
                return DefaultScenePath;
            }

            // 引数があるときに既定の保存先を求めないのは、サンプルの asmdef が Assets の外にあっても保存先を渡せば組めるようにするため。
            return SceneBuilder.ResolveScenePath(args, ScenePathArgument, null);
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
        public static Files LoadFiles()
        {
            var files = Files.FromResources(ResourcesFolder);
            var missing = new List<string>();
            Check(files.Tuning, ResourcePaths.TuningFile, missing);
            Check(files.Enemies, ResourcePaths.EnemiesFile, missing);
            Check(files.Stages, ResourcePaths.StagesFile, missing);
            Check(files.Camera, ResourcePaths.CameraFile, missing);
            Check(files.InputActions, ResourcePaths.InputActionsFile, missing);
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample is missing " + string.Join(", ", missing) + " under Resources/" + ResourcesFolder + "; import the sample again");
            }

            return files;
        }

        public static Content LoadContent()
        {
            return SceneBuilder.LoadContent(LoadFiles());
        }

        public static OrbitSpec LoadOrbit()
        {
            return SceneBuilder.LoadOrbit(LoadFiles());
        }

        public static Scene BuildScene(string path)
        {
            return SceneBuilder.BuildScene(path, LoadFiles(), SaveSlot);
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            return SceneBuilder.PopulateScene(scene, SceneBuilder.LoadContent(files), SceneBuilder.LoadOrbit(files), files, SaveSlot);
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
