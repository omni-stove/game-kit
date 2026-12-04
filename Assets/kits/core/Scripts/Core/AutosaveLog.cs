using System;
using System.Globalization;

namespace GameKit.Core
{
    public static class AutosaveLog
    {
        public const string Tag = "[Save]";

        public static string Rule(AutosaveSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} autosave rule interval={1} minGap={2:0.##}s holds={3}",
                Tag,
                spec.SavesOnInterval ? spec.IntervalSeconds.ToString("0.##", CultureInfo.InvariantCulture) + "s" : "off",
                spec.MinGapSeconds,
                spec.BlockingReasons.Count == 0 ? "-" : string.Join(",", spec.BlockingReasons));
        }

        public static string Decision(AutosaveDecision decision, AutosaveSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var requested = decision.Requested ? "yes" : "no";
            switch (decision.Verdict)
            {
                case AutosaveVerdict.Save:
                    return string.Format(
                        CultureInfo.InvariantCulture, "{0} autosave save since={1:0.##}s requested={2}", Tag, decision.SinceSaveSeconds, requested);
                case AutosaveVerdict.Held:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} autosave held by={1} since={2:0.##}s requested={3}",
                        Tag, decision.HeldBy, decision.SinceSaveSeconds, requested);
                case AutosaveVerdict.TooSoon:
                    return string.Format(
                        CultureInfo.InvariantCulture,
                        "{0} autosave too soon since={1:0.##}s minGap={2:0.##}s requested={3}",
                        Tag, decision.SinceSaveSeconds, spec.MinGapSeconds, requested);
                case AutosaveVerdict.NotDue:
                    return string.Format(CultureInfo.InvariantCulture, "{0} autosave not due since={1:0.##}s", Tag, decision.SinceSaveSeconds);
                default:
                    throw new ArgumentOutOfRangeException(nameof(decision), decision.Verdict, "unknown autosave verdict");
            }
        }
    }
}
