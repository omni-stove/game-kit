using System.Collections.Generic;
using GameKit.Runtime;

namespace Tactics.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Tactics にある JSON を指す。
    public static class ResourcePaths
    {
        public const string Folder = "Tactics";
        public const string RulesFile = "rules";
        public const string TerrainFile = "terrain";
        public const string UnitsFile = "units";
        public const string AiFile = "ai";
        public const string MapFile = "map";
        public const string InputActionsFile = "input";
        public const string SoundsFile = "sounds";
        public const string FeedbackFile = "feedback";
        public const string TouchControlsFile = "touch-controls";

        public const string RulesPath = Folder + "/" + RulesFile;
        public const string TerrainPath = Folder + "/" + TerrainFile;
        public const string UnitsPath = Folder + "/" + UnitsFile;
        public const string AiPath = Folder + "/" + AiFile;
        public const string MapPath = Folder + "/" + MapFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string SoundsPath = Folder + "/" + SoundsFile;
        public const string FeedbackPath = Folder + "/" + FeedbackFile;
        public const string TouchControlsPath = Folder + "/" + TouchControlsFile;

        // タッチ操作の並べ方を組に入れないのは、並べ方は入力の定義に合わせてキットが決めるもので、ゲームごとの JSON の組 (デモ) に写させないため。
        public static IReadOnlyList<string> Files { get; } = new[] { RulesFile, TerrainFile, UnitsFile, AiFile, MapFile, InputActionsFile, SoundsFile, FeedbackFile };

        public static DataFileSet KitData => DataFileSet.FromResources(Folder, Files);

        public static DataFileSet EmptyData()
        {
            return new DataFileSet(Files);
        }

        public static DataFileSet DataIn(string folder)
        {
            return DataFileSet.FromResources(folder, Files);
        }
    }
}
