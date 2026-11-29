using System;
using System.Collections.Generic;
using System.IO;
using Tactics.Core;
using Tactics.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactics.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、地図の JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class TacticsSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Tactics/Build Scene";
        public const string ScenePathArgument = "-tacticsScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Tactics/Scenes/Tactics.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Tactics";
        public const string MainCameraTag = "MainCamera";

        public static readonly Vector3 LightEulerAngles = new Vector3(60f, -30f, 0f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Tactics.Editor.TacticsSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        // core に保存先の引数を読んで Assets の外を断る型が無いので、topdown の TopDownSceneBuilder と同じものをここで持つ。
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

        public static TacticsContent LoadContent()
        {
            return LoadContent(default);
        }

        // 空の欄はキットのファイルで埋めて読む。Play の Awake と同じ埋め方にし、組んだ盤と遊ぶ盤を食い違わせないため。
        public static TacticsContent LoadContent(TacticsDataFiles data)
        {
            var problems = new List<string>();
            var content = TacticsBootstrap.LoadContent(data.WithKitFiles(), problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return content;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, default);
        }

        // data はブートストラップの欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら default を渡す。
        public static Scene BuildScene(string path, TacticsDataFiles data)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the tactics scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, LoadContent(data), data);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the tactics scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{TacticsLog.Tag} built '{path}'; press Play, move the cursor with WASD, the arrow keys or the left stick, confirm with Enter or Space, cancel with Esc and end the turn with E");
            return scene;
        }

        public static TacticsBootstrap PopulateScene(Scene scene, TacticsContent content)
        {
            return PopulateScene(scene, content, default);
        }

        public static TacticsBootstrap PopulateScene(Scene scene, TacticsContent content, TacticsDataFiles data)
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
                throw new InvalidOperationException("the tactics scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            // 見た目を置くための仮の進行。シーンに残すのは見た目だけで、Play で読み直した内容から進行を作り直す。
            var game = new TacticsGame(content, new TacticsUtilityAi());

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<TacticsBootstrap>();
            bootstrap.UseData(data);
            SceneManager.MoveGameObjectToScene(host, scene);

            var stage = TacticsStage.Create(game, bootstrap.Look);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);
            TacticsBootstrap.Aim(camera, stage.transform.position, content.Rules);

            bootstrap.Wire(stage, camera);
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
