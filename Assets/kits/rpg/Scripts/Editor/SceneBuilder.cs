using System;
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
        public const string SceneKind = "rpg";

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

        // ゲームやサンプルのビルダーが自分の引数名と保存先で同じ読み方をするための口。
        public static string ResolveScenePath(string[] args, string argument, string defaultPath)
        {
            // core は既定の保存先を確かめないが、このキットは呼ぶ側が渡した既定も組む前に断ってきたので、その約束を残す。
            GameKit.Editor.ScenePathArgument.Validate(defaultPath);
            return GameKit.Editor.ScenePathArgument.Resolve(args, argument, defaultPath);
        }

        // 空の欄はキットのファイルで埋めて読む。Play と同じ埋め方にし、組んだときに読めた冒険と遊ぶ冒険を食い違わせないため。
        // 読めなければ TuningJsonException か ArgumentException のまま断り、遊べないシーンを保存しない。
        public static MenuSpec CheckData(DataFileSet data)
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
            return BuildScene(path, DataFiles.Create());
        }

        // data はブートストラップと冒険の欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら DataFiles.Create() の空の組を渡す。
        // SceneBuilderSteps.Begin でまとめて始めないのは、遊べない JSON で保存先のフォルダを作ったり開いているシーンを閉じたりしないよう、フォルダを作る前に JSON を確かめるため。
        public static Scene BuildScene(string path, DataFileSet data)
        {
            var folder = GameKit.Editor.SceneBuilderSteps.FolderOf(path);
            GameKit.Editor.SceneBuilderSteps.RefuseInPlayMode(SceneKind);
            CheckData(data);
            GameKit.Editor.SceneBuilderSteps.EnsureFolder(folder);
            var scene = GameKit.Editor.SceneBuilderSteps.NewEmptyScene();
            PopulateScene(scene, data);
            GameKit.Editor.SceneBuilderSteps.Save(scene, path, SceneKind);
            Debug.Log(
                Log.Tag + " built '" + path + "'; press Play, choose with the arrow keys and Enter, walk with WASD or the arrow keys, "
                + "talk with Enter, Space or E and open the menu with Esc");
            return scene;
        }

        public static Adventure PopulateScene(Scene scene)
        {
            return PopulateScene(scene, DataFiles.Create());
        }

        public static Adventure PopulateScene(Scene scene, DataFileSet data)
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
    }
}
