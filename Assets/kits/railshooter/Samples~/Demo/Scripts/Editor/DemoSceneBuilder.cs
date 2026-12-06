using System;
using System.Collections.Generic;
using RailShooter.Core;
using RailShooter.Editor;
using RailShooter.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RailShooter.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rail Shooter Demo/Build Scene";
        public const string AssemblyName = "RailShooter.Samples.Demo.Editor";
        public const string ScenePathArgument = "-railShooterDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "RailShooterDemo.unity";
        public const string ResourcesFolder = "RailShooterDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the Rail Shooter Kit from the Package Manager first");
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

        // -executeMethod RailShooter.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return SceneBuilder.ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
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
            Check(files.Paths, ResourcePaths.PathsFile, missing);
            Check(files.Enemies, ResourcePaths.EnemiesFile, missing);
            Check(files.Stages, ResourcePaths.StagesFile, missing);
            Check(files.View, ResourcePaths.ViewFile, missing);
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

        // 遊ぶステージの id をコードに書かず stages.json の先頭から取るのは、JSON を書き換えるだけでステージを替えられるようにするため。
        public static string FirstStageId(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var stages = content.Stages.Stages;
            if (stages.Count == 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample's " + ResourcePaths.StagesFile + ".json under Resources/" + ResourcesFolder + " has no stage to fly");
            }

            return stages[0].Id;
        }

        public static Scene BuildScene(string path)
        {
            var files = LoadFiles();
            // 誤りはキットのビルダーが組むときにログへ出すので、ステージを選ぶための読み込みでは捨てて二重に出さない。
            var content = Bootstrap.LoadContent(files, new List<string>());
            return SceneBuilder.BuildScene(path, files, FirstStageId(content));
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            var content = SceneBuilder.LoadContent(files);
            return SceneBuilder.PopulateScene(scene, content, SceneBuilder.LoadView(files), files, FirstStageId(content));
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
