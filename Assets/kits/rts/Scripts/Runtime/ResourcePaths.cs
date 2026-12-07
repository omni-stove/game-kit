using System;
using System.Collections.Generic;
using GameKit.Runtime;

namespace Rts.Runtime
{
    // キットの Resources/Rts にある JSON の名前 (拡張子を除く)。パスの組み立ては KitDataPaths、ファイルの組は DataFileSet に任せる。
    public static class ResourcePaths
    {
        public const string Folder = "Rts";
        public const string RulesFile = "rules";
        public const string FactionsFile = "factions";
        public const string TerrainFile = "terrain";
        public const string ResourcesFile = "resources";
        public const string UnitsFile = "units";
        public const string BuildingsFile = "buildings";
        public const string MapsFile = "maps";
        public const string MovementFile = "movement";
        public const string CombatFile = "combat";
        public const string EconomyFile = "economy";
        public const string ViewFile = "view";
        public const string InputActionsFile = "input";
        public const string AiFile = "ai";

        // 声の命令の班・言い回し・読み。VoiceControl が自分の欄に何も入れていなければこれを読む。
        public const string VoiceFile = "voice";

        // 文言の表 (キーと文の平たい JSON)。無ければ目印の名前にキーをそのまま出す。
        public const string StringsFile = "strings";

        // ブートストラップが読む JSON の名前。DataFileSet はこの名前のほかを断る。
        public static IReadOnlyList<string> DataFileNames { get; } = Array.AsReadOnly(new[]
        {
            RulesFile, FactionsFile, TerrainFile, ResourcesFile, UnitsFile, BuildingsFile, MapsFile,
            MovementFile, CombatFile, EconomyFile, ViewFile, InputActionsFile, StringsFile, AiFile, VoiceFile,
        });

        // 欄がすべて空の組。空の欄は読むときにキットのファイルで埋める (DataFileSet.WithResources)。
        public static DataFileSet NewData()
        {
            return new DataFileSet(DataFileNames);
        }

        // キットの Resources/Rts のファイルの組。
        public static DataFileSet KitData()
        {
            return DataFileSet.FromResources(Folder, DataFileNames);
        }

        // folder は Resources の下のフォルダ。無いファイルの欄は空のまま返す。
        public static DataFileSet DataIn(string folder)
        {
            return DataFileSet.FromResources(folder, DataFileNames);
        }

        // 誤りを知らせるときに示す、キットのファイルのパス (Resources/Rts/view.json など)。
        public static string SourceName(string file)
        {
            return KitDataPaths.SourceName(KitDataPaths.PathIn(Folder, file));
        }
    }
}
