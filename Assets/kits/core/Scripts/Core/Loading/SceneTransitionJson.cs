using System.Collections.Generic;

namespace GameKit.Core
{
    public static class SceneTransitionJson
    {
        public const string ResourcePath = "Tuning/scene-transition";

        public const string FadeOutSecondsItem = "fadeOutSeconds";
        public const string FadeInSecondsItem = "fadeInSeconds";
        public const string MinimumLoadingSecondsItem = "minimumLoadingSeconds";
        public const string ScenesItem = "scenes";

        public const string IdItem = "id";
        public const string ScenePathItem = "scenePath";

        private const string _kind = "scene transition JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            FadeOutSecondsItem,
            FadeInSecondsItem,
            MinimumLoadingSecondsItem,
            ScenesItem,
        };

        public static IReadOnlyList<string> SceneItemNames { get; } = new[]
        {
            IdItem,
            ScenePathItem,
        };

        public static SceneTransitionSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var fadeOutSeconds = fields.ReadFloat(FadeOutSecondsItem, SceneTransitionSpec.DefaultFadeOutSeconds);
                var fadeInSeconds = fields.ReadFloat(FadeInSecondsItem, SceneTransitionSpec.DefaultFadeInSeconds);
                var minimumLoadingSeconds = fields.ReadFloat(MinimumLoadingSecondsItem, SceneTransitionSpec.DefaultMinimumLoadingSeconds);
                var scenes = SpecJsonReader.ReadList(fields, ScenesItem, SceneItemNames, ReadScene);
                return SpecJsonReader.Build(
                    fields,
                    ItemNames,
                    () => new SceneTransitionSpec(fadeOutSeconds, fadeInSeconds, minimumLoadingSeconds, scenes));
            });
        }

        private static SceneEntry ReadScene(ServerDataJson.Fields entry)
        {
            return new SceneEntry(SpecJsonReader.RequireText(entry, IdItem), SpecJsonReader.RequireText(entry, ScenePathItem));
        }
    }
}
