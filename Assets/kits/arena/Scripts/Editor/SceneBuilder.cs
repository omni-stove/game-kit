using System;
using System.Collections.Generic;
using System.IO;
using Arena.Core;
using Arena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arena.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、ステージの JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Arena/Build Scene";
        public const string ScenePathArgument = "-arenaScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Arena/Scenes/Arena.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Arena";
        public const string LoadoutName = "Loadout";
        public const string MainCameraTag = "MainCamera";

        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Arena.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、シーンの見た目と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, Files files)
        {
            return BuildScene(path, files, null);
        }

        // configure はステージを置く前に、組んだブートストラップの設定 (セーブのスロットなど) を替えるために呼ぶ。null なら替えない。
        public static Scene BuildScene(string path, Files files, Action<Bootstrap> configure)
        {
            ValidateScenePath(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the arena scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, LoadContent(files), files, configure);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the arena scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{Log.Tag} built '{path}'; press Play, pick the parts with the arrow keys and press Enter to fight the next opponent, "
                + "move with WASD or the left stick, jump with Space, air dash with Shift, shoot the gun, bomb and pod with J, K and L, "
                + "and press Enter to go back to the parts once the match ends");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, new Files());
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, Files files)
        {
            return PopulateScene(scene, content, files, null);
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, Files files, Action<Bootstrap> configure)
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
                throw new InvalidOperationException("the arena scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.gameObject.AddComponent<AudioListener>();
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            configure?.Invoke(bootstrap);
            SceneManager.MoveGameObjectToScene(host, scene);

            // 組み替え画面は ArenaSignals.Loadout を購読するだけなので、ブートストラップへつながず並べて置く。ゲームの画面に替えるときはこれを消す。
            var loadout = new GameObject(LoadoutName).AddComponent<LoadoutScreen>();
            SceneManager.MoveGameObjectToScene(loadout.gameObject, scene);

            // 見た目を置くための仮の試合。勝ち抜き戦の最初の回にするのは、セーブの無い Play で最初に戦う回のステージを組み直さずに使うため。
            // シーンに残すのは見た目だけで、Play で読み直した内容から試合を作り直す。
            var problems = new List<string>();
            var round = bootstrap.ReadTournament(content, problems).Rounds[0];
            var game = bootstrap.CreateGame(content, round, problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(problem);
            }

            // 新しいカメラは画面の大きさを知らず縦横比が決まらないので、よくある横長の比で置き、Play では実際の比で置き直す。
            var pose = CameraRig.Frame(game, Game.FirstId, camera.fieldOfView, CameraRig.DefaultAspect);
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);

            var stage = ArenaStage.Create(game, bootstrap.Look);
            stage.Sync(game, camera);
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
