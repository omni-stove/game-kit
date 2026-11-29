namespace GameKit.Runtime.Timeline
{
    public static class CameraShotTimelineLog
    {
        // CutscenePlayer と同じ札にし、カットの書き間違いを JSON 版と同じ語で絞り込めるようにする。
        public const string Tag = CutsceneLog.Tag;

        public static string MissingAnchor(string anchorId, string ownerName)
        {
            return Tag + " no CutsceneAnchor with id '" + anchorId + "' for the timeline on '" + ownerName + "'; the clip is left out of the blend";
        }

        public static string ClipRefused(string clipName, string reason)
        {
            return Tag + " the camera shot clip '" + clipName + "' is left out of the blend: " + reason;
        }
    }
}
