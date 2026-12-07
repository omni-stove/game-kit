using System;
using System.Collections.Generic;
using GameKit.Editor;
using GameKit.Runtime;
using RailShooter.Core;
using RailShooter.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RailShooter.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rail Shooter/Build Scene";
        public const string ScenePathArgument = "-railShooterScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/RailShooter/Scenes/RailShooter.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "RailShooter";
        public const string MainCameraTag = "MainCamera";

        // ログと例外に出すシーンの種類。
        public const string SceneKind = "rail shooter";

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

        // -executeMethod RailShooter.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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
            Report(problems);
            return content;
        }

        public static ViewSpec LoadView(DataFileSet files)
        {
            var problems = new List<string>();
            var view = Bootstrap.LoadView(files, problems);
            Report(problems);
            return view;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, ResourcePaths.NewFiles());
        }

        public static Scene BuildScene(string path, DataFileSet files)
        {
            return BuildScene(path, files, StageCatalog.OpeningId);
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの置き場所と遊ぶ中身が揃う。
        // ステージの id も受けるのは、ゲームの stages.json にキットの既定のステージが無いと、組むときと Play の度に無いと断られるため。
        public static Scene BuildScene(string path, DataFileSet files, string stageId)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (string.IsNullOrWhiteSpace(stageId))
            {
                throw new ArgumentException("the stage id must not be empty", nameof(stageId));
            }

            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), LoadView(files), files, stageId);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, move with WASD or the left stick, aim with the arrow keys or the mouse, "
                + "shoot with J or the left mouse button (hold to lock on), roll with Space, restart with Enter");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ViewSpec.Default, ResourcePaths.NewFiles());
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, ViewSpec view, DataFileSet files)
        {
            return PopulateScene(scene, content, view, files, StageCatalog.OpeningId);
        }

        // 道筋の見た目 (Stage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, ViewSpec view, DataFileSet files, string stageId)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            if (string.IsNullOrWhiteSpace(stageId))
            {
                throw new ArgumentException("the stage id must not be empty", nameof(stageId));
            }

            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the rail shooter scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            bootstrap.UseStage(stageId.Trim());
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            PlaceCameraAtStart(camera, content, view, bootstrap.StageId);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        // Play の前のシーンビューでも、始めに見える向きが分かるよう、Play と同じ追い方で道筋の始まりに置く。
        public static void PlaceCameraAtStart(Camera camera, Content content, ViewSpec view, string stageId)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            var problems = new List<string>();
            var stage = Bootstrap.PickStage(content, stageId, problems);
            Report(problems);
            if (stage == null)
            {
                return;
            }

            var game = content.NewGame(stage.Id);
            var chase = new Chase(view, game.Spec);
            chase.Snap(game);
            var pose = chase.Pose(game);
            camera.transform.SetPositionAndRotation(pose.Position.ToUnity(), RailStage.Rotation(pose));
        }

        private static void Report(IEnumerable<string> problems)
        {
            foreach (var problem in problems)
            {
                Debug.LogError(problem);
            }
        }
    }
}
