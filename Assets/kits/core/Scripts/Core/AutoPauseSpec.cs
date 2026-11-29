using System;

namespace GameKit.Core
{
    public sealed class AutoPauseSpec
    {
        public const bool DefaultOnFocusLost = true;
        public const bool DefaultOnAppSuspended = true;
        public const bool DefaultOnControllerLost = true;

        public static AutoPauseSpec Default { get; } = new AutoPauseSpec();

        public AutoPauseSpec(
            bool onFocusLost = DefaultOnFocusLost,
            bool onAppSuspended = DefaultOnAppSuspended,
            bool onControllerLost = DefaultOnControllerLost)
        {
            OnFocusLost = onFocusLost;
            OnAppSuspended = onAppSuspended;
            OnControllerLost = onControllerLost;
        }

        public bool OnFocusLost { get; }

        public bool OnAppSuspended { get; }

        public bool OnControllerLost { get; }

        public bool Pauses(AutoPauseCause cause)
        {
            switch (cause)
            {
                case AutoPauseCause.FocusLost:
                    return OnFocusLost;
                case AutoPauseCause.AppSuspended:
                    return OnAppSuspended;
                case AutoPauseCause.ControllerLost:
                    return OnControllerLost;
                default:
                    throw new ArgumentOutOfRangeException(nameof(cause), cause, "unknown auto pause cause");
            }
        }
    }
}
