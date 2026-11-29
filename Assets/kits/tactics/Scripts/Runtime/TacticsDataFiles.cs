using UnityEngine;

namespace Tactics.Runtime
{
    // ブートストラップが読む 6 つの JSON の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄はキットの Resources/Tactics のファイルで埋める (WithKitFiles)。
    public readonly struct TacticsDataFiles
    {
        public TacticsDataFiles(TextAsset rules, TextAsset terrain, TextAsset units, TextAsset ai, TextAsset map, TextAsset inputActions)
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
        public static TacticsDataFiles FromResources(string folder)
        {
            return new TacticsDataFiles(
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.RulesFile)),
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.TerrainFile)),
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.UnitsFile)),
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.AiFile)),
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.MapFile)),
                Resources.Load<TextAsset>(TacticsResources.PathIn(folder, TacticsResources.InputActionsFile)));
        }

        public static TacticsDataFiles Kit => FromResources(TacticsResources.Folder);

        // ゲームが一部のファイルだけを替えたとき、残りをキットのもので遊べるようにする。Play の Awake と同じ埋め方。
        public TacticsDataFiles WithKitFiles()
        {
            return new TacticsDataFiles(
                Or(Rules, TacticsResources.RulesPath),
                Or(Terrain, TacticsResources.TerrainPath),
                Or(Units, TacticsResources.UnitsPath),
                Or(Ai, TacticsResources.AiPath),
                Or(Map, TacticsResources.MapPath),
                Or(InputActions, TacticsResources.InputActionsPath));
        }

        private static TextAsset Or(TextAsset asset, string kitPath)
        {
            return asset != null ? asset : Resources.Load<TextAsset>(kitPath);
        }
    }
}
