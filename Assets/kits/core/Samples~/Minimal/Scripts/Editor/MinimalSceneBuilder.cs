using System;
using System.IO;
using GameKit.Core;
using GameKit.Runtime;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
#if GAMEKIT_URP
using UnityEngine.Rendering.Universal;
#endif

namespace GameKit.Samples.Minimal.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、調整値の JSON を変えたら組み直すだけで同じシーンが得られるようにするため。
    public static class MinimalSceneBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Minimal Sample/Build Scene";
        public const string AssemblyName = "GameKit.Samples.Minimal.Editor";
        public const string ScenePathArgument = "-minimalScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "Minimal.unity";
        public const string LogTag = MinimalTexts.LogTag;

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string BootstrapName = "Minimal";
        public const string CutsceneName = "Cutscene";
        public const string MainCameraTag = "MainCamera";

        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath
        {
            get
            {
                var root = SampleRoot ?? throw new InvalidOperationException(
                    "the " + AssemblyName + " assembly is not under Assets; import the Minimal sample from the Package Manager first");
                return root + "/" + ScenesFolderName + "/" + SceneFileName;
            }
        }

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod GameKit.Samples.Minimal.Editor.MinimalSceneBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string RootOf(string asmdefPath)
        {
            if (string.IsNullOrWhiteSpace(asmdefPath))
            {
                return null;
            }

            var folder = asmdefPath.Replace('\\', '/');
            for (var i = 0; i <= _asmdefDepth; i++)
            {
                var slash = folder.LastIndexOf('/');
                if (slash <= 0)
                {
                    return null;
                }

                folder = folder.Substring(0, slash);
            }

            return folder.StartsWith("Assets/", StringComparison.Ordinal) ? folder : null;
        }

        public static string ResolveScenePath(string[] args)
        {
            if (args == null)
            {
                return DefaultScenePath;
            }

            string path = null;
            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] != ScenePathArgument)
                {
                    continue;
                }

                if (path != null)
                {
                    throw new ArgumentException(ScenePathArgument + " is given more than once", nameof(args));
                }

                if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException(ScenePathArgument + " needs a scene path after it", nameof(args));
                }

                path = args[i + 1].Replace('\\', '/');
                i++;
            }

            if (path == null)
            {
                return DefaultScenePath;
            }

            ValidateScenePath(path);
            return path;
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

        public static MinimalSpec LoadSpec()
        {
            var tuning = Resources.Load<TextAsset>(MinimalResources.TuningPath);
            return MinimalBootstrap.ReadSpec(tuning != null ? tuning.text : null, tuning != null ? AssetDatabase.GetAssetPath(tuning) : MinimalResources.TuningPath);
        }

        public static FactionTable LoadFactions()
        {
            var factions = Resources.Load<TextAsset>(MinimalResources.FactionsPath);
            return MinimalData.ReadFactions(
                factions != null ? factions.text : null,
                factions != null ? AssetDatabase.GetAssetPath(factions) : MinimalResources.FactionsPath);
        }

        public static CutsceneSpec LoadCutscene()
        {
            var cutscene = Resources.Load<TextAsset>(MinimalResources.CutscenePath);
            return MinimalData.ReadCutscene(
                cutscene != null ? cutscene.text : null,
                cutscene != null ? AssetDatabase.GetAssetPath(cutscene) : MinimalResources.CutscenePath);
        }

        public static MinimalCutsceneAnchors LoadCutsceneAnchors()
        {
            var anchors = Resources.Load<TextAsset>(MinimalResources.CutsceneAnchorsPath);
            return MinimalData.ReadCutsceneAnchors(
                anchors != null ? anchors.text : null,
                anchors != null ? AssetDatabase.GetAssetPath(anchors) : MinimalResources.CutsceneAnchorsPath);
        }

        public static Scene BuildScene(string path)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the Minimal scene");
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, LoadSpec(), LoadFactions(), LoadCutscene(), LoadCutsceneAnchors());
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the Minimal scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{LogTag} built '{path}'; press Play to try it");
            return scene;
        }

        public static MinimalBootstrap PopulateScene(Scene scene, MinimalSpec spec)
        {
            return PopulateScene(scene, spec, null);
        }

        public static MinimalBootstrap PopulateScene(Scene scene, MinimalSpec spec, FactionTable factions)
        {
            return PopulateScene(scene, spec, factions, null, null);
        }

        // cutscene が null でも CutscenePlayer は置き、目印だけを置かない。ブートストラップの欄に別のカットを入れても流せるようにするため。
        public static MinimalBootstrap PopulateScene(
            Scene scene, MinimalSpec spec, FactionTable factions, CutsceneSpec cutscene, MinimalCutsceneAnchors anchors)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the Minimal scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            // 食い違いは Play の始めに既定へ戻して知らせるので、組むときは敵と味方を分けずに組み、Play の間だけ作り直させる。
            if (!MinimalBootstrap.TryCheck(spec, factions ?? MinimalFactions.Default, out var friendly, out var problem))
            {
                Debug.LogWarning($"{LogTag} the tuning and the factions do not fit: {problem}; building every target as an enemy");
                friendly = null;
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            var spawn = MinimalStage.ToUnity(spec.PlayerSpawn);
            camera.transform.position = spawn + MinimalStage.ToUnity(spec.CameraOffset);
            camera.transform.LookAt(spawn + (Vector3.up * (spec.PlayerHeight * 0.5f)), Vector3.up);

            // JSON は Play の始めにブートストラップが入れる。ここで欄に入れると、JSON を差し替えるたびに組み直すことになるため。
            var cameraRig = camera.gameObject.AddComponent<CameraRig>();
            cameraRig.TargetCamera = camera;
            var screenEffects = camera.gameObject.AddComponent<ScreenEffects>();
            EnablePostProcessing(camera);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var host = new GameObject(BootstrapName);
            var bootstrap = host.AddComponent<MinimalBootstrap>();
            host.AddComponent<MinimalHud>();
            var volume = host.AddComponent<VolumeApplier>();

            // 時刻の JSON と光は Play の始めにブートストラップが入れる。ここで入れると、組むたびにエディターの光を時刻の色に書き換えて保存してしまうため。
            var autoPauser = host.AddComponent<AutoPauser>();
            var timeOfDay = host.AddComponent<TimeOfDayController>();
            SceneManager.MoveGameObjectToScene(host, scene);

            var stage = MinimalStage.Create(spec, new MinimalLook(), friendly);
            SceneManager.MoveGameObjectToScene(stage.gameObject, scene);

            var player = PlaceCutscene(cutscene, anchors ?? MinimalCutsceneAnchors.Empty, camera);
            SceneManager.MoveGameObjectToScene(player.gameObject, scene);

            bootstrap.Wire(stage, camera, volume, light, autoPauser, timeOfDay, player, cameraRig, screenEffects);
            EditorSceneManager.MarkSceneDirty(scene);
            return bootstrap;
        }

        // URP のカメラは後処理を切った状態で作られ、ScreenEffects が Volume に書いた色ずれやフラッシュが画面に出ない。
        // URP の無いプロジェクトでもサンプルを組めるよう、URP があるときだけ入れる。
        public static bool EnablePostProcessing(Camera camera)
        {
            if (camera == null)
            {
                throw new ArgumentNullException(nameof(camera));
            }

#if GAMEKIT_URP
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            return true;
#else
            return false;
#endif
        }

        private static CutscenePlayer PlaceCutscene(CutsceneSpec cutscene, MinimalCutsceneAnchors anchors, Camera camera)
        {
            var root = new GameObject(CutsceneName);
            var player = root.AddComponent<CutscenePlayer>();
            player.TargetCamera = camera;
            if (cutscene == null)
            {
                return player;
            }

            foreach (var id in MinimalCutsceneAnchors.IdsUsedBy(cutscene))
            {
                var anchor = anchors.Find(id);
                if (anchor == null)
                {
                    // 置けない目印は Play の始めに CutscenePlayer も知らせるが、組んだときに直す先を示しておく。
                    Debug.LogWarning($"{LogTag} the cutscene '{cutscene.Id}' uses the anchor '{id}', but Resources/{MinimalResources.CutsceneAnchorsPath}.json has no position for it; not placing it");
                    continue;
                }

                var marker = new GameObject(id);
                marker.transform.SetParent(root.transform, false);
                marker.transform.localPosition = MinimalStage.ToUnity(anchor.Position);
                CutsceneAnchor.Mark(marker, id);
            }

            return player;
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
