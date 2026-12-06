using System;
using System.IO;
using Adv.Core;
using Adv.Runtime;
using GameKit.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Adv.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、事件の JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Adv/Build Scene";
        public const string ScenePathArgument = "-advScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Adv/Scenes/Adv.unity";

        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Adv";
        public const string WindowName = "MessageWindow";
        public const string MainCameraTag = "MainCamera";

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Adv.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        // core に保存先の引数を読んで Assets の外を断る型が無いので、tactics の Tactics.Editor.SceneBuilder と同じものをここで持つ。
        public static string ResolveScenePath(string[] args)
        {
            return ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
        }

        // ゲームやサンプルのビルダーが自分の引数名と保存先で同じ読み方をするための口。
        public static string ResolveScenePath(string[] args, string argument, string defaultPath)
        {
            if (string.IsNullOrWhiteSpace(argument) || !argument.StartsWith("-", StringComparison.Ordinal))
            {
                throw new ArgumentException("the scene path argument must start with '-': '" + argument + "'", nameof(argument));
            }

            ValidateScenePath(defaultPath);
            if (args == null)
            {
                return defaultPath;
            }

            string path = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] != argument)
                {
                    continue;
                }

                if (path != null)
                {
                    throw new ArgumentException(argument + " is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException(argument + " needs a scene path after it", nameof(args));
                }

                path = args[i + 1].Replace('\\', '/');
                i++;
            }

            if (path == null)
            {
                return defaultPath;
            }

            ValidateScenePath(path);
            return path;
        }

        public static void ValidateScenePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("the scene path must not be empty", nameof(path));
            }

            if (!path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.Ordinal)
                || path.Contains("//")
                || Array.IndexOf(path.Split('/'), "..") >= 0
                || Array.IndexOf(path.Split('/'), ".") >= 0)
            {
                throw new ArgumentException("the scene path must be a .unity file under Assets/ without '.', '..' or empty folders: '" + path + "'", nameof(path));
            }
        }

        public static CaseContent LoadContent()
        {
            return LoadContent(default);
        }

        // 空の欄はキットのファイルで埋めて読む。Play の Awake と同じ埋め方にし、組んだときに読めた事件と遊ぶ事件を食い違わせないため。
        // 事件には既定の中身が無いので、読めなければ TuningJsonException か ArgumentException のまま断り、遊べないシーンを保存しない。
        public static CaseContent LoadContent(DataFiles data)
        {
            return Bootstrap.LoadContent(data.WithResources());
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, default);
        }

        // data はブートストラップの欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら default を渡す。
        public static Scene BuildScene(string path, DataFiles data)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the adv scene");
            }

            var content = LoadContent(data);
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, content, data);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the adv scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{Log.Tag} built '{path}'; press Play, choose with the arrow keys and Enter, save from the list opened with M");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, CaseContent content)
        {
            return PopulateScene(scene, content, default);
        }

        // content は組む前に読めることを確かめた事件。シーンには残さず、Play で欄のファイルから読み直す。
        public static Bootstrap PopulateScene(Scene scene, CaseContent content, DataFiles data)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the adv scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.orthographic = true;
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            SceneManager.MoveGameObjectToScene(host, scene);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.UseData(data);

            var window = new GameObject(WindowName).AddComponent<MessageWindow>();
            window.transform.SetParent(host.transform, false);

            var stage = NovelStageView.Create(host.transform, bootstrap.Look);

            bootstrap.Wire(window, stage, camera);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            var parent = slash > 0 ? folder.Substring(0, slash) : null;
            if (parent == null)
            {
                throw new ArgumentException("the folder must be under Assets: '" + folder + "'", nameof(folder));
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
