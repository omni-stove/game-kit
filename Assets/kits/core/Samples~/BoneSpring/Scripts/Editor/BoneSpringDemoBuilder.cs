using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Cloth;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameKit.Samples.BoneSpringDemo.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、骨の並びやコライダーを変えても組み直すだけで同じシーンが得られるようにするため。
    public static class BoneSpringDemoBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Bone Spring Sample/Build Scene";
        public const string AssemblyName = "GameKit.Samples.BoneSpring.Editor";
        public const string ScenePathArgument = "-boneSpringScenePath";
        public const string ScenesFolderName = "Scenes";
        public const string SceneFileName = "BoneSpringDemo.unity";
        public const string SettingsFolderName = "Settings";
        public const string SettingFileName = "BoneSpringDemo.asset";
        public const string LogTag = "[BoneSpringDemo]";

        public const string HeadColliderId = "demo.head";
        public const string TorsoColliderId = "demo.torso";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string FloorName = "Floor";
        public const string BodyName = "Body";
        public const string TorsoName = "Torso";
        public const string HeadName = "Head";
        public const string HairName = "Hair";
        public const string RibbonName = "Ribbon";
        public const string VisualName = "Visual";
        public const string MainCameraTag = "MainCamera";

        public const float TorsoRadius = 0.25f;
        public const float TorsoLength = 0.7f;
        public const float HeadRadius = 0.2f;
        public const float SegmentWidth = 0.035f;
        public const float HairSpacing = 0.08f;
        public const int HairBones = 5;
        public const float RibbonSpacing = 0.07f;
        public const int RibbonBones = 6;

        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);
        public static readonly Vector3 CameraPosition = new Vector3(2.2f, 1.7f, 2.6f);
        public static readonly Vector3 CameraTarget = new Vector3(0f, 1.3f, 0f);
        public static readonly Vector3 FloorScale = new Vector3(0.5f, 1f, 0.5f);
        public static readonly Vector3 TorsoPosition = new Vector3(0f, 0.9f, 0f);
        public static readonly Vector3 HeadPosition = new Vector3(0f, 1.75f, 0f);

        // 根元を頭の上から少し浮かせるのは、最初の節が頭の球と節の半径の内側から始まらないようにするため。
        public static readonly Vector3 HairOnHead = new Vector3(0f, 0.22f, 0f);
        public static readonly Vector3 RibbonOnBody = new Vector3(0f, 1.1f, -0.3f);

        // 後ろへ伸ばした 1 本は、重力で垂れると頭の球に当たる。
        public static readonly Vector3[] HairDirections =
        {
            Vector3.back,
            Vector3.left,
            Vector3.right,
        };

        private const int _asmdefDepth = 2;

        // サンプルは Package Manager から取り込むと Assets/Samples/<パッケージ>/<版>/<サンプル> に置かれ場所が決まらないので、asmdef の場所から決める。
        public static string SampleRoot => RootOf(CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(AssemblyName));

        public static string DefaultScenePath => RequireSampleRoot() + "/" + ScenesFolderName + "/" + SceneFileName;

        public static string SettingPath => RequireSampleRoot() + "/" + SettingsFolderName + "/" + SettingFileName;

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod GameKit.Samples.BoneSpringDemo.Editor.BoneSpringDemoBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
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

        // 既にある設定は Inspector で調整した値ごと使い続けるので、無いときだけ作る。
        public static BoneSpringSetting LoadOrCreateSetting(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<BoneSpringSetting>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var setting = ScriptableObject.CreateInstance<BoneSpringSetting>();
            setting.SetColliderIds(new[] { HeadColliderId, TorsoColliderId });
            AssetDatabase.CreateAsset(setting, path);
            AssetDatabase.SaveAssets();
            return setting;
        }

        public static Scene BuildScene(string path)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the bone spring scene");
            }

            var setting = LoadOrCreateSetting(SettingPath);
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, setting);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the bone spring scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{LogTag} built '{path}'; press Play to watch the chains swing");
            return scene;
        }

        public static BoneSpring[] PopulateScene(Scene scene, BoneSpringSetting setting)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the bone spring scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
            }

            var light = new GameObject(LightName).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(LightEulerAngles);
            SceneManager.MoveGameObjectToScene(light.gameObject, scene);

            var camera = new GameObject(CameraName).AddComponent<Camera>();
            camera.gameObject.tag = MainCameraTag;
            camera.transform.position = CameraPosition;
            camera.transform.LookAt(CameraTarget, Vector3.up);
            SceneManager.MoveGameObjectToScene(camera.gameObject, scene);

            var floor = Primitive(PrimitiveType.Plane, FloorName, null);
            floor.transform.localScale = FloorScale;
            SceneManager.MoveGameObjectToScene(floor, scene);

            var body = new GameObject(BodyName);
            body.AddComponent<BoneSpringDemoSway>();
            SceneManager.MoveGameObjectToScene(body, scene);

            var torso = Empty(TorsoName, body.transform, TorsoPosition);
            var torsoCollider = torso.gameObject.AddComponent<ClothCollider>();
            torsoCollider.Id = TorsoColliderId;
            torsoCollider.Kind = ClothColliderKind.Capsule;
            torsoCollider.Axis = ClothColliderAxis.Y;
            torsoCollider.Radius = TorsoRadius;
            torsoCollider.Length = TorsoLength;
            var torsoVisual = Primitive(PrimitiveType.Capsule, VisualName, torso);
            torsoVisual.transform.localScale = new Vector3(TorsoRadius * 2f, (TorsoLength + (TorsoRadius * 2f)) * 0.5f, TorsoRadius * 2f);

            var head = Empty(HeadName, body.transform, HeadPosition);
            var headCollider = head.gameObject.AddComponent<ClothCollider>();
            headCollider.Id = HeadColliderId;
            headCollider.Kind = ClothColliderKind.Sphere;
            headCollider.Radius = HeadRadius;
            var headVisual = Primitive(PrimitiveType.Sphere, VisualName, head);
            headVisual.transform.localScale = Vector3.one * (HeadRadius * 2f);

            var hairVisuals = new List<Transform>();
            var hair = Empty(HairName, head, HairOnHead);
            foreach (var direction in HairDirections)
            {
                Chain(hair, direction, HairSpacing, HairBones, hairVisuals);
            }

            var ribbonVisuals = new List<Transform>();
            var ribbon = Empty(RibbonName, body.transform, RibbonOnBody);
            ribbonVisuals.Add(Segment(ribbon, Vector3.back * RibbonSpacing));
            Chain(ribbon, Vector3.back, RibbonSpacing, RibbonBones, ribbonVisuals);

            var springs = new[]
            {
                AddSpring(hair, setting, hairVisuals),
                AddSpring(ribbon, setting, ribbonVisuals),
            };

            EditorSceneManager.MarkSceneDirty(scene);
            return springs;
        }

        private static BoneSpring AddSpring(Transform root, BoneSpringSetting setting, IEnumerable<Transform> visuals)
        {
            var spring = root.gameObject.AddComponent<BoneSpring>();
            spring.Root = root;
            spring.Setting = setting;
            spring.SetExcludedBones(visuals);
            return spring;
        }

        // 見た目の円柱を骨の子に置くので、鎖として集まらないよう揺らさない骨に入れる。
        private static void Chain(Transform head, Vector3 direction, float spacing, int count, List<Transform> visuals)
        {
            var step = direction.normalized * spacing;
            var parent = head;
            for (var i = 0; i < count; i++)
            {
                var bone = Empty(head.name + " " + (visuals.Count + 1), parent, step);
                visuals.Add(Segment(bone, step));
                parent = bone;
            }
        }

        private static Transform Segment(Transform bone, Vector3 offset)
        {
            var visual = Primitive(PrimitiveType.Capsule, VisualName, bone).transform;
            visual.localPosition = offset * 0.5f;
            visual.localRotation = Quaternion.FromToRotation(Vector3.up, offset);
            visual.localScale = new Vector3(SegmentWidth, offset.magnitude * 0.5f, SegmentWidth);
            return visual;
        }

        private static Transform Empty(string name, Transform parent, Vector3 localPosition)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            return transform;
        }

        // 布や骨の揺れは ClothCollider だけで当てるので、物理の当たりは外して重さを増やさない。
        private static GameObject Primitive(PrimitiveType type, string name, Transform parent)
        {
            var primitive = GameObject.CreatePrimitive(type);
            primitive.name = name;
            var collider = primitive.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            if (parent != null)
            {
                primitive.transform.SetParent(parent, false);
            }

            return primitive;
        }

        private static string RequireSampleRoot()
        {
            return SampleRoot ?? throw new InvalidOperationException(
                "the " + AssemblyName + " assembly is not under Assets; import the Bone Spring sample from the Package Manager first");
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
