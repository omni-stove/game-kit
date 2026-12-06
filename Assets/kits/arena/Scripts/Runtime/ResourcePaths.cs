namespace Arena.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Arena にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Arena";
        public const string TuningFile = "tuning";
        public const string PartsFile = "parts";
        public const string RobotsFile = "robots";
        public const string StarterFile = "starter";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PartsPath = Folder + "/" + PartsFile;
        public const string RobotsPath = Folder + "/" + RobotsFile;
        public const string StarterPath = Folder + "/" + StarterFile;
    }
}
