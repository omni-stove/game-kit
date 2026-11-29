using System.Globalization;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class GraphicsSettingsLog
    {
        public const string Tag = "[Graphics]";

        public static string Problem(string key, string problem)
        {
            return Tag + " graphics settings '" + key + "': " + problem + "; using the default or the nearest valid value";
        }

        public static string Applied(GraphicsSettings settings, GraphicsPlan plan, bool headless)
        {
            return Tag + " applied " + settings
                + " (headless=" + (headless ? "yes" : "no")
                + " qualityLevel=" + (plan.QualityLevel == GraphicsPlan.KeepQualityLevel ? "kept" : Format(plan.QualityLevel))
                + " vSyncCount=" + Format(plan.VSyncCount)
                + " targetFrameRate=" + Format(plan.TargetFrameRate)
                + " resolution=" + (plan.SetsResolution ? plan.Resolution.ToString() : "kept")
                + " renderScale=" + RenderScaleText(plan.RenderScale) + ")";
        }

        public static string RenderScaleUnsupported(int percent)
        {
            return Tag + " render scale " + Format(percent) + "% was not applied: the current quality level has no render pipeline that takes a render scale"
                + " (AppliedGraphicsSettings.RenderScaleTarget); keeping the quality level's own";
        }

        private static string RenderScaleText(int percent)
        {
            if (percent == GraphicsPlan.KeepRenderScale)
            {
                return "kept";
            }

            return percent == GraphicsSettings.TierRenderScale ? "tier" : Format(percent) + "%";
        }

        public static string QualityClamped(int saved, int used, int count)
        {
            return Tag + " quality level " + Format(saved) + " is not one of this project's " + Format(count)
                + " levels (Project Settings > Quality); using " + Format(used);
        }

        public static string SkippedOnDedicatedServer()
        {
            return Tag + " dedicated server: the saved graphics settings are not read or applied";
        }

        public static string ApplyFailed(string what, string message)
        {
            return Tag + " could not apply the " + what + ": " + message;
        }

        public static string SaveFailed(string key, string message)
        {
            return Tag + " could not save the graphics settings to '" + key + "': " + message;
        }

        private static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
