using System;
using System.Collections.Generic;
using Action3D.Core;
using Action3D.Runtime;
using GameKit.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Action3D.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Action 3D/Build Scene";
        public const string ScenePathArgument = "-action3dScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Action3D/Scenes/Action3D.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Action3D";
        public const string MainCameraTag = "MainCamera";
        public const string SceneKind = "3D action";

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

        // -executeMethod Action3D.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        public static OrbitSpec LoadOrbit(DataFileSet files)
        {
            var problems = new List<string>();
            var orbit = Bootstrap.LoadOrbit(files, problems);
            Report(problems);
            return orbit;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, ResourcePaths.NewFiles());
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの置き場所と遊ぶ中身が揃う。
        public static Scene BuildScene(string path, DataFileSet files)
        {
            return BuildScene(path, files, Game.DefaultSaveSlot);
        }

        public static Scene BuildScene(string path, DataFileSet files, string saveSlot)
        {
            GameKit.Editor.ScenePathArgument.Validate(path);
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            ValidateSaveSlot(saveSlot);

            var scene = GameKit.Editor.SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(files), LoadOrbit(files), files, saveSlot);
            GameKit.Editor.SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, run with WASD or the left stick, turn the camera with the mouse or the arrow keys, "
                + "jump with Space, ground pound with left Shift or the left mouse button, walk into an open door to enter a stage, restart with Enter");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, OrbitSpec.Default, ResourcePaths.NewFiles());
        }

        // ステージの見た目 (Stage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, OrbitSpec orbit, DataFileSet files)
        {
            return PopulateScene(scene, content, orbit, files, Game.DefaultSaveSlot);
        }

        public static Bootstrap PopulateScene(Scene scene, Content content, OrbitSpec orbit, DataFileSet files, string saveSlot)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }

            ValidateSaveSlot(saveSlot);

            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (orbit == null)
            {
                throw new ArgumentNullException(nameof(orbit));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the 3D action scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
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
            bootstrap.UseSaveSlot(saveSlot);
            bootstrap.Wire(camera);
            SceneManager.MoveGameObjectToScene(host, scene);

            PlaceCameraAtStart(camera, content, orbit);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        // Play の前のシーンビューでも始めに見える向きが分かるよう、Play と同じ回り方でハブの始めの位置の後ろに置く。
        public static void PlaceCameraAtStart(Camera camera, Content content, OrbitSpec spec)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            // セーブの置き場を渡さないのは、シーンを組むだけでプレイヤーのセーブを読み書きしないため。
            var game = new Game(content);
            var orbit = new Orbit(spec);
            orbit.Reset(game.Player.Facing);
            var focus = orbit.Focus(game.Player.Feet);
            var offset = orbit.Offset(focus, game.Stage).ToUnity();
            var position = focus.ToUnity() + offset;
            var rotation = offset.sqrMagnitude > 0f ? Quaternion.LookRotation(-offset) : StageView.Yaw(game.Player.Facing);
            camera.transform.SetPositionAndRotation(position, rotation);
        }

        // 空のシーンを作る前に断り、開いていたシーンを閉じてから失敗しないようにする。
        private static void ValidateSaveSlot(string saveSlot)
        {
            if (string.IsNullOrWhiteSpace(saveSlot))
            {
                throw new ArgumentException("the save slot must not be empty", nameof(saveSlot));
            }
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
