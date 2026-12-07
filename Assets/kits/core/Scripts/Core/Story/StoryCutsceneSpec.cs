namespace GameKit.Core
{
    // ストーリーの中でカットを流している間の扱い。カットごとの CutsceneSpec とは別に、スクリプト全体で一つ決める。
    public sealed class StoryCutsceneSpec
    {
        public const bool DefaultLocksInput = true;

        public const string DefaultTimeScaleReason = "story";

        public const bool DefaultEventSkippable = true;

        public static StoryCutsceneSpec Default { get; } = new StoryCutsceneSpec();

        public StoryCutsceneSpec(
            bool locksInput = DefaultLocksInput,
            string timeScaleReason = DefaultTimeScaleReason,
            bool eventSkippable = DefaultEventSkippable)
        {
            LocksInput = locksInput;
            TimeScaleReason = SpecGuard.ReferenceId(timeScaleReason);
            EventSkippable = eventSkippable;
        }

        public bool LocksInput { get; }

        // TimeScaleArbitration に渡す理由。空なら時間を止めない。
        public string TimeScaleReason { get; }

        public bool StopsTime => TimeScaleReason.Length > 0;

        // StoryScriptRunner.SkipEvent でシーンを丸ごと飛ばさせるか。
        public bool EventSkippable { get; }
    }
}
