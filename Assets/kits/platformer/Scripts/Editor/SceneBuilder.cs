using System;
using System.Collections.Generic;
using System.IO;
using Platformer.Core;
using Platformer.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Platformer.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Platformer/Build Scene";
        public const string ScenePathArgument = "-platformerScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Platformer/Scenes/Platformer.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Platformer";
        public const string MainCameraTag = "MainCamera";

        // 仮の形は光で陰の付く材質なので、カメラ (-Z から +Z を向く) の手前上から斜めに当てて、箱の正面を明るく見せる。
        public static readonly Vector3 LightEulerAngles = new Vector3(30f, -30f, 0f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Platformer.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        // core に保存先の引数を読んで Assets の外を断る型が無いので、topdown の SceneBuilder と同じものをここで持つ。
        public static string ResolveScenePath(string[] args)
        {
            return ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
        }

        // ゲームのビルダーが自分の引数名と保存先で同じ読み方をできるよう、引数名と既定の保存先を受ける形も開ける。
        public static string ResolveScenePath(string[] args, string argument, string defaultPath)
        {
            if (string.IsNullOrWhiteSpace(argument))
            {
                throw new ArgumentException("the argument name must not be empty", nameof(argument));
            }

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

        public static Content LoadContent()
        {
            return LoadContent(new Files());
        }

        public static Content LoadContent(Files files)
        {
            var problems = new List<string>();
            var content = Bootstrap.LoadContent(files, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return content;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, new Files());
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの位置と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, Files files)
        {
            ValidateScenePath(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the platformer scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, LoadContent(files), files);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the platformer scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{Log.Tag} built '{path}'; press Play, run with A/D or the arrow keys or the left stick, jump with Space, attack with J, dash with left Shift once gained, restart with Enter");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, new Files());
        }

        // 部屋 (Stage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, Files files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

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
                throw new InvalidOperationException("the platformer scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            // 始まりの部屋に自機を置いた仮の進行で、Play の最初のフレームと同じ所を映しておく。セーブは保存先を渡さずこの進行の中にだけ残る。
            var game = new Game(content);
            var focus = game.Player.Body.Box.Center;
            SideCamera.Frame(camera, new Vector2(focus.X, focus.Y), new Vector2(game.Grid.Width, game.Grid.Height), content.Spec.CameraHeight);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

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
