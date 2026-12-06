namespace Action3D.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/Action3D にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を Files.FromResources で引けるようにするため。
    public static class ResourcePaths
    {
        public const string Folder = "Action3D";
        public const string TuningFile = "tuning";
        public const string EnemiesFile = "enemies";
        public const string StagesFile = "stages";
        public const string CameraFile = "camera";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string StagesPath = Folder + "/" + StagesFile;
        public const string CameraPath = Folder + "/" + CameraFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
