namespace Tactics.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Tactics にある JSON を指す。
    public static class TacticsResources
    {
        public const string Folder = "Tactics";
        public const string RulesPath = Folder + "/rules";
        public const string TerrainPath = Folder + "/terrain";
        public const string UnitsPath = Folder + "/units";
        public const string AiPath = Folder + "/ai";
        public const string MapPath = Folder + "/map";
        public const string InputActionsPath = Folder + "/input";
    }
}
