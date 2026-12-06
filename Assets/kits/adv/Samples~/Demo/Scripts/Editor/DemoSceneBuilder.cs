using System;
using System.Collections.Generic;
using Adv.Core;
using Adv.Editor;
using Adv.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Adv.Samples.Demo.Editor
{
    // キットのシーンビルダーにサンプルの JSON を渡して組む。事件・文・入力・セーブスロットをキットの Resources/Adv ではなく
    // サンプルの Resources/AdvDemo から読ませ、ゲームがキットの JSON を置き換える手本にするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Adv/Build Demo Sample Scene";
        public const string AssemblyName = "Adv.Samples.Demo.Editor";
        public const string ScenePathArgument = "-advDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "AdvDemo.unity";

        // キットの Resources/Adv と同じフォルダ名にしないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
        public const string ResourcesFolder = "AdvDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the adv kit from the Package Manager first");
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

        // -executeMethod Adv.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // 1 つでも欠けていればキットのファイルで黙って埋めずに断る。サンプルの事件にキットの文やセーブが混ざると、
        // どちらの JSON の誤りかが分からず、キットの事件のセーブを読みにいくことにもなるため。
        public static DataFiles LoadData()
        {
            var data = DataFiles.FromResources(ResourcesFolder);
            var missing = new List<string>();
            foreach (var (asset, file) in new[]
            {
                (data.Characters, CaseFiles.CharactersFile),
                (data.Places, CaseFiles.PlacesFile),
                (data.Evidence, CaseFiles.EvidenceFile),
                (data.Scripts, CaseFiles.ScriptsFile),
                (data.Chapters, CaseFiles.ChaptersFile),
                (data.InputActions, ResourcePaths.InputActionsFile),
                (data.Strings, ResourcePaths.StringsFile),
                (data.SaveSlots, ResourcePaths.SaveSlotsFile),
            })
            {
                if (asset == null)
                {
                    missing.Add(file);
                }
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample has no " + string.Join(", ", missing) + " JSON under Resources/" + ResourcesFolder + "; import the sample again");
            }

            return data;
        }

        public static CaseContent LoadContent()
        {
            return SceneBuilder.LoadContent(LoadData());
        }

        public static Scene BuildScene(string path)
        {
            return SceneBuilder.BuildScene(path, LoadData());
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var data = LoadData();
            return SceneBuilder.PopulateScene(scene, SceneBuilder.LoadContent(data), data);
        }
    }
}
