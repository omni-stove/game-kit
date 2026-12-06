namespace Brawler.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Brawler にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を Files.FromResources で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Brawler";
        public const string TuningFile = "tuning";
        public const string MovesFile = "moves";
        public const string EnemiesFile = "enemies";
        public const string StagesFile = "stages";
        public const string ViewFile = "view";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string MovesPath = Folder + "/" + MovesFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string ViewPath = Folder + "/" + ViewFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
