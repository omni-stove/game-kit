namespace GameKit.Core
{
    public readonly struct AutosaveDecision
    {
        public AutosaveDecision(AutosaveVerdict verdict, string heldBy, float sinceSaveSeconds, bool requested, bool changed)
        {
            Verdict = verdict;
            HeldBy = heldBy ?? string.Empty;
            SinceSaveSeconds = sinceSaveSeconds;
            Requested = requested;
            Changed = changed;
        }

        public AutosaveVerdict Verdict { get; }

        public string HeldBy { get; }

        public float SinceSaveSeconds { get; }

        public bool Requested { get; }

        // 毎フレーム判断させるので、ログは前の判断から変わったときだけ出せるようにする。
        public bool Changed { get; }

        public bool ShouldSave => Verdict == AutosaveVerdict.Save;
    }
}
