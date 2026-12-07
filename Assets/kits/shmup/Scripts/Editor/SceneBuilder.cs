using System;
using System.Collections.Generic;
using Shmup.Core;
using Shmup.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using DataFileSet = GameKit.Runtime.DataFileSet;

namespace Shmup.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Shmup/Build Scene";
        public const string ScenePathArgument = "-shmupScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Shmup/Scenes/Shmup.unity";

        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Shmup";
        public const string MainCameraTag = "MainCamera";
        public const string SceneKind = "shmup";

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod Shmup.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの枠と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, DataFileSet files)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            var scene = GameKit.Editor.SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), files);
            GameKit.Editor.SceneBuilderSteps.Save(scene, path, SceneKind);
            Debug.Log($"{Log.Tag} built '{path}'; press Play, move with the arrow keys or the left stick, shoot with Z, focus with left Shift, bomb with X, restart with R");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ResourcePaths.NewFiles());
        }

        // 遊ぶ範囲 (Field) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, DataFileSet files)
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
                throw new InvalidOperationException("the shmup scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            Field.Frame(camera, content.Spec);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.Use(files);
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }
    }
}
