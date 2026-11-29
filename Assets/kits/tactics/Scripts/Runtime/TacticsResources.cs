using System;

namespace Tactics.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Tactics にある JSON を指す。
    public static class TacticsResources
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

        // ゲームやサンプルが自分の Resources の下の別のフォルダに同じ名前のファイルを置けるよう、フォルダを替えたパスを作る。
        // 同じ Tactics フォルダに置かせないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
        public static string PathIn(string folder, string file)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the Resources folder must not be empty", nameof(folder));
            }

            if (string.IsNullOrWhiteSpace(file))
            {
                throw new ArgumentException("the file name must not be empty", nameof(file));
            }

            return folder.Trim().Replace('\\', '/').TrimEnd('/') + "/" + file;
        }
    }
}
