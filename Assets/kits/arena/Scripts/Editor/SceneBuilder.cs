using System;
using System.Collections.Generic;
using Arena.Core;
using Arena.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CameraRig = GameKit.Runtime.CameraRig;
using DataFileSet = GameKit.Runtime.DataFileSet;
using SceneBuilderSteps = GameKit.Editor.SceneBuilderSteps;

namespace Arena.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、ステージの JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Arena/Build Scene";
        public const string ScenePathArgument = "-arenaScenePath";

        // ログと例外に出すシーンの種類。
        public const string SceneKind = "arena";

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
            return BuildScene(path, files, null);
        }

        // configure はステージを置く前に、組んだブートストラップの設定 (セーブのスロットなど) を替えるために呼ぶ。null なら替えない。
        public static Scene BuildScene(string path, DataFileSet files, Action<Bootstrap> configure)
        {
            // Begin より前に確かめるのは、誤った引数でフォルダを作ったり開いているシーンを閉じたりしないため。
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), files, configure);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, pick the parts with the arrow keys and press Enter to fight the next opponent, "
                + "move with WASD or the left stick, jump with Space, air dash with Shift, shoot the gun, bomb and pod with J, K and L, "
                + "and press Enter to go back to the parts once the match ends");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ResourcePaths.NewFiles());
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files)
        {
            return PopulateScene(scene, content, files, null);
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files, Action<Bootstrap> configure)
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

            // 追従と手触りの JSON を欄で差し替えられるよう、シーンに置いておく。引きの値は Play で tuning から渡す。
            camera.gameObject.AddComponent<CameraRig>().TargetCamera = camera;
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
            var pose = MatchFraming.Frame(game, Career.PlayerRobotId, camera.fieldOfView, MatchFraming.DefaultAspect);
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);

            var stage = ArenaStage.Create(game, bootstrap.Look);
            stage.Sync(game, camera);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);

            bootstrap.Wire(stage, camera);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
