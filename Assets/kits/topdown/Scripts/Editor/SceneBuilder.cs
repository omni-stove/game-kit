using System;
using System.Collections.Generic;
using GameKit.Editor;
using GameKit.Runtime;
using TopDown.Core;
using TopDown.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TopDown.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、部屋の並びの JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Top Down/Build Scene";
        public const string ScenePathArgument = "-topDownScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/TopDown/Scenes/TopDown.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "TopDown";
        public const string MainCameraTag = "MainCamera";

        // SceneBuilderSteps がログと例外に出すシーンの種類。
        public const string SceneKind = "top-down";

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

        // -executeMethod TopDown.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, ResourcePaths.NewFiles());
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、シーンの見た目と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, DataFileSet files)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            ResourcePaths.RequireKitFiles(files, nameof(files));
            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), files);
            SceneBuilderSteps.Save(scene, path, SceneKind);
            // 操作のキーは input.json が決めるので、ここには書かない。
            Debug.Log($"{Log.Tag} built '{path}'; press Play to try it");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ResourcePaths.NewFiles());
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files)
        {
            ResourcePaths.RequireKitFiles(files, nameof(files));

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
            var game = new Game(content);

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;

            // 聞き手が無いと、カタログにクリップを入れても効果音と曲が聞こえないので、映すカメラに付ける。
            camera.gameObject.AddComponent<AudioListener>();
            var spawn = game.Player.Position.ToUnity();
            camera.transform.position = spawn + content.Spec.CameraOffset.ToUnity();
            camera.transform.LookAt(spawn + (Vector3.up * (content.Spec.PlayerHeight * 0.5f)), Vector3.up);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            SceneManager.MoveGameObjectToScene(host, scene);

            var stage = ArenaStage.Create(game, bootstrap.Look);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);

            bootstrap.Wire(stage, camera);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
