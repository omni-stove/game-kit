using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GameKit.Cloth.Editor
{
    // シーンを手で編集せずこのスクリプトで組むのは、スカートや脚の寸法を変えても組み直すだけで同じシーンが得られるようにするため。
    public static class ClothDemoBuilder
    {
        public const string MenuPath = "Tools/Game Kit/Cloth Demo/Build Scene";
        public const string ScenePathArgument = "-clothDemoScenePath";
        public const string DefaultScenePath = "Assets/GameKitClothDemo/ClothDemo.unity";
        public const string SkirtMeshName = "ClothDemoSkirt";
        public const string MeshExtension = ".asset";
        public const string LogTag = ClothDeformer.LogTag;

        public const string LeftLegColliderId = "demo.leg.left";
        public const string RightLegColliderId = "demo.leg.right";

        public const string LightName = "Directional Light";
        public const string CameraName = "Main Camera";
        public const string FloorName = "Floor";
        public const string StatsName = "Cloth Stats";
        public const string PlainName = "Without Cloth";
        public const string ClothName = "With Cloth";
        public const string HipsName = "Hips";
        public const string SkirtName = "Skirt";
        public const string LeftLegName = "Left Leg";
        public const string RightLegName = "Right Leg";
        public const string VisualName = "Visual";
        public const string MainCameraTag = "MainCamera";

        public const int SkirtSegments = 24;
        public const int SkirtRings = 10;
        public const float SkirtTopRadius = 0.15f;
        public const float SkirtBottomRadius = 0.35f;
        public const float SkirtHeight = 0.5f;
        public const float WaistHeight = 1f;
        public const float LegRadius = 0.055f;
        public const float LegLength = 0.75f;
        public const float LegSpacing = 0.08f;

        // 脚の付け根を腰より下げるのは、骨に固定した腰の輪が脚の当たりの内側に入り、押し出せないまま突き抜けて見えるのを避けるため。
        public const float LegTopDepth = 0.15f;

        public static readonly Vector3 PlainPosition = new Vector3(-0.6f, 0f, 0f);
        public static readonly Vector3 ClothPosition = new Vector3(0.6f, 0f, 0f);
        public static readonly Vector3 LightEulerAngles = new Vector3(50f, -30f, 0f);
        public static readonly Vector3 CameraPosition = new Vector3(0f, 1.1f, 2.6f);
        public static readonly Vector3 CameraTarget = new Vector3(0f, 0.7f, 0f);
        public static readonly Vector3 FloorScale = new Vector3(0.3f, 1f, 0.3f);

        [MenuItem(MenuPath)]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            BuildScene(DefaultScenePath);
        }

        // -executeMethod GameKit.Cloth.Editor.ClothDemoBuilder.Build で呼べるよう、引数の無い public static にし、保存先は引数で受ける。
        // 保存を確かめるダイアログを出さないのは、-batchmode では答える人がいないため。
        public static void Build()
        {
            BuildScene(ResolveScenePath(Environment.GetCommandLineArgs()));
        }

        public static string ResolveScenePath(string[] args)
        {
            var path = ClothCommandLine.ReadPath(args, ScenePathArgument, false);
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

            if (!path.StartsWith(ClothAssetPaths.AssetsRoot + "/", StringComparison.Ordinal)
                || !path.EndsWith(".unity", StringComparison.Ordinal)
                || path.Contains("//")
                || Array.IndexOf(path.Split('/'), "..") >= 0
                || Array.IndexOf(path.Split('/'), ".") >= 0)
            {
                throw new ArgumentException("the scene path must be a .unity file under Assets/ without '.', '..' or empty folders: '" + path + "'", nameof(path));
            }
        }

        // スカートのメッシュと設定はシーンの隣に置き、組み直しても既にあるものは Inspector や設定エディタで変えた値ごと使い続ける。
        public static string SkirtMeshPath(string scenePath)
        {
            return FolderOf(scenePath) + "/" + SkirtMeshName + MeshExtension;
        }

        public static string SettingPath(string scenePath)
        {
            return FolderOf(scenePath) + "/" + ClothAssetPaths.FileNameFor(SkirtMeshName, ClothPresetDefaults.SkirtId);
        }

        public static Scene BuildScene(string path)
        {
            ValidateScenePath(path);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                throw new InvalidOperationException("leave Play Mode before building the cloth demo scene");
            }

            ClothAssetPaths.EnsureFolder(FolderOf(path));
            var mesh = LoadOrCreateSkirtMesh(SkirtMeshPath(path));
            var setting = LoadOrCreateSetting(SettingPath(path), mesh);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            PopulateScene(scene, mesh, setting);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new IOException("the cloth demo scene could not be saved to '" + path + "'");
            }

            Debug.Log($"{LogTag} built '{path}'; press Play to watch the right skirt sway and the Console for the solver and particle count");
            return scene;
        }

        public static Mesh LoadOrCreateSkirtMesh(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                return existing;
            }

            var mesh = CreateSkirtMesh();
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssets();
            return mesh;
        }

        // 既にある設定は、今のメッシュ向けに焼いてあればそのまま使い、メッシュと合わなくなったときだけ作り直す。
        public static ClothSetting LoadOrCreateSetting(string path, Mesh mesh)
        {
            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            var existing = AssetDatabase.LoadAssetAtPath<ClothSetting>(path);
            if (existing != null && existing.Mesh == mesh && IsCookedFor(existing, mesh))
            {
                return existing;
            }

            return ClothSettingFactory.Save(CreateSetting(mesh), path);
        }

        public static ClothSetting CreateSetting(Mesh mesh)
        {
            var setting = ClothSettingFactory.Create(mesh, ClothPresetDefaults.SkirtId);
            foreach (var part in setting.Parts)
            {
                part.Collision.SetColliderIds(new[] { LeftLegColliderId, RightLegColliderId });
            }

            return setting;
        }

        public static Mesh CreateSkirtMesh()
        {
            var stride = SkirtSegments + 1;
            var vertices = new Vector3[stride * (SkirtRings + 1)];
            var uvs = new Vector2[vertices.Length];
            for (var ring = 0; ring <= SkirtRings; ring++)
            {
                var v = (float)ring / SkirtRings;
                var radius = Mathf.Lerp(SkirtTopRadius, SkirtBottomRadius, v);
                for (var column = 0; column <= SkirtSegments; column++)
                {
                    var u = (float)column / SkirtSegments;
                    var angle = u * 2f * Mathf.PI;
                    vertices[(ring * stride) + column] = new Vector3(Mathf.Sin(angle) * radius, -v * SkirtHeight, Mathf.Cos(angle) * radius);
                    uvs[(ring * stride) + column] = new Vector2(u, 1f - v);
                }
            }

            // 裏向きの面を重ねて張ると、布の法線が表と裏で打ち消し合い、Cooker も同じ粒子の面を 2 枚として拘束を作るので、外向きの片面だけにする。
            var triangles = new int[SkirtSegments * SkirtRings * 6];
            var t = 0;
            for (var ring = 0; ring < SkirtRings; ring++)
            {
                for (var column = 0; column < SkirtSegments; column++)
                {
                    var a = (ring * stride) + column;
                    var b = a + 1;
                    var c = a + stride;
                    var d = c + 1;
                    t = Triangle(triangles, t, b, a, c);
                    t = Triangle(triangles, t, b, c, d);
                }
            }

            var weights = new BoneWeight[vertices.Length];
            for (var i = 0; i < weights.Length; i++)
            {
                weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            }

            var mesh = new Mesh { name = SkirtMeshName };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.boneWeights = weights;
            mesh.bindposes = new[] { Matrix4x4.identity };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static ClothDeformer PopulateScene(Scene scene, Mesh mesh, ClothSetting setting)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("the scene must be loaded", nameof(scene));
            }

            if (mesh == null)
            {
                throw new ArgumentNullException(nameof(mesh));
            }

            if (setting == null)
            {
                throw new ArgumentNullException(nameof(setting));
            }

            if (scene.rootCount != 0)
            {
                throw new InvalidOperationException("the cloth demo scene is built into an empty scene, but '" + scene.name + "' has " + scene.rootCount + " objects");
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

            var stats = new GameObject(StatsName);
            stats.AddComponent<ClothStatsLog>();
            SceneManager.MoveGameObjectToScene(stats, scene);

            // 左は同じ骨の動きで布を付けずに描き、右の裾の遅れと見比べられるようにする。
            Character(scene, PlainName, PlainPosition, mesh, false);
            var renderer = Character(scene, ClothName, ClothPosition, mesh, true);
            var deformer = renderer.gameObject.AddComponent<ClothDeformer>();
            deformer.Setting = setting;

            EditorSceneManager.MarkSceneDirty(scene);
            return deformer;
        }

        private static SkinnedMeshRenderer Character(Scene scene, string name, Vector3 position, Mesh mesh, bool withLegColliders)
        {
            var root = new GameObject(name);
            root.transform.position = position;
            SceneManager.MoveGameObjectToScene(root, scene);

            var hips = Empty(HipsName, root.transform, new Vector3(0f, WaistHeight, 0f));
            hips.gameObject.AddComponent<ClothDemoSway>();
            Leg(hips, LeftLegName, -LegSpacing, LeftLegColliderId, withLegColliders);
            Leg(hips, RightLegName, LegSpacing, RightLegColliderId, withLegColliders);

            // メッシュの空間を Hips に重ね、bindpose が単位行列のまま骨に合うようにする。
            var skirt = Empty(SkirtName, root.transform, new Vector3(0f, WaistHeight, 0f));
            var renderer = skirt.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = new[] { hips };
            renderer.rootBone = hips;
            renderer.localBounds = mesh.bounds;
            renderer.sharedMaterial = DefaultMaterial();
            return renderer;
        }

        // 布は ClothCollider をシーン全体から Id で探すので、左にも付けると右の布が左の脚まで当たりに数える。左には見た目だけを置く。
        private static void Leg(Transform hips, string name, float x, string colliderId, bool withCollider)
        {
            var leg = Empty(name, hips, new Vector3(x, -(LegTopDepth + (LegLength * 0.5f)), 0f));
            if (withCollider)
            {
                var collider = leg.gameObject.AddComponent<ClothCollider>();
                collider.Id = colliderId;
                collider.Kind = ClothColliderKind.Capsule;
                collider.Axis = ClothColliderAxis.Y;
                collider.Radius = LegRadius;
                collider.Length = LegLength;
            }

            var visual = Primitive(PrimitiveType.Capsule, VisualName, leg);
            visual.transform.localScale = new Vector3(LegRadius * 2f, (LegLength + (LegRadius * 2f)) * 0.5f, LegRadius * 2f);
        }

        private static Transform Empty(string name, Transform parent, Vector3 localPosition)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            transform.localPosition = localPosition;
            return transform;
        }

        // 布は ClothCollider だけで当てるので、物理の当たりは外して重さを増やさない。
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

        // 描画パイプラインごとに既定の材質が違うので、プリミティブが使うものをスカートにも使う。
        private static Material DefaultMaterial()
        {
            var probe = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                return probe.GetComponent<MeshRenderer>().sharedMaterial;
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        private static bool IsCookedFor(ClothSetting setting, Mesh mesh)
        {
            if (setting.Parts.Count == 0)
            {
                return false;
            }

            foreach (var part in setting.Parts)
            {
                var cooked = part == null ? null : setting.FindCooked(part.Id);
                if (cooked == null || !cooked.IsCookedFor(mesh.vertexCount))
                {
                    return false;
                }
            }

            return true;
        }

        private static string FolderOf(string scenePath)
        {
            ValidateScenePath(scenePath);
            var slash = scenePath.LastIndexOf('/');
            return scenePath.Substring(0, slash);
        }

        private static int Triangle(int[] triangles, int t, int a, int b, int c)
        {
            triangles[t++] = a;
            triangles[t++] = b;
            triangles[t++] = c;
            return t;
        }
    }
}
