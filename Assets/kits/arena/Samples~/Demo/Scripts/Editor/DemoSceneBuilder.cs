using System;
using System.Collections.Generic;
using Arena.Core;
using Arena.Editor;
using Arena.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arena.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Arena Demo/Build Scene";
        public const string AssemblyName = "Arena.Samples.Demo.Editor";
        public const string ScenePathArgument = "-arenaDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "ArenaDemo.unity";
        public const string ResourcesFolder = "ArenaDemo";

        // キットのシーンと同じスロットに書くと、パーツの一覧が違う所持を互いに読めず、どちらも最初からになるので分ける。
        public const string PartsSlot = "arena-demo-parts";
        public const string ProgressSlot = "arena-demo-tournament";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the Arena Robot Battle Kit from the Package Manager first");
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

        // -executeMethod Arena.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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
            Check(files.Parts, ResourcePaths.PartsFile, missing);
            Check(files.Robots, ResourcePaths.RobotsFile, missing);
            Check(files.Stages, ResourcePaths.StagesFile, missing);
            Check(files.Behaviors, ResourcePaths.BehaviorsFile, missing);
            Check(files.Starter, ResourcePaths.StarterFile, missing);
            Check(files.Tournament, ResourcePaths.TournamentFile, missing);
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

        public static Scene BuildScene(string path)
        {
            return SceneBuilder.BuildScene(path, LoadFiles(), Configure);
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            return SceneBuilder.PopulateScene(scene, SceneBuilder.LoadContent(files), files, Configure);
        }

        public static void Configure(Bootstrap bootstrap)
        {
            if (bootstrap == null)
            {
                throw new ArgumentNullException(nameof(bootstrap));
            }

            bootstrap.UseSaveSlots(PartsSlot, ProgressSlot);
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
