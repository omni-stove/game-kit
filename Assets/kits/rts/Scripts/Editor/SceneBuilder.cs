using System;
using System.Collections.Generic;
using GameKit.Editor;
using GameKit.Navigation;
using GameKit.Runtime;
using Rts.Core;
using Rts.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MapPoint = System.Numerics.Vector2;
using ScenePaths = GameKit.Editor.ScenePathArgument;

namespace Rts.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    // 声の部品 (VoiceControl・VoiceCommandInput・WhisperSpeechRecognizer) も付ける。whisper やマイクが無ければ声の入力が止まるだけで、マウスで遊べる。
    public static class SceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Rts/Build Scene";
        public const string ScenePathArgument = "-rtsScenePath";

        // キットは Packages の下に入ると書き込めないので、既定の保存先はキットの外の Assets に置く。
        public const string DefaultScenePath = "Assets/Rts/Scenes/Rts.unity";

        // キットの JSON で組むときに遊ぶマップ。maps の先頭は Id の並びを決める既定のマップなので、Id で選ぶ。
        public const string DefaultMapId = MapSpec.FrontierId;

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Rts";
        public const string MainCameraTag = "MainCamera";

        // ログと例外の文に出すシーンの種類。
        public const string SceneKind = "rts";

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

        // -executeMethod Rts.Editor.SceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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
            return ScenePaths.Resolve(args, argument, defaultPath);
        }

        // data は ResourcePaths.DataFileNames の名前を持つ組。空の欄はキットの Resources/Rts のファイルで読む。
        public static Content LoadContent(DataFileSet data)
        {
            _ = data ?? throw new ArgumentNullException(nameof(data));
            var problems = new List<string>();
            var content = Bootstrap.LoadContent(data.WithResources(ResourcePaths.Folder), problems);
            Report(problems);
            return content;
        }

        public static ViewSpec LoadView(DataFileSet data)
        {
            _ = data ?? throw new ArgumentNullException(nameof(data));
            var problems = new List<string>();
            var view = ViewJson.Read(data.WithResources(ResourcePaths.Folder).Source(ResourcePaths.ViewFile, ResourcePaths.Folder), problems);
            Report(problems);
            return view;
        }

        public static Scene BuildScene(string path)
        {
            return BuildScene(path, ResourcePaths.NewData(), DefaultMapId);
        }

        // ゲームの JSON をブートストラップの差し替えの欄に入れて組む。Play で同じファイルを読み直すので、カメラの枠と遊ぶ中身が揃う。
        // mapId が null か空なら maps の最初のマップを遊ぶ。
        public static Scene BuildScene(string path, DataFileSet data, string mapId)
        {
            _ = data ?? throw new ArgumentNullException(nameof(data));
            var scene = SceneBuilderSteps.Begin(path, SceneKind);
            PopulateScene(scene, LoadContent(data), LoadView(data), data, mapId);
            SceneBuilderSteps.Save(scene, path, SceneKind);

            Debug.Log($"{Log.Tag} built '{path}'; press Play, select with the left mouse button, order with the right, and hold V to speak an order");
            return scene;
        }

        public static Bootstrap PopulateScene(Scene scene, Content content)
        {
            return PopulateScene(scene, content, ViewSpec.Default, ResourcePaths.NewData(), null);
        }

        // 地面やユニット (BattleStage) をシーンに置かないのは、ブートストラップが Play の度に読み直した内容から作り直し、置いたものを拾う欄を持たないため。
        public static Bootstrap PopulateScene(Scene scene, Content content, ViewSpec view, DataFileSet data, string mapId)
        {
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

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the rts scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var map = ChooseMap(content, mapId);

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            new OverheadCamera(view.Camera, new MapFrame(map.Width, map.Height), StartFocus(content, map)).Apply(camera);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<Bootstrap>();
            bootstrap.UseData(data);
            bootstrap.UseMatch(string.IsNullOrWhiteSpace(mapId) ? null : map.Id, 0, null);
            bootstrap.Wire(camera);

            // 認識器と声の入力を同じ GameObject に置くと、VoiceCommandInput が認識器を、VoiceControl が両方を自分で見つける。
            host.AddComponent<WhisperSpeechRecognizer>();
            host.AddComponent<VoiceCommandInput>();
            host.AddComponent<VoiceControl>();
            SceneManager.MoveGameObjectToScene(host, scene);

            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        // 知らない Id は止めずに最初のマップで組む。Play の Bootstrap も同じ選び方をする。
        public static MapSpec ChooseMap(Content content, string mapId)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            if (string.IsNullOrWhiteSpace(mapId))
            {
                return content.Maps[0];
            }

            if (content.HasMap(mapId.Trim()))
            {
                return content.FindMap(mapId.Trim());
            }

            Debug.LogError($"{Log.Tag} no map '{mapId}' is in the maps; building the first map");
            return content.Maps[0];
        }

        // Play の最初のフレームと同じところを映すよう、人の陣営の最初の建物 (無ければ最初のユニット) を見る。
        public static MapPoint StartFocus(Content content, MapSpec map)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = map ?? throw new ArgumentNullException(nameof(map));
            var start = map.Starts[0];
            if (start.Buildings.Count > 0)
            {
                var placement = start.Buildings[0];
                var spec = content.Buildings.Find(placement.TypeId);
                return new MapPoint(placement.Cell.X + (spec.Width * 0.5f), placement.Cell.Y + (spec.Height * 0.5f));
            }

            if (start.Units.Count > 0)
            {
                return start.Units[0].Cell.Center;
            }

            return new MapPoint(map.Width * 0.5f, map.Height * 0.5f);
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
