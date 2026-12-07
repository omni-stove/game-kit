using System;
using System.Collections.Generic;
using Rts.Core;
using Rts.Editor;
using Rts.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rts.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rts Demo/Build Scene";
        public const string AssemblyName = "Rts.Samples.Demo.Editor";
        public const string ScenePathArgument = "-rtsDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "RtsDemo.unity";
        public const string ResourcesFolder = "RtsDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the Real-Time Strategy Kit from the Package Manager first");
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

        // -executeMethod Rts.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // サンプルが替えるファイル。1 つでも欠けていればキットのファイルで黙って組まれてしまうので、組む前に断る。
        // ここに無いファイル (ユニット・建物・戦闘・経済など) はキットのものをそのまま使う。
        public static DataFiles LoadFiles()
        {
            var files = DataFiles.FromResources(ResourcesFolder);
            var missing = new List<string>();
            Check(files.Rules, ResourcePaths.RulesFile, missing);
            Check(files.Maps, ResourcePaths.MapsFile, missing);
            Check(files.View, ResourcePaths.ViewFile, missing);
            Check(files.Strings, ResourcePaths.StringsFile, missing);
            Check(files.Ai, ResourcePaths.AiFile, missing);
            Check(files.Voice, ResourcePaths.VoiceFile, missing);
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

        public static ViewSpec LoadView()
        {
            return SceneBuilder.LoadView(LoadFiles());
        }

        // サンプルの maps は 1 つだけなので、マップの Id を渡さずに最初のマップを遊ぶ。
        public static Scene BuildScene(string path)
        {
            return SceneBuilder.BuildScene(path, LoadFiles(), null);
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            return SceneBuilder.PopulateScene(scene, SceneBuilder.LoadContent(files), SceneBuilder.LoadView(files), files, null);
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
