namespace GameKit.Core
{
    public readonly struct HitStopResult
    {
        public HitStopResult(HitStopOutcome outcome, string strengthId, float scale, float seconds, TimeScaleRefusal refusal)
        {
            Outcome = outcome;
            StrengthId = strengthId;
            Scale = scale;
            Seconds = seconds;
            Refusal = refusal;
        }

        public HitStopOutcome Outcome { get; }

        public string StrengthId { get; }

        // KeptLonger と Refused でも、残した要求ではなく要求しようとした強さの値を持たせ、ログで JSON の値と見比べられるようにする。
        public float Scale { get; }

        public float Seconds { get; }

        public TimeScaleRefusal Refusal { get; }

        public bool IsRequested => Outcome == HitStopOutcome.Requested;

        public override string ToString()
        {
            return HitStop.Format(this);
        }
    }
}
