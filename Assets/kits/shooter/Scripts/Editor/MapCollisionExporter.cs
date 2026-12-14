using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using GameKit.Editor;
using GameKit.Navigation;
using GameKit.Navigation.Editor;
using GameKit.Runtime;
using GameKit.World;
using Shooter.Core;
using Shooter.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SceneLadder = Shooter.Runtime.Traversal.Ladder;
using SceneWater = Shooter.Runtime.Traversal.Water;

namespace Shooter.Editor
{
    public static class MapCollisionExporter
    {
        public const string MenuPath = "Shooter/Net/Export Server Data";
        public const string LogTag = WorldMapExporter.LogTag;
        public const string ScenesArgument = "-mapScenes";
        public const string OutputFolder = MapCollisionFiles.ServerDataFolder;
        public const string FileExtension = WorldMapExporter.FileExtension;

        private static readonly string[] _builtInExtensions =
        {
            FileExtension, NavMeshFile.Extension, NetMapStructures.Extension, NetMapLadders.Extension, NetMapWater.Extension, NetMapVehicles.Extension,
            NetMapPickups.Extension, NetMapDoors.Extension,
        };

        private static readonly Dictionary<string, Func<IReadOnlyList<GameObject>, string>> _sceneData =
            new Dictionary<string, Func<IReadOnlyList<GameObject>, string>>(StringComparer.Ordinal);

        private static Func<IReadOnlyList<string>> _mapScenes;

        public static string OutputDirectory => MapCollisionFiles.ServerDataDirectory;

        public static IReadOnlyCollection<string> SceneDataExtensions => _sceneData.Keys;

        // マップの一覧はゲーム (取り込んだサンプルなど) が持つので、キットはその読み込み時に渡してもらう。
        // 渡す側はシーンが無ければ作ってから一覧を返してよい。
        public static void UseMapScenes(Func<IReadOnlyList<string>> provider)
        {
            _mapScenes = provider;
        }

        // 当たりや NavMesh のほかにシーンから書き出すマップのデータ (<マップ><extension>) を、ゲームが読み込み時に足す。
        // 拡張子ごとに 1 つにするのは、スクリプトの読み込み直しで同じ書き手が登録し直しても 2 度書かないため。
        public static void UseSceneData(string extension, Func<IReadOnlyList<GameObject>, string> write)
        {
            if (string.IsNullOrWhiteSpace(extension) || !extension.StartsWith(".", StringComparison.Ordinal) || extension.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException(LogTag + " '" + extension + "' is not a file extension starting with '.'", nameof(extension));
            }

            if (Array.IndexOf(_builtInExtensions, extension) >= 0)
            {
                throw new ArgumentException(LogTag + " " + extension + " is already written by the exporter", nameof(extension));
            }

            _sceneData[extension] = write ?? throw new ArgumentNullException(nameof(write));
        }

        [MenuItem(MenuPath)]
        public static void Export()
        {
            // 一覧を作る側 (シーンの自動生成) は保存の確認なしにシーンを開き直すので、確認と構成の控えはその前に済ませる
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log(LogTag + " export canceled");
                return;
            }

            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scenes = ParseScenesArgument(Environment.GetCommandLineArgs()) ?? _mapScenes?.Invoke();
                if (scenes == null || scenes.Count == 0)
                {
                    throw new InvalidOperationException(
                        LogTag + " no map scenes to export; pass " + ScenesArgument + " <a.unity,b.unity> or register them with UseMapScenes");
                }

