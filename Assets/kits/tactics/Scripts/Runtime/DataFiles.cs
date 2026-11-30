using UnityEngine;

namespace Tactics.Runtime
{
    // ブートストラップが読む 6 つの JSON の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄はキットの Resources/Tactics のファイルで埋める (WithKitFiles)。
    public readonly struct DataFiles
    {
        public DataFiles(TextAsset rules, TextAsset terrain, TextAsset units, TextAsset ai, TextAsset map, TextAsset inputActions)
        {
            Rules = rules;
            Terrain = terrain;
            Units = units;
            Ai = ai;
            Map = map;
            InputActions = inputActions;
        }

        public TextAsset Rules { get; }

        public TextAsset Terrain { get; }

        public TextAsset Units { get; }

        public TextAsset Ai { get; }

        public TextAsset Map { get; }

        public TextAsset InputActions { get; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            return new DataFiles(
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.RulesFile)),
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.TerrainFile)),
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.UnitsFile)),
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.AiFile)),
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.MapFile)),
                Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, ResourcePaths.InputActionsFile)));
        }

        public static DataFiles Kit => FromResources(ResourcePaths.Folder);

        // ゲームが一部のファイルだけを替えたとき、残りをキットのもので遊べるようにする。Play の Awake と同じ埋め方。
        public DataFiles WithKitFiles()
        {
            return new DataFiles(
                Or(Rules, ResourcePaths.RulesPath),
                Or(Terrain, ResourcePaths.TerrainPath),
                Or(Units, ResourcePaths.UnitsPath),
                Or(Ai, ResourcePaths.AiPath),
                Or(Map, ResourcePaths.MapPath),
                Or(InputActions, ResourcePaths.InputActionsPath));
        }

        private static TextAsset Or(TextAsset asset, string kitPath)
        {
            return asset != null ? asset : Resources.Load<TextAsset>(kitPath);
        }
    }
}
