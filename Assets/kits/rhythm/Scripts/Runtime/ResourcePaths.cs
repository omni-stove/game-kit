namespace Rhythm.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Rhythm にある JSON を指す。
    public static class ResourcePaths
    {
        public const string Folder = "Rhythm";
        public const string TuningFile = "tuning";
        public const string SongsFile = "songs";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string SongsPath = Folder + "/" + SongsFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
