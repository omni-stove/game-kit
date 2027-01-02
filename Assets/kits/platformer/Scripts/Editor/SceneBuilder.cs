using System;
using System.Collections.Generic;
using GameKit.Editor;
using Platformer.Core;
using Platformer.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DataFileSet = GameKit.Runtime.DataFileSet;

namespace Platformer.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Platformer/Build Scene";
        public const string ScenePathArgument = "-platformerScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Platformer/Scenes/Platformer.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Platformer";
        public const string MainCameraTag = "MainCamera";

        // Play 中に断るときと保存できなかったときの文に入る、シーンの種類。
        public const string SceneKind = "platformer";

        // 仮の形は光で陰の付く材質なので、カメラ (-Z から +Z を向く) の手前上から斜めに当てて、箱の正面を明るく見せる。
        public static readonly Vector3 LightEulerAngles = new Vector3(30f, -30f, 0f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Platformer.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの位置と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, DataFileSet files, string saveSlot = null)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), files, saveSlot);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            // 操作のキーを書かないのは、キーは input.json が決め、差し替えるとここの文と食い違うため。
            Debug.Log($"{Log.Tag} built '{path}'; press Play to try it");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ResourcePaths.NewFiles());
        }

        // 部屋 (Stage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files, string saveSlot = null)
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
                throw new InvalidOperationException("the platformer scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;

            // 始まりの部屋に自機を置いた仮の進行で、Play の最初のフレームと同じ所を映しておく。セーブは保存先を渡さずこの進行の中にだけ残る。
            var game = new Game(content);
            var focus = game.Player.Body.Box.Center;
            SideCamera.Frame(
                camera, new Vector2(focus.X, focus.Y), new Vector2(game.Grid.Width, game.Grid.Height), content.Spec.CameraHeight, content.Spec.CameraDistance);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            // KitHost はブートストラップが Play で足しもするが、シーンに置いておくと、ゲームが仮のポーズの画面やタッチ操作の JSON をインスペクタで替えられる。
            var host = new GameObject(BootstrapName);
            host.AddComponent<GameKit.Runtime.KitHost>();
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            if (saveSlot != null)
            {
                bootstrap.UseSaveSlot(saveSlot);
            }

            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
