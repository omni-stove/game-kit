using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class GraphicsJson
    {
        public const string ResourcePath = "Tuning/graphics";

        public const string VSyncItem = "vSync";

        public const string FrameRateLimitItem = "frameRateLimit";

        public const string QualityLevelItem = "qualityLevel";

        public const string FrameRateChoicesItem = "frameRateChoices";

        public const string HeadlessFrameRateItem = "headlessFrameRate";

        public const string RenderScaleItem = "renderScale";

        public const string RenderScaleChoicesItem = "renderScaleChoices";

        public const string UpscalerItem = "upscaler";

        private const string _kind = "graphics JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[]
        {
            VSyncItem,
            FrameRateLimitItem,
            QualityLevelItem,
            FrameRateChoicesItem,
            HeadlessFrameRateItem,
            RenderScaleItem,
            RenderScaleChoicesItem,
            UpscalerItem,
        };

        public static GraphicsSpec Parse(string text, string sourceName)
        {
            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var fields = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                var choices = ReadChoices(fields, FrameRateChoicesItem);
                var renderScaleChoices = ReadChoices(fields, RenderScaleChoicesItem);
                var upscaler = fields.ReadEnum(UpscalerItem, GraphicsSpec.DefaultUpscaler);
                try
                {
                    var defaults = new GraphicsSettings(
                        ScreenResolution.Native,
                        fields.ReadInt(QualityLevelItem, GraphicsSettings.DefaultQualityLevel),
                        fields.ReadBool(VSyncItem, GraphicsSettings.DefaultVSync),
                        fields.ReadInt(FrameRateLimitItem, GraphicsSettings.DefaultFrameRateLimit),
                        fields.ReadInt(RenderScaleItem, GraphicsSettings.DefaultRenderScale));
                    return new GraphicsSpec(
                        defaults,
                        choices,
                        fields.ReadInt(HeadlessFrameRateItem, GraphicsSpec.DefaultHeadlessFrameRate),
                        renderScaleChoices,
                        upscaler);
                }
                catch (ArgumentException e)
                {
                    throw fields.Rejected(ItemOf(e.ParamName), e.Message, e);
                }
            }
            catch (ServerDataJsonException e)
            {
                // チューニングを読む側は TuningJsonException だけを「読めないので既定値で続ける」と扱う。
                var inner = e.InnerException is ArgumentException rejected ? (Exception)rejected : e;
                throw new TuningJsonException(e.SourceName, e.Item, e.Message, inner);
            }
        }

        private static int[] ReadChoices(ServerDataJson.Fields fields, string item)
        {
            if (!fields.Has(item))
            {
                return null;
            }

            var nodes = fields.Array(item);
            var choices = new int[nodes.Count];
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i] = fields.ToInt(fields.ElementPath(item, i), nodes[i]);
            }

            return choices;
        }

        private static string ItemOf(string paramName)
        {
            foreach (var item in ItemNames)
            {
                if (string.Equals(item, paramName, StringComparison.Ordinal))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
