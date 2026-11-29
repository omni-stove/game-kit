using System;
using System.Collections.Generic;
using Tactics.Core;
using Tactics.Editor;
using Tactics.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Tactics.Samples.Demo.Editor
{
    // キットのシーンビルダーにサンプルの JSON を渡して組む。盤・ユニット・調整値をキットの Resources/Tactics ではなく
    // サンプルの Resources/TacticsDemo から読ませ、ゲームがキットの JSON を置き換える手本にするため。
    public static class TacticsDemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Tactics/Build Demo Sample Scene";
        public const string AssemblyName = "Tactics.Samples.Demo.Editor";
        public const string ScenePathArgument = "-tacticsDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "TacticsDemo.unity";

        // キットの Resources/Tactics と同じフォルダ名にしないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
        public const string ResourcesFolder = "TacticsDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the tactics kit from the Package Manager first");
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

        // -executeMethod Tactics.Samples.Demo.Editor.TacticsDemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return TacticsSceneBuilder.ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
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

        // 1 つでも欠けていればキットのファイルで黙って埋めずに断る。サンプルの盤とキットのユニットが混ざると、
        // どちらの JSON の誤りかが分からなくなるため。
        public static TacticsDataFiles LoadData()
        {
            var data = TacticsDataFiles.FromResources(ResourcesFolder);
            var missing = new List<string>();
            if (data.Rules == null)
            {
                missing.Add(TacticsResources.RulesFile);
            }

            if (data.Terrain == null)
            {
                missing.Add(TacticsResources.TerrainFile);
            }

            if (data.Units == null)
            {
                missing.Add(TacticsResources.UnitsFile);
            }

            if (data.Ai == null)
            {
                missing.Add(TacticsResources.AiFile);
            }

            if (data.Map == null)
            {
                missing.Add(TacticsResources.MapFile);
            }

            if (data.InputActions == null)
            {
                missing.Add(TacticsResources.InputActionsFile);
            }

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "the Demo sample has no " + string.Join(", ", missing) + " JSON under Resources/" + ResourcesFolder + "; import the sample again");
            }

            return data;
        }

        public static TacticsContent LoadContent()
        {
            return TacticsSceneBuilder.LoadContent(LoadData());
        }

        public static Scene BuildScene(string path)
        {
            return TacticsSceneBuilder.BuildScene(path, LoadData());
        }

        public static TacticsBootstrap PopulateScene(Scene scene)
        {
            var data = LoadData();
            return TacticsSceneBuilder.PopulateScene(scene, TacticsSceneBuilder.LoadContent(data), data);
        }
    }
}