                var written = ExportScenes(scenes, OutputDirectory);
                RemoveStaleFiles(OutputDirectory, written);
            }
            finally
            {
                RestoreSetup(setup);
            }
        }

        private static void RestoreSetup(SceneSetup[] setup)
        {
            // Untitled のシーンは戻せないので、保存済みのシーンだけのときに開き直す
            if (setup.Length > 0 && Array.TrueForAll(setup, s => !string.IsNullOrEmpty(s.path)))
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static IReadOnlyList<string> ParseScenesArgument(IReadOnlyList<string> args)
        {
            if (args == null)
            {
                return null;
            }

            for (var i = 0; i < args.Count; i++)
            {
                if (!string.Equals(args[i], ScenesArgument, StringComparison.Ordinal))
                {
                    continue;
                }

                if (i + 1 >= args.Count || string.IsNullOrWhiteSpace(args[i + 1]) || args[i + 1].StartsWith("-", StringComparison.Ordinal))
                {
                    throw new ArgumentException(LogTag + " " + ScenesArgument + " needs comma-separated scene paths", nameof(args));
                }

                var scenes = new List<string>();
                foreach (var part in args[i + 1].Split(','))
                {
                    if (!string.IsNullOrWhiteSpace(part))
                    {
                        scenes.Add(part.Trim());
                    }
                }

                return scenes;
            }

            return null;
        }

        public static string MapName(string scenePath)
        {
            if (string.IsNullOrWhiteSpace(scenePath) || !scenePath.EndsWith(".unity", StringComparison.Ordinal))
            {
                throw new ArgumentException(LogTag + " '" + scenePath + "' is not a scene path", nameof(scenePath));
            }

            return Path.GetFileNameWithoutExtension(scenePath);
        }

        public static IReadOnlyList<string> ExportScenes(IReadOnlyList<string> scenePaths, string outputDirectory)
        {
            if (scenePaths == null)
            {
                throw new ArgumentNullException(nameof(scenePaths));
            }

            if (string.IsNullOrWhiteSpace(outputDirectory))
            {
                throw new ArgumentException("output directory must not be empty", nameof(outputDirectory));
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var scenePath in scenePaths)
            {
                if (!names.Add(MapName(scenePath)))
                {
                    throw new ArgumentException(LogTag + " two scenes are named " + MapName(scenePath), nameof(scenePaths));
                }

                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                {
                    throw new FileNotFoundException(LogTag + " scene " + scenePath + " does not exist", scenePath);
                }
            }

            Directory.CreateDirectory(outputDirectory);
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var written = new List<string>();
            try
            {
                foreach (var scenePath in scenePaths)
                {
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    var map = Collect(scene);
                    var path = Path.Combine(outputDirectory, MapName(scenePath) + FileExtension);
                    WorldMapExporter.WriteFile(path, map);
                    written.Add(path);
                    Debug.Log(LogTag + " wrote " + path + " from " + scenePath + " (" + WorldMapExporter.Describe(map) + ")");

                    var navMesh = NavMeshExporter.Capture(scene);
                    var navMeshPath = Path.Combine(outputDirectory, MapName(scenePath) + NavMeshFile.Extension);
                    NavMeshExporter.Write(navMesh, navMeshPath);
                    written.Add(navMeshPath);
                    Debug.Log(NavMeshExporter.LogTag + " wrote " + navMeshPath + " from " + scenePath + " (" + navMesh.Vertices.Count
                        + " vertices, " + navMesh.Triangles.Count + " triangles, " + navMesh.Links.Count + " links)");

                    // サーバーは .fpsmap から部品の形しか分からないので、同じ耐久値と崩れ方で壊せるよう並びも書く
                    var structures = CollectStructures(scene.GetRootGameObjects());
                    var structuresPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapStructures.Extension);
                    File.WriteAllText(structuresPath, NetMapStructures.Write(structures));
                    written.Add(structuresPath);
                    Debug.Log(LogTag + " wrote " + structuresPath + " (" + structures.Structures.Count + " structures)");

                    var ladders = CollectLadders(scene.GetRootGameObjects());
                    var laddersPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapLadders.Extension);
                    WorldMapExporter.WriteText(laddersPath, NetMapLadders.Write(ladders));
                    written.Add(laddersPath);
                    Debug.Log(LogTag + " wrote " + laddersPath + " from " + scenePath + " (" + ladders.Ladders.Count + " ladders)");

                    var doors = CollectDoors(scene.GetRootGameObjects());
                    var doorsPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapDoors.Extension);
                    WorldMapExporter.WriteText(doorsPath, NetMapDoors.Write(doors));
                    written.Add(doorsPath);
                    Debug.Log(LogTag + " wrote " + doorsPath + " from " + scenePath + " (" + doors.Doors.Count + " doors)");

                    var water = CollectWater(scene.GetRootGameObjects());
                    var waterPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapWater.Extension);
                    WorldMapExporter.WriteText(waterPath, NetMapWater.Write(water));
                    written.Add(waterPath);
                    Debug.Log(LogTag + " wrote " + waterPath + " from " + scenePath + " (" + water.Water.Count + " water volumes)");

                    var vehicles = MapVehicleExporter.Collect(scene.GetRootGameObjects());
                    var vehiclesPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapVehicles.Extension);
                    WorldMapExporter.WriteText(vehiclesPath, NetMapVehicles.Write(vehicles));
                    written.Add(vehiclesPath);
                    Debug.Log(LogTag + " wrote " + vehiclesPath + " from " + scenePath + " (" + vehicles.Vehicles.Count + " vehicles)");

                    var pickups = MapPickupExporter.Collect(scene.GetRootGameObjects());
                    var pickupsPath = Path.Combine(outputDirectory, MapName(scenePath) + NetMapPickups.Extension);
                    WorldMapExporter.WriteText(pickupsPath, NetMapPickups.Write(pickups));
                    written.Add(pickupsPath);
                    Debug.Log(LogTag + " wrote " + pickupsPath + " from " + scenePath + " (" + pickups.Pickups.Count + " pickups, "
                        + pickups.AmmoCrates.Count + " ammo crates)");

                    foreach (var data in _sceneData)
                    {
                        var dataPath = Path.Combine(outputDirectory, MapName(scenePath) + data.Key);
                        WorldMapExporter.WriteText(dataPath, data.Value(scene.GetRootGameObjects()));
                        written.Add(dataPath);
                        Debug.Log(LogTag + " wrote " + dataPath + " from " + scenePath);
                    }
                }
            }
            finally
            {
                RestoreSetup(setup);
            }

            return written;
        }

        // スナップショットははしごをこの並びの番号で指すので、サーバーとクライアントは同じファイルを読む。
        // 無効なはしごはプレイ中につかまれない (Ladder.Enabled に載らない) ので書き出さない。
        public static NetMapLadders CollectLadders(IReadOnlyList<GameObject> roots)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            var ladders = new List<MapLadder>();
            var invalid = new List<string>();
            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var ladder in root.GetComponentsInChildren<SceneLadder>(false))
                {
                    if (!ladder.enabled)
                    {
                        continue;
                    }

                    try
                    {
                        ladders.Add(new MapLadder(ladder.Span, ladder.CreateSpec()));
                    }
                    catch (ArgumentException e)
                    {
                        invalid.Add(WorldMapExporter.PathOf(ladder.transform) + " (" + e.Message + ")");
                    }
                }
            }

            // 書き出さないと、サーバーとクライアントの予測でだけつかまれないはしごになる
            if (invalid.Count > 0)
            {
                throw new InvalidOperationException(LogTag + " these ladders have invalid settings: " + string.Join(", ", invalid));
            }

            return new NetMapLadders(ladders);
        }

        // 番号は Collect が板の当たりに付ける組 (MapColliderGroups.Door) と同じく、有効で動いているドアだけをシーンの並び順で数える。
        // 無効なドアはプレイ中に破れないので、板はただの壁として動かない物の当たりに入る。
        public static NetMapDoors CollectDoors(IReadOnlyList<GameObject> roots)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            var sources = ExportedDoors(roots);
            if (sources.Count > MapColliderGroups.MaxDoors)
            {
                throw new InvalidOperationException(LogTag + " the scene has " + sources.Count + " doors; at most " + MapColliderGroups.MaxDoors + " can be exported");
            }

            var doors = new List<MapDoor>(sources.Count);
            var invalid = new List<string>();
            var owners = new Dictionary<Transform, Component>();
            var allPanels = new HashSet<Transform>();
            foreach (var candidate in sources)
            {
                if (candidate.Panel != null)
                {
                    allPanels.Add(candidate.Panel);
                }
            }

            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                var component = (Component)source;
                var panel = source.Panel;
                if (panel == null)
                {
                    invalid.Add(WorldMapExporter.PathOf(component.transform) + " (has no panel)");
                    continue;
                }

                if (owners.TryGetValue(panel, out var owner))
                {
                    invalid.Add(WorldMapExporter.PathOf(component.transform) + " (shares its panel " + WorldMapExporter.PathOf(panel) + " with " + WorldMapExporter.PathOf(owner.transform) + ")");
                    continue;
                }

                owners.Add(panel, component);

                // 当たりの無い板はサーバーで道を塞がず、破っても外す物が無い
                // GroupOf は入れ子の板の当たりを近い方のドアの組に入れるので、ここも近い板がこのドアの当たりだけ数える
                if (!Array.Exists(panel.GetComponentsInChildren<Collider>(true), c => IsExported(c) && WorldMapExporter.ToWorldCollider(c, 0, 0) != null && NearestPanel(c, allPanels) == panel))
                {
                    invalid.Add(WorldMapExporter.PathOf(component.transform) + " (its panel " + WorldMapExporter.PathOf(panel) + " has no enabled, non-trigger collider)");
                    continue;
                }

                try
                {
                    doors.Add(new MapDoor(source.PanelCenter.ToNumerics(), source.PanelFacing.ToNumerics(), source.PanelSize.ToNumerics(), MapColliderGroups.Door(i)));
                }
                catch (ArgumentException e)
                {
                    invalid.Add(WorldMapExporter.PathOf(component.transform) + " (" + e.Message + ")");
                }
            }

            // 書き出さないと、オフラインでだけ破れて、サーバーでは通れないままのドアになる
            if (invalid.Count > 0)
            {
                throw new InvalidOperationException(LogTag + " these doors have invalid settings: " + string.Join(", ", invalid));
            }

            return new NetMapDoors(doors);
        }

        private static Transform NearestPanel(Collider collider, HashSet<Transform> panels)
        {
            for (var parent = collider.transform; parent != null; parent = parent.parent)
            {
                if (panels.Contains(parent))
                {
                    return parent;
                }
            }

            return null;
        }

        private static List<IBreachDoorSource> ExportedDoors(IReadOnlyList<GameObject> roots)
        {
            var doors = new List<IBreachDoorSource>();
            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var door in root.GetComponentsInChildren<IBreachDoorSource>(true))
                {
                    var component = door as Component;
                    if (component == null || !component.gameObject.activeInHierarchy || (component is Behaviour behaviour && !behaviour.enabled))
                    {
                        continue;
                    }

                    doors.Add(door);
                }
            }

            return doors;
        }

        private static Dictionary<Transform, int> DoorPanels(IReadOnlyList<GameObject> roots)
        {
            var panels = new Dictionary<Transform, int>();
            var doors = ExportedDoors(roots);
            for (var i = 0; i < doors.Count && i < MapColliderGroups.MaxDoors; i++)
            {
                var panel = doors[i].Panel;
                if (panel != null && !panels.ContainsKey(panel))
                {
                    panels.Add(panel, i);
                }
            }

            return panels;
        }

        private static bool IsExported(Collider collider)
        {
            return WorldMapExporter.IsExported(collider) && IsOffVehicles(collider);
        }

        // 乗り物は動くので、サーバーは .fpsmap の形ではなく乗り物の書き出し (MapVehicleExporter) の車体で当てる
        private static bool IsOffVehicles(Collider collider)
        {
            return collider.GetComponentInParent<Vehicle>(true) == null;
        }

        // 無効な水はプレイ中に泳げない (Water.Enabled に載らない) ので書き出さない。
        public static NetMapWater CollectWater(IReadOnlyList<GameObject> roots)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            var water = new List<MapWater>();
            var invalid = new List<string>();
            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var volume in root.GetComponentsInChildren<SceneWater>(false))
                {
                    if (!volume.enabled)
                    {
                        continue;
                    }

                    try
                    {
                        water.Add(new MapWater(volume.Box));
                    }
                    catch (ArgumentException e)
                    {
                        invalid.Add(WorldMapExporter.PathOf(volume.transform) + " (" + e.Message + ")");
                    }
                }
            }

            // 書き出さないと、オフラインでだけ泳げる水になる
            if (invalid.Count > 0)
            {
                throw new InvalidOperationException(LogTag + " these water volumes have invalid settings: " + string.Join(", ", invalid));
            }

            return new NetMapWater(water);
        }

        public static IReadOnlyList<string> RemoveStaleFiles(string outputDirectory, IReadOnlyCollection<string> keep)
        {
            if (keep == null)
            {
                throw new ArgumentNullException(nameof(keep));
            }

            var removed = new List<string>();
            if (!Directory.Exists(outputDirectory))
            {
                return removed;
            }

            var kept = new HashSet<string>(StringComparer.Ordinal);
            foreach (var path in keep)
            {
                kept.Add(Path.GetFullPath(path));
            }

            var files = new List<string>();
            foreach (var extension in _builtInExtensions)
            {
                files.AddRange(Directory.GetFiles(outputDirectory, "*" + extension));
            }

            foreach (var extension in _sceneData.Keys)
            {
                files.AddRange(Directory.GetFiles(outputDirectory, "*" + extension));
            }

            foreach (var path in files)
            {
                if (kept.Contains(Path.GetFullPath(path)))
                {
                    continue;
                }

                File.Delete(path);
                removed.Add(path);
                Debug.Log(LogTag + " removed " + path + " (not one of the exported maps)");
            }

            return removed;
        }

        public static WorldMap Collect(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException(LogTag + " the scene is not loaded", nameof(scene));
            }

            return Collect(scene.GetRootGameObjects());
        }

        public static WorldMap Collect(IReadOnlyList<GameObject> roots, List<Collider> sourcesById = null)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            // 番号はサーバーが同じ並びで数え直せるよう、有効・無効を問わずシーンの並び順で振る
            var structures = new Dictionary<DestructibleStructure, int>();
            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var structure in root.GetComponentsInChildren<DestructibleStructure>(true))
                {
                    structures.Add(structure, structures.Count);
                }
            }

            var bodies = new RigidbodyColliderGroups(roots);
            var doorPanels = DoorPanels(roots);
            return WorldMapExporter.Collect(roots, IsOffVehicles, collider => GroupOf(collider, doorPanels, structures, bodies), sourcesById);
        }

        // 番号は Collect と同じく、有効・無効を問わずシーンの並び順で振る。
        // 防衛物は HordeRunner が無効の物を拾わない (FindObjectsInactive.Exclude) のに合わせ、有効なものだけを書く
        public static NetMapStructures CollectStructures(IReadOnlyList<GameObject> roots)
        {
            if (roots == null)
            {
                throw new ArgumentNullException(nameof(roots));
            }

            var layouts = new List<StructureLayout>();
            var fortifications = new List<MapFortification>();
            foreach (var root in roots)
            {
                if (root == null)
                {
                    continue;
                }

                foreach (var structure in root.GetComponentsInChildren<DestructibleStructure>(true))
                {
                    var fortification = structure.GetComponent<HordeFortification>();
                    if (fortification != null && fortification.enabled && fortification.gameObject.activeInHierarchy)
                    {
                        fortifications.Add(new MapFortification(
                            layouts.Count, fortification.transform.position.ToNumerics(), fortification.StartsBuilt, fortification.NameKey));
                    }

                    layouts.Add(structure.Integrity.Layout);
                }
            }

            return new NetMapStructures(layouts, fortifications);
        }

        // ドアの板は破ったときにサーバーが外すので、板が剛体や壊せる建物の部品の下にあってもドアの組を先にする。
        // 板の中に入れ子の板があれば、近い方のドアの組にする
        private static int GroupOf(
            Collider collider, Dictionary<Transform, int> doorPanels, Dictionary<DestructibleStructure, int> structures, RigidbodyColliderGroups bodies)
        {
            for (var parent = collider.transform; parent != null && doorPanels.Count > 0; parent = parent.parent)
            {
                if (doorPanels.TryGetValue(parent, out var doorIndex))
                {
                    return MapColliderGroups.Door(doorIndex);
                }
            }

            var piece = collider.GetComponentInParent<DestructiblePiece>(true);
            if (piece != null)
            {
                var structure = piece.GetComponentInParent<DestructibleStructure>(true);
                if (structure != null && structures.TryGetValue(structure, out var structureIndex))
                {
                    return MapColliderGroups.Piece(structureIndex, piece.Index);
                }
            }

            return bodies.GroupOf(collider);
        }
    }
}
