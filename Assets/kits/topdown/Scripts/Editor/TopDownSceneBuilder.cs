using System;
using System.Collections.Generic;
using System.IO;
using TopDown.Core;
using TopDown.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、部屋の並びの JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class TopDownSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Top Down/Build Scene";
        public const string ScenePathArgument = "-topDownScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/TopDown/Scenes/TopDown.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "TopDown";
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

        // -executeMethod TopDown.Editor.TopDownSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        // core に保存先の引数を読んで Assets の外を断る型が無いので、Minimal サンプルの MinimalSceneBuilder と同じものをここで持つ。
        public static string ResolveScenePath(string[] args)
        {
            if (args == null)
            {
                return DefaultScenePath;
            }

            string path = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] != ScenePathArgument)
                {
                    continue;
                }

                if (path != null)
                {
                    throw new ArgumentException(ScenePathArgument + " is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException(ScenePathArgument + " needs a scene path after it", nameof(args));
                }

                path = args[i + 1].Replace('\\', '/');
                i++;
            }

            if (path == null)
            {
                return DefaultScenePath;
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

        public static TopDownContent LoadContent()
        {
            var problems = new List<string>();
            var content = TopDownBootstrap.LoadContentFromResources(problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return content;
        }

        public static Scene BuildScene(string path)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the top-down scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, LoadContent());
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the top-down scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{TopDownLog.Tag} built '{path}'; press Play, move with WASD or the left stick, dodge with Space, attack with J or the left mouse button");
            return scene;
        }

        public static TopDownBootstrap PopulateScene(Scene scene, TopDownContent content)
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
                throw new InvalidOperationException("the top-down scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            // 見た目を置くための仮の進行。シーンに残すのは見た目だけで、Play で読み直した内容から進行を作り直す。
            var game = new TopDownGame(content);

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            var spawn = TopDownStage.ToUnity(game.Player.Position);
            camera.transform.position = spawn + TopDownStage.ToUnity(content.Spec.CameraOffset);
            camera.transform.LookAt(spawn + (Vector3.up * (content.Spec.PlayerHeight * 0.5f)), Vector3.up);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<TopDownBootstrap>();
            SceneManager.MoveGameObjectToScene(host, scene);

            var stage = TopDownStage.Create(game, bootstrap.Look);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);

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
