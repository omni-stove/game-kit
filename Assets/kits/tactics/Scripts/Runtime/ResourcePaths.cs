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

        public const string RulesPath = Folder + "/" + RulesFile;
        public const string TerrainPath = Folder + "/" + TerrainFile;
        public const string UnitsPath = Folder + "/" + UnitsFile;
        public const string AiPath = Folder + "/" + AiFile;
        public const string MapPath = Folder + "/" + MapFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;

        public static IReadOnlyList<string> Files { get; } = new[] { RulesFile, TerrainFile, UnitsFile, AiFile, MapFile, InputActionsFile };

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
