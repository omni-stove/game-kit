using System;
using System.Collections.Generic;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DataFileSet = GameKit.Runtime.DataFileSet;

namespace Brawler.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Brawler/Build Scene";
        public const string ScenePathArgument = "-brawlerScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Brawler/Scenes/Brawler.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Brawler";
        public const string MainCameraTag = "MainCamera";

        // ログと例外に出すシーンの種類。
        public const string SceneKind = "brawler";

        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);

        // 組むときはゲームの窓の縦横比が分からないので、Play で最初に合わせ直すまでの仮の比で枠を決める。
        public const float BuildAspect = 16f / 9f;

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Brawler.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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
            return BuildScene(path, files, null);
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの枠と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, DataFileSet files, string stageId)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), LoadView(files), files, stageId);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, walk with WASD or the arrow keys, run with left Shift, attack with J, jump with K or Space, grab with U, special with L, restart with Enter");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ViewSpec.Default, ResourcePaths.NewFiles(), null);
        }

        // 道や敵 (Stage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, ViewSpec view, DataFileSet files, string stageId)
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

            if (view == null)
            {
                throw new ArgumentNullException(nameof(view));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the brawler scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var problems = new List<string>();
            var stage = Bootstrap.ChooseStage(content, stageId, problems);
            Report(problems);

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            BeltCamera.Frame(camera, view, StartCameraX(content, stage.Id, view), content.Tuning.LaneDepth);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            bootstrap.UseStage(string.IsNullOrWhiteSpace(stageId) ? null : stageId.Trim());
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        // Play の最初のフレームと同じところを映すよう、仮の進行を作って自機の位置からカメラの X を求める。
        public static float StartCameraX(Content content, string stageId, ViewSpec view)
        {
            var game = new Game(content, stageId, new HitStop(HitStopSpec.Default, new TimeScaleArbitration()), SlowMotion.On, false);
            return BeltCamera.TargetX(game, view, BuildAspect);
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
