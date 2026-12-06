namespace Arena.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Arena にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を Files.FromResources で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Arena";
        public const string TuningFile = "tuning";
        public const string PartsFile = "parts";
        public const string RobotsFile = "robots";
        public const string StarterFile = "starter";
        public const string StagesFile = "stages";
        public const string InputActionsFile = "input";
        public const string BehaviorsFile = "behaviors";
        public const string TournamentFile = "tournament";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PartsPath = Folder + "/" + PartsFile;
        public const string RobotsPath = Folder + "/" + RobotsFile;
        public const string StarterPath = Folder + "/" + StarterFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
        public const string BehaviorsPath = Folder + "/" + BehaviorsFile;
        public const string TournamentPath = Folder + "/" + TournamentFile;
    }
}
