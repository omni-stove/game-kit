using System;
using System.Collections.Generic;
using GameKit.Editor;
using GameKit.Runtime;
using Tactics.Core;
using Tactics.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tactics.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、地図の JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Tactics/Build Scene";
        public const string ScenePathArgument = "-tacticsScenePath";
        public const string SceneKind = "tactics";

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

        // -executeMethod Tactics.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        public static Content LoadContent()
        {
            return LoadContent(null);
        }

        // 空の欄はキットのファイルで埋めて読む。Play の Awake と同じ埋め方にし、組んだ盤と遊ぶ盤を食い違わせないため。
        public static Content LoadContent(DataFileSet data)
        {
            var problems = new List<string>();
            var content = Bootstrap.LoadContent((data ?? ResourcePaths.EmptyData()).WithResources(ResourcePaths.Folder), problems);
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }

            return content;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, null);
        }

        // data はブートストラップの欄に入れ、Play でもそのファイルを読ませる。キットのファイルを使うなら null を渡す。
        public static Scene BuildScene(string path, DataFileSet data)
        {
            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(data), data);
            SceneBuilderSteps.Save(scene, path, SceneKind);
            Debug.Log($"{Log.Tag} built '{path}'; press Play, move the cursor with WASD, the arrow keys or the left stick, confirm with Enter or Space, cancel with Esc and end the turn with E");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, null);
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet data)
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
            var game = new Game(content, new UtilityAi());

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.UseData(data);
            SceneManager.MoveGameObjectToScene(host, scene);

            var stage = BoardStage.Create(game, bootstrap.Look);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);
            Bootstrap.Aim(camera, stage.transform.position, content.Rules);

            bootstrap.Wire(stage, camera);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
