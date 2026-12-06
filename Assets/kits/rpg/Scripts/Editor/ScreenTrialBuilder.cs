using System;
using System.IO;
using Rpg.Core;
using Rpg.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rpg.Editor
{
    // 戦闘とメニューの画面を試すシーンを手で組まずこのスクリプトで組むのは、部品の欄を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class ScreenTrialBuilder
    {
        // シーンビルダー (SceneBuilder) と同じ Rpg の下に並べる。
        public const string MenuPath = "Tools/Game Kit/Rpg/Build Screen Trial Scene";

        // キットは Packages の下に入ると書き込めないので、保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Rpg/Scenes/ScreenTrial.unity";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string TrialName = "ScreenTrial";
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

        // -executeMethod Rpg.Editor.ScreenTrialBuilder.Build で呼べるよう、引数の無い public static にする。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(DefaultScenePath);
        }

        public static Scene BuildScene(string path)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the screen trial scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the screen trial scene could not be saved to '" + path + "'");
            }

            Debug.Log(Log.Tag + " built '" + path + "'; press Play, move with the arrow keys, WASD or the d-pad, confirm with Enter, Space or Z and go back with Esc or X");
            return scene;
        }

        public static ScreenTrial PopulateScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the screen trial is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.gameObject.AddComponent<AudioListener>();
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(TrialName);
            var trial = host.AddComponent<ScreenTrial>();
            SceneManager.MoveGameObjectToScene(host, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            return trial;
        }

        public static void ValidateScenePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("the scene path must not be empty", nameof(path));
            }

            if (!path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.Ordinal)
                || path.Contains("//")
                || Array.IndexOf(path.Split('/'), "..") >= 0
                || Array.IndexOf(path.Split('/'), ".") >= 0)
            {
                throw new ArgumentException("the scene path must be a .unity file under Assets/ without '.', '..' or empty folders: '" + path + "'", nameof(path));
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var slash = folder.LastIndexOf('/');
            var parent = slash > 0 ? folder.Substring(0, slash) : null;
            if (parent == null)
            {
                throw new ArgumentException("the folder must be under Assets: '" + folder + "'", nameof(folder));
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
