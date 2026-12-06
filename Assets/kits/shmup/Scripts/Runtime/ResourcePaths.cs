namespace Shmup.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Shmup にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を Files.FromResources で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Shmup";
        public const string TuningFile = "tuning";
        public const string PatternsFile = "patterns";
        public const string EnemiesFile = "enemies";
        public const string StageFile = "stage";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string PatternsPath = Folder + "/" + PatternsFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagePath = Folder + "/" + StageFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
