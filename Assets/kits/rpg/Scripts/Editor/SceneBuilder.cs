using System;
using System.IO;
using GameKit.Runtime;
using Rpg.Core;
using Rpg.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rpg.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、冒険の JSON や部品の欄を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rpg/Build Scene";
        public const string ScenePathArgument = "-rpgScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Rpg/Scenes/Rpg.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string HostName = "Rpg";
        public const string WindowName = "MessageWindow";
        public const string BattleName = "BattleScreen";
        public const string MenuName = "MenuScreen";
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

        // -executeMethod Rpg.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
        }

        // core に保存先の引数を読んで Assets の外を断る型が無いので、adv の Adv.Editor.SceneBuilder と同じものをここで持つ。
        // ゲームやサンプルのビルダーが自分の引数名と保存先で同じ読み方をするための口でもある。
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

        // 空の欄はキットのファイルで埋めて読む。Play と同じ埋め方にし、組んだときに読めた冒険と遊ぶ冒険を食い違わせないため。
        // 読めなければ TuningJsonException か ArgumentException のまま断り、遊べないシーンを保存しない。
        public static MenuSpec CheckData(DataFiles data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            var filled = data.WithResources();
            var content = Bootstrap.LoadContent(filled);
            var field = Bootstrap.LoadField(content, filled);
            return Adventure.LoadMenu(content, field, filled);
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, new DataFiles());
        }

        // data はブートストラップと冒険の欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら空の DataFiles を渡す。
        public static Scene BuildScene(string path, DataFiles data)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the rpg scene");
            }

            CheckData(data);
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, data);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the rpg scene could not be saved to '" + path + "'");
            }

            Debug.Log(
                Log.Tag + " built '" + path + "'; press Play, choose with the arrow keys and Enter, walk with WASD or the arrow keys, "
                + "talk with Enter, Space or E and open the menu with Esc");
            return scene;
        }

        public static Adventure PopulateScene(Scene scene)
        {
            return PopulateScene(scene, new DataFiles());
        }

        public static Adventure PopulateScene(Scene scene, DataFiles data)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the rpg scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.gameObject.AddComponent<AudioListener>();
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(HostName);
            SceneManager.MoveGameObjectToScene(host, scene);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.UseData(data);
            var adventure = host.AddComponent<Adventure>();
            adventure.UseData(data);

            var window = new GameObject(WindowName).AddComponent<MessageWindow>();
            window.transform.SetParent(host.transform, false);
            var view = FieldView.Create(host.transform, bootstrap.Look);
            bootstrap.Wire(window, view, camera);

            var battle = new GameObject(BattleName).AddComponent<BattleScreen>();
            battle.transform.SetParent(host.transform, false);
            battle.Use(camera);
            var menu = new GameObject(MenuName).AddComponent<MenuScreen>();
            menu.transform.SetParent(host.transform, false);
            adventure.Wire(battle, menu);

            EditorSceneManager.MarkSceneDirty(scene);
            return adventure;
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
