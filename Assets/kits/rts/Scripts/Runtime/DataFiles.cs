using UnityEngine;

namespace Rts.Runtime
{
    // ブートストラップが読む JSON の組。シーンビルダーがキットの外 (ゲームやサンプル) の JSON を 1 度に渡せるようにするため。
    // 空の欄はキットの Resources/Rts のファイルで埋める (WithKitFiles)。
    public readonly struct DataFiles
    {
        public DataFiles(
            TextAsset rules = null,
            TextAsset factions = null,
            TextAsset terrain = null,
            TextAsset resources = null,
            TextAsset units = null,
            TextAsset buildings = null,
            TextAsset maps = null,
            TextAsset movement = null,
            TextAsset combat = null,
            TextAsset economy = null,
            TextAsset view = null,
            TextAsset inputActions = null,
            TextAsset strings = null,
            TextAsset ai = null,
            TextAsset voice = null)
        {
            Rules = rules;
            Factions = factions;
            Terrain = terrain;
            Resources = resources;
            Units = units;
            Buildings = buildings;
            Maps = maps;
            Movement = movement;
            Combat = combat;
            Economy = economy;
            View = view;
            InputActions = inputActions;
            Strings = strings;
            Ai = ai;
            Voice = voice;
        }

        public static DataFiles Kit => FromResources(ResourcePaths.Folder);

        public TextAsset Rules { get; }

        public TextAsset Factions { get; }

        public TextAsset Terrain { get; }

        public TextAsset Resources { get; }

        public TextAsset Units { get; }

        public TextAsset Buildings { get; }

        public TextAsset Maps { get; }

        public TextAsset Movement { get; }

        public TextAsset Combat { get; }

        public TextAsset Economy { get; }

        public TextAsset View { get; }

        public TextAsset InputActions { get; }

        public TextAsset Strings { get; }

        // 敵の AI の難しさ。
        public TextAsset Ai { get; }

        // 声の命令の班・言い回し・読み。VoiceControl が自分の欄に何も入れていなければこれを読む。
        public TextAsset Voice { get; }

        // folder は Resources の下のフォルダ (拡張子とファイル名を除く)。無いファイルの欄は空のまま返す。
        public static DataFiles FromResources(string folder)
        {
            return new DataFiles(
                Load(folder, ResourcePaths.RulesFile),
                Load(folder, ResourcePaths.FactionsFile),
                Load(folder, ResourcePaths.TerrainFile),
                Load(folder, ResourcePaths.ResourcesFile),
                Load(folder, ResourcePaths.UnitsFile),
                Load(folder, ResourcePaths.BuildingsFile),
                Load(folder, ResourcePaths.MapsFile),
                Load(folder, ResourcePaths.MovementFile),
                Load(folder, ResourcePaths.CombatFile),
                Load(folder, ResourcePaths.EconomyFile),
                Load(folder, ResourcePaths.ViewFile),
                Load(folder, ResourcePaths.InputActionsFile),
                Load(folder, ResourcePaths.StringsFile),
                Load(folder, ResourcePaths.AiFile),
                Load(folder, ResourcePaths.VoiceFile));
        }

        // ゲームが一部のファイルだけを替えたとき、残りをキットのもので遊べるようにする。Play の Awake と同じ埋め方。
        public DataFiles WithKitFiles()
        {
            var kit = Kit;
            return new DataFiles(
                Or(Rules, kit.Rules),
                Or(Factions, kit.Factions),
                Or(Terrain, kit.Terrain),
                Or(Resources, kit.Resources),
                Or(Units, kit.Units),
                Or(Buildings, kit.Buildings),
                Or(Maps, kit.Maps),
                Or(Movement, kit.Movement),
                Or(Combat, kit.Combat),
                Or(Economy, kit.Economy),
                Or(View, kit.View),
                Or(InputActions, kit.InputActions),
                Or(Strings, kit.Strings),
                Or(Ai, kit.Ai),
                Or(Voice, kit.Voice));
        }

        private static TextAsset Load(string folder, string file)
        {
            return UnityEngine.Resources.Load<TextAsset>(ResourcePaths.PathIn(folder, file));
        }

        private static TextAsset Or(TextAsset asset, TextAsset kit)
        {
            return asset != null ? asset : kit;
        }
    }
}
