namespace GameKit.Samples.Minimal
{
    // Demo のサンプルと同じプロジェクトに入れても Resources のパスが重ならないよう、サンプルの名前のフォルダーの下に置く。
    public static class MinimalResources
    {
        public const string Root = "GameKitMinimal";

        public const string TuningPath = Root + "/tuning";

        public const string InputActionsPath = Root + "/input";

        public const string FactionsPath = Root + "/factions";

        public const string HitStopPath = Root + "/hit-stop";

        public const string SceneTransitionPath = Root + "/scene-transition";

        public const string ButtonGlyphsPath = Root + "/button-glyphs";

        public const string VolumePath = Root + "/volume";

        public const string LocalizationFolder = Root + "/Localization";

        public const string LanguageListFolder = LocalizationFolder + "/Languages";
    }
}
