using System;
using Adv.Core;
using Adv.Runtime;
using GameKit.Editor;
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

        // ログと例外に出すシーンの種類
        public const string Kind = "adv";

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

        public static CaseContent LoadContent()
        {
            return LoadContent(null);
        }

        // 空の欄はキットのファイルで埋めて読む。Play の Awake と同じ埋め方にし、組んだときに読めた事件と遊ぶ事件を食い違わせないため。
        // 事件には既定の中身が無いので、読めなければ TuningJsonException か ArgumentException のまま断り、遊べないシーンを保存しない。
        public static CaseContent LoadContent(DataFileSet data)
        {
            return Bootstrap.LoadContent(ResourcePaths.WithKitFiles(data));
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, null);
        }

        // data はブートストラップの欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら null を渡す。
        // SceneBuilderSteps.Begin を使わないのは、事件を読めるか確かめてから保存先のフォルダを作り、開いているシーンを閉じるため。
        public static Scene BuildScene(string path, DataFileSet data)
        {
            var folder = SceneBuilderSteps.FolderOf(path);
            SceneBuilderSteps.RefuseInPlayMode(Kind);
            var content = LoadContent(data);
            SceneBuilderSteps.EnsureFolder(folder);
            var scene = SceneBuilderSteps.NewEmptyScene();
            PopulateScene(scene, content, data);
            SceneBuilderSteps.Save(scene, path, Kind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, choose with the arrow keys and Enter, save from the list opened with M");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, CaseContent content)
        {
            return PopulateScene(scene, content, null);
        }

        // content は組む前に読めることを確かめた事件。シーンには残さず、Play で欄のファイルから読み直す。
        public static Bootstrap PopulateScene(Scene scene, CaseContent content, DataFileSet data)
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
    }
}
