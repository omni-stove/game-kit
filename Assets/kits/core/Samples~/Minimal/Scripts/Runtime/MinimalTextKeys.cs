using System.Collections.Generic;

namespace GameKit.Samples.Minimal
{
    public static class MinimalTextKeys
    {
        public const string Health = "minimal.hud.health";
        public const string Targets = "minimal.hud.targets";
        public const string Time = "minimal.hud.time";
        public const string Item = "minimal.hud.item";
        public const string Record = "minimal.hud.record";
        public const string Best = "minimal.hud.best";
        public const string BestNone = "minimal.hud.best.none";
        public const string Controls = "minimal.hint.controls";
        public const string Language = "minimal.hint.language";
        public const string Rebind = "minimal.hint.rebind";
        public const string RebindWaiting = "minimal.rebind.waiting";
        public const string Restart = "minimal.hint.restart";
        public const string Won = "minimal.result.won";
        public const string TimeUp = "minimal.result.timeUp";
        public const string Died = "minimal.result.died";
        public const string Broken = "minimal.notice.broken";
        public const string Fell = "minimal.notice.fell";
        public const string LoadFailed = "minimal.error.load";
        public const string Attack = "minimal.hud.attack";
        public const string Mute = "minimal.hint.mute";
        public const string MuteOn = "minimal.mute.on";
        public const string MuteOff = "minimal.mute.off";
        public const string Spared = "minimal.notice.spared";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Health,
            Targets,
            Time,
            Item,
            Record,
            Best,
            BestNone,
            Controls,
            Language,
            Rebind,
            RebindWaiting,
            Restart,
            Won,
            TimeUp,
            Died,
            Broken,
            Fell,
            LoadFailed,
            Attack,
            Mute,
            MuteOn,
            MuteOff,
            Spared,
        };

        public static string OutcomeKey(MinimalOutcome outcome)
        {
            switch (outcome)
            {
                case MinimalOutcome.Won:
                    return Won;
                case MinimalOutcome.TimeUp:
                    return TimeUp;
                case MinimalOutcome.Died:
                    return Died;
                default:
                    return null;
            }
        }
    }
}
