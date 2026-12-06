using System;
using System.Collections.Generic;
using Rpg.Core;
using Rpg.Editor;
using Rpg.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rpg.Samples.Demo.Editor
{
    // キットのシーンビルダーにサンプルの JSON を渡して組む。内容・フィールド・メニュー・文・入力・セーブスロットをキットの Resources/Rpg ではなく
    // サンプルの Resources/RpgDemo から読ませ、ゲームがキットの JSON を置き換える手本にするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rpg/Build Demo Sample Scene";
        public const string AssemblyName = "Rpg.Samples.Demo.Editor";
        public const string ScenePathArgument = "-rpgDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "RpgDemo.unity";

        // キットの Resources/Rpg と同じフォルダ名にしないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
        public const string ResourcesFolder = "RpgDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the rpg kit from the Package Manager first");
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

        // -executeMethod Rpg.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // 1 つでも欠けていればキットのファイルで黙って埋めずに断る。サンプルの冒険にキットの文や地図が混ざると、
        // どちらの JSON の誤りかが分からず、キットの冒険のセーブを読みにいくことにもなるため。
        public static DataFiles LoadData()
        {
            var data = DataFiles.FromResources(ResourcesFolder);
            var missing = new List<string>();
            foreach (var file in ContentFiles.All)
            {
                Require(data.Get(file), ContentFiles.NameOf(file), missing);
            }

            foreach (var file in FieldFiles.All)
            {
                Require(data.Get(file), FieldFiles.NameOf(file), missing);
            }

            Require(data.InputActions, ResourcePaths.InputActionsFile, missing);
            Require(data.ScreenInput, ResourcePaths.ScreenInputFile, missing);
            Require(data.Menu, ResourcePaths.MenuFile, missing);
            Require(data.Strings, ResourcePaths.StringsFile, missing);
            Require(data.SaveSlots, ResourcePaths.SaveSlotsFile, missing);
            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample has no " + string.Join(", ", missing) + " JSON under Resources/" + ResourcesFolder + "; import the sample again");
            }

            return data;
        }

        public static Scene BuildScene(string path)
        {
            return SceneBuilder.BuildScene(path, LoadData());
        }

        public static Adventure PopulateScene(Scene scene)
        {
            return SceneBuilder.PopulateScene(scene, LoadData());
        }

        private static void Require(TextAsset asset, string file, List<string> missing)
        {
            if (asset == null)
            {
                missing.Add(file);
            }
        }
    }
}
