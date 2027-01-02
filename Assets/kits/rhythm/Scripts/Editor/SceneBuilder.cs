using System;
using System.Collections.Generic;
using GameKit.Runtime;
using Rhythm.Core;
using Rhythm.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rhythm.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rhythm/Build Scene";
        public const string ScenePathArgument = "-rhythmScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Rhythm/Scenes/Rhythm.unity";

        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Rhythm";
        public const string MainCameraTag = "MainCamera";
        public const string SceneKind = "rhythm";

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Rhythm.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            return ResolveScenePath(args, ScenePathArgument, DefaultScenePath);
        }

        // ゲームのビルダーが自分の引数名と保存先で同じ読み方をできるよう、引数名と既定の保存先を受ける形も開ける。
        public static string ResolveScenePath(string[] args, string argument, string defaultPath)
        {
            return GameKit.Editor.ScenePathArgument.Resolve(args, argument, defaultPath);
        }

        public static Content LoadContent()
        {
            return LoadContent(ResourcePaths.NewFiles());
        }

        public static Content LoadContent(DataFileSet files)
        {
            var problems = new List<string>();
            var content = Bootstrap.LoadContent(files, problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return content;
        }

        // 遊べない譜面は Play で曲を選ぶまで気付けないので、組むときに全部の曲の譜面を読んで知らせる。誤りは返し、エラーとしても出す。
        public static List<string> CheckCharts(Content content, IReadOnlyList<LookEntry<TextAsset>> charts)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            var problems = new List<string>();
            foreach (var song in content.Songs.Songs)
            {
                ChartFiles.NewGame(content.Spec, song, charts, problems);
            }

            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return problems;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, ResourcePaths.NewFiles());
        }

        // ゲームの JSON と譜面をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直す。
        public static Scene BuildScene(string path, DataFileSet files, IReadOnlyList<LookEntry<TextAsset>> charts = null)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var content = LoadContent(files);
            CheckCharts(content, charts);
            var scene = GameKit.Editor.SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, content, files, charts);
            GameKit.Editor.SceneBuilderSteps.Save(scene, path, SceneKind);
            Debug.Log($"{Log.Tag} built '{path}'; press Play");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ResourcePaths.NewFiles());
        }

        // レーン (Field) をシーンに置かないのは、ブートストラップが曲を選ぶたびに譜面と遊びの値から作り直し、置いたものを拾う欄を持たないため。
        // カメラの映す範囲もレーンに合わせて Play で決めるので、ここでは正射影にするだけにする。
        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files, IReadOnlyList<LookEntry<TextAsset>> charts = null)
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
                throw new InvalidOperationException("the rhythm scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            // KitHost を置いておくのは、作り手が手触り・音・一時停止の欄をインスペクターで替えられるようにするため。保存先の頭は空のままにし、Play ではブートストラップが用意する。
            var host = new GameObject(BootstrapName);
            host.AddComponent<KitHost>();
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files, charts);
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
