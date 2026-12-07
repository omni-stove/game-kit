using System;

namespace Rts.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Rts にある JSON を指す。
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
        public const string VoiceFile = "voice";

        // 文言の表 (キーと文の平たい JSON)。無ければ目印の名前にキーをそのまま出す。
        public const string StringsFile = "strings";

        // ゲームやサンプルが自分の Resources の下の別のフォルダに同じ名前のファイルを置けるよう、フォルダを替えたパスを作る。
        // 同じ Rts フォルダに置かせないのは、Resources.Load が同じパスの 2 つのファイルのどちらを返すか決まっていないため。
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
