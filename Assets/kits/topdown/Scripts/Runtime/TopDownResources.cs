namespace TopDown.Runtime
{
    // Resources.Load の拡張子を除いたパス。キットの Resources/TopDown にある JSON を指す。
    // ファイル名を分けて持つのは、ゲームが別のフォルダに同じ名前で置いた JSON を TopDownFiles.FromResources で引けるようにするため。
    public static class TopDownResources
    {
        public const string Folder = "TopDown";
        public const string TuningFile = "tuning";
        public const string StaminaFile = "stamina";
        public const string EnemiesFile = "enemies";
        public const string BehaviorsFile = "behaviors";
        public const string RoomsFile = "rooms";
        public const string InputActionsFile = "input";
        public const string TuningPath = Folder + "/" + TuningFile;
        public const string StaminaPath = Folder + "/" + StaminaFile;
        public const string EnemiesPath = Folder + "/" + EnemiesFile;
        public const string BehaviorsPath = Folder + "/" + BehaviorsFile;
        public const string RoomsPath = Folder + "/" + RoomsFile;
        public const string InputActionsPath = Folder + "/" + InputActionsFile;
    }
}
