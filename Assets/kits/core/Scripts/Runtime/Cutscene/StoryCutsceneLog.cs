using System.Globalization;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class StoryCutsceneLog
    {
        public const string Tag = "[StoryCutscene]";

        public static string Bound(string scriptId, StoryRunnerState state, int index, bool locksInput, string timeScaleReason, bool eventSkippable)
        {
            return Tag + " bound script=" + scriptId
                + " state=" + state
                + " index=" + Number(index)
                + " locksInput=" + Bool(locksInput)
                + " timeScaleReason=" + (timeScaleReason.Length == 0 ? "none" : timeScaleReason)
                + " eventSkippable=" + Bool(eventSkippable);
        }

        public static string Unbound(string scriptId)
        {
            return Tag + " unbound script=" + scriptId;
        }

        public static string Playing(string scriptId, int index, string type, string cutsceneId, string shotId, bool wasRead, bool fastForward)
        {
            return Tag + " " + type + " script=" + scriptId
                + " index=" + Number(index)
                + " cutscene=" + cutsceneId
                + (shotId == null ? string.Empty : " shot=" + shotId)
                + " read=" + Bool(wasRead)
                + " fastForward=" + Bool(fastForward);
        }

        public static string SkipStoppedAtUnread(string scriptId, int index, string cutsceneId)
        {
            return Tag + " read-only skipping stopped at the unread cutscene=" + cutsceneId + " script=" + scriptId + " index=" + Number(index);
        }

        public static string FastForwardedBySkip(string scriptId, int index, MessageSkipMode skip)
        {
            return Tag + " fast-forwarded the camera of script=" + scriptId + " index=" + Number(index) + " because skip=" + skip;
        }

        public static string Placed(string scriptId, int index, string cutsceneId, string shotId, string because)
        {
            return Tag + " placed the camera at the end of shot=" + shotId + " cutscene=" + cutsceneId
                + " script=" + scriptId + " index=" + Number(index) + " because=" + because;
        }

        public static string UnknownCutscene(string scriptId, int index, string cutsceneId)
        {
            return Tag + " script=" + scriptId + " index=" + Number(index) + " plays the cutscene '" + cutsceneId
                + "' the catalog does not have; going on without moving the camera";
        }

        public static string UnknownShot(string scriptId, int index, string cutsceneId, string shotId)
        {
            return Tag + " script=" + scriptId + " index=" + Number(index) + " moves to the shot '" + shotId + "' the cutscene '" + cutsceneId
                + "' in the catalog does not have; going on without moving the camera";
        }

        public static string PlayRefused(string scriptId, int index, string cutsceneId)
        {
            return Tag + " the cutscene player refused cutscene=" + cutsceneId + " script=" + scriptId + " index=" + Number(index)
                + "; going on without moving the camera";
        }

        public static string EventSkipped(string scriptId, int fromIndex, string skipTo)
        {
            return Tag + " skipping the event script=" + scriptId + " from=" + Number(fromIndex) + " to=" + (skipTo.Length == 0 ? "stop" : skipTo);
        }

        public static string EventSkipStopped(string scriptId, StoryRunnerState state, int index)
        {
            return Tag + " event skip stopped script=" + scriptId + " state=" + state + " index=" + Number(index);
        }

        public static string EventSkipRefused(string scriptId, string because)
        {
            return Tag + " event skip refused script=" + (scriptId ?? "none") + " because=" + because;
        }

        public static string Finished(string scriptId)
        {
            return Tag + " script=" + scriptId + " finished; giving back the camera, the time and the input";
        }

        public static string Disabled(string scriptId)
        {
            return Tag + " the director was disabled while script=" + scriptId + " was bound; unbinding it";
        }

        public static string TimeScaleRefused(string reason, TimeScaleRefusal refusal)
        {
            return Tag + " time keeps running for reason=" + reason + " because=" + TimeScaleArbitration.RefusalName(refusal);
        }

        public static string TimeScaleLost(string reason)
        {
            return Tag + " the time scale request reason=" + reason + " was cancelled by someone else; time keeps running";
        }

        public static string NoSkipEventAction()
        {
            return Tag + " no event skip input; only SkipEvent() can skip an event";
        }

        public static string BadTuning(string message)
        {
            return Tag + " " + message + "; using the built-in defaults";
        }

        private static string Bool(bool value)
        {
            return value ? "true" : "false";
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
