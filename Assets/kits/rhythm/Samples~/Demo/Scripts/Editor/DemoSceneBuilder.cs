using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rhythm.Core;
using Rhythm.Editor;
using Rhythm.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rhythm.Samples.Demo.Editor
{
    // 組み方をキットのビルダーから写さず JSON と譜面を渡すだけにするのは、キットのシーンの組み方が変わってもサンプルが追いつくようにするため。
    public static class DemoSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rhythm Demo/Build Scene";
        public const string AssemblyName = "Rhythm.Samples.Demo.Editor";
        public const string ScenePathArgument = "-rhythmDemoScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "RhythmDemo.unity";
        public const string ResourcesFolder = "RhythmDemo";

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Demo sample of the Rhythm Kit from the Package Manager first");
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

        // -executeMethod Rhythm.Samples.Demo.Editor.DemoSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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
        public static DataFileSet LoadFiles()
        {
            var files = ResourcePaths.FilesIn(ResourcesFolder);
            var missing = new List<string>();
            foreach (var name in files.Names)
            {
                if (files[name] == null)
                {
                    missing.Add(name + ".json");
                }
            }

            if (missing.Count > 0)
            {
                throw Missing(missing);
            }

            return files;
        }

        public static Content LoadContent()
        {
            return SceneBuilder.LoadContent(LoadFiles());
        }

        // サンプルの曲の譜面は、キットの Resources/Rhythm/Charts に無いので、1 つでも欠けていれば遊べない曲になる。組む前に断る。
        public static List<LookEntry<TextAsset>> LoadCharts(Content content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var charts = ResourcePaths.ChartsIn(ResourcesFolder, content.Songs);
            var missing = new List<string>();
            foreach (var song in content.Songs.Songs)
            {
                if (LookEntries.Find(charts, song.ChartId) == null && !missing.Contains(ChartFile(song)))
                {
                    missing.Add(ChartFile(song));
                }
            }

            if (missing.Count > 0)
            {
                throw Missing(missing);
            }

            return charts;
        }

        public static Scene BuildScene(string path)
        {
            var files = LoadFiles();
            return SceneBuilder.BuildScene(path, files, LoadCharts(SceneBuilder.LoadContent(files)));
        }

        public static Bootstrap PopulateScene(Scene scene)
        {
            var files = LoadFiles();
            var content = SceneBuilder.LoadContent(files);
            return SceneBuilder.PopulateScene(scene, content, files, LoadCharts(content));
        }

        private static string ChartFile(SongSpec song)
        {
            return ResourcePaths.ChartsFolder + "/" + song.ChartId + ".json";
        }

        private static InvalidOperationException Missing(List<string> files)
        {
            return new InvalidOperationException(
                "the Demo sample is missing " + string.Join(", ", files) + " under Resources/" + ResourcesFolder + "; import the sample again");
        }
    }
}
