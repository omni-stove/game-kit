namespace GameKit.Samples.Minimal
{
    // Demo のサンプルと同じプロジェクトに入れても Resources のパスが重ならないよう、サンプルの名前のフォルダーの下に置く。
    public static class MinimalResources
    {
        public const string Root = "GameKitMinimal";

        public const string TuningPath = Root + "/tuning";

        public const string InputActionsPath = Root + "/input";

        public const string LocalizationFolder = Root + "/Localization";

        public const string LanguageListFolder = LocalizationFolder + "/Languages";
    }
}
