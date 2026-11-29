using System;
using System.Globalization;

namespace GameKit.Core
{
    // TimeScaleArbitration は同じ理由の要求を上書きするので、続けて当たると短い方で切れてしまう。
    // ここで残りの長さを比べ、長い方を残す。
    public sealed class HitStop
    {
        public const string LogTag = "[HitStop]";

        private readonly TimeScaleArbitration _arbitration;

        public HitStop(HitStopSpec spec, TimeScaleArbitration arbitration)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _arbitration = arbitration ?? throw new ArgumentNullException(nameof(arbitration));
        }

        public HitStopSpec Spec { get; }

        public HitStopResult Hit(string strengthId, SlowMotion rule, bool networkSession)
        {
            var strength = Spec.Find(strengthId);
            if (strength == null)
            {
                return new HitStopResult(HitStopOutcome.UnknownStrength, strengthId, 0f, 0f, TimeScaleRefusal.None);
            }

            var refusal = TimeScaleArbitration.Check(rule, networkSession);
            if (refusal != TimeScaleRefusal.None)
            {
                return new HitStopResult(HitStopOutcome.Refused, strength.Id, strength.Scale, strength.Seconds, refusal);
            }

            // 残りが同じなら、要求し直しても長さは変わらず速さだけが入れ替わるので、前のものを残す。
            if (RemainingSeconds() >= strength.Seconds)
            {
                return new HitStopResult(HitStopOutcome.KeptLonger, strength.Id, strength.Scale, strength.Seconds, TimeScaleRefusal.None);
            }

            _arbitration.Request(Spec.Reason, strength.Scale, strength.Seconds);
            return new HitStopResult(HitStopOutcome.Requested, strength.Id, strength.Scale, strength.Seconds, TimeScaleRefusal.None);
        }

        public float RemainingSeconds()
        {
            foreach (var request in _arbitration.Requests)
            {
                if (string.Equals(request.Reason, Spec.Reason, StringComparison.Ordinal))
                {
                    return request.RemainingSeconds;
                }
            }

            return 0f;
        }

        public static string Format(HitStopResult result)
        {
            var head = $"{LogTag} {OutcomeName(result.Outcome)} strength={result.StrengthId}";
            switch (result.Outcome)
            {
                case HitStopOutcome.UnknownStrength:
                    return head;
                case HitStopOutcome.Refused:
                    return $"{head} because={TimeScaleArbitration.RefusalName(result.Refusal)}";
                default:
                    return $"{head} scale={Number(result.Scale)} seconds={Number(result.Seconds)}";
            }
        }

        public static string OutcomeName(HitStopOutcome outcome)
        {
            switch (outcome)
            {
                case HitStopOutcome.Requested: return "requested";
                case HitStopOutcome.KeptLonger: return "keptLonger";
                case HitStopOutcome.Refused: return "refused";
                case HitStopOutcome.UnknownStrength: return "unknownStrength";
                default: return outcome.ToString();
            }
        }

        private static string Number(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }
    }
}
