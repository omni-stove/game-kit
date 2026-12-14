namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea RhythmArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(TempoChange),
                typeof(TempoMap),
                typeof(ChartNote),
                typeof(Chart),
                typeof(ChartJson),
                typeof(JudgeTier),
                typeof(JudgeWindows),
                typeof(JudgeResult),
                typeof(JudgeWindowsJson),
                typeof(LatencyCalibration),
                typeof(LatencyCalibrationSpec),
                typeof(LatencyCalibrationJson),
                typeof(LatencyCalibrationResult),
                typeof(LatencyCalibrationStatus),
                typeof(RhythmLog),
            },
            new[]
            {
                typeof(TempoMap),
                typeof(JudgeWindows),
                typeof(LatencyCalibration),
                typeof(RhythmLog),
            });
    }
}
