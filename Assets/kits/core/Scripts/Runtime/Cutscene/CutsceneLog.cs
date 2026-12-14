using System.Globalization;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class CutsceneLog
    {
        public const string Tag = "[Cutscene]";

        public static string Started(CutsceneSpec spec, string cameraName, float motionScale, bool stopsTime)
        {
            return Started(spec, 0, spec.Shots.Count - 1, spec.TotalSeconds, cameraName, motionScale, stopsTime, false, false);
        }

        // 全部のショットを流して戻すときの行を前と同じにしておくため、範囲・ブレンド・保持はそうでないときだけ書き足す。
        public static string Started(CutscenePlayback playback, string cameraName, bool stopsTime, bool blendsFromCamera, bool holds)
        {
            return Started(
                playback.Spec,
                playback.FirstShotIndex,
                playback.LastShotIndex,
                playback.DurationSeconds,
                cameraName,
                playback.MotionScale,
                stopsTime,
                blendsFromCamera,
                holds);
        }

        public static string Holding(CutsceneSpec spec, string shotId, string cameraName)
        {
            return Tag + " holding camera='" + cameraName + "' at the end of shot=" + shotId + " id=" + spec.Id;
        }

        public static string Released(string cameraName)
        {
            return Tag + " released camera='" + cameraName + "' to its pose before the hold";
        }

        public static string ReleaseRefused(CutsceneSpec playing)
        {
            return Tag + " release refused because id=" + playing.Id + " is still playing";
        }

        public static string HeldCameraLost()
        {
            return Tag + " the held camera was destroyed; there is no pose to put back";
        }

        public static string HoldFailed(CutsceneSpec spec, string shotId)
        {
            return Tag + " could not hold at the end of shot=" + shotId + " id=" + spec.Id + "; the camera stays where it is";
        }

        public static string ShotChanged(CutsceneSpec spec, string fromShotId, string toShotId, float elapsedSeconds)
        {
            return Tag + " shot id=" + spec.Id + " " + fromShotId + " -> " + toShotId + " at=" + Number(elapsedSeconds);
        }

        public static string Finished(CutsceneSpec spec, CutsceneEndReason reason, float elapsedSeconds)
        {
            return Tag + " finished id=" + spec.Id + " reason=" + reason + " at=" + Number(elapsedSeconds);
        }

        public static string SkipRefused(CutsceneSpec spec, float elapsedSeconds)
        {
            var because = spec.Skippable ? "unskippableSeconds=" + Number(spec.UnskippableSeconds) : "notSkippable";
            return Tag + " skip refused id=" + spec.Id + " at=" + Number(elapsedSeconds) + " because=" + because;
        }

        public static string NoCamera(CutsceneSpec spec)
        {
            return Tag + " no camera to play id=" + spec.Id + "; set the camera reference or tag a camera MainCamera";
        }

        public static string AlreadyPlaying(CutsceneSpec playing, CutsceneSpec requested)
        {
            return Tag + " refused id=" + requested.Id + " because id=" + playing.Id + " is still playing";
        }

        public static string PlayerInactive(CutsceneSpec requested)
        {
            return Tag + " refused id=" + requested.Id + " because the player is disabled or inactive";
        }

        public static string MissingAnchor(CutsceneSpec spec, string anchorId)
        {
            return Tag + " no CutsceneAnchor with id '" + anchorId + "' for id=" + spec.Id + "; the camera holds its last pose";
        }

        public static string MissingActor(CutsceneSpec spec, string actorId)
        {
            return Tag + " no CutsceneActor with id '" + actorId + "' for id=" + spec.Id + "; it is not moved";
        }

        public static string DuplicateActor(string actorId, string usedName, string ignoredName)
        {
            return Tag + " two CutsceneActors share the id '" + actorId + "'; moving '" + usedName + "' and ignoring '" + ignoredName + "'";
        }

        public static string MotionRefused(string actorId, string state, int layer, bool hasAnimator)
        {
            return Tag + " the CutsceneActor '" + actorId + "' "
                + (hasAnimator ? "has no state '" + state + "' on layer " + layer.ToString(CultureInfo.InvariantCulture) : "has no Animator with a controller")
                + "; the motion '" + state + "' is not played";
        }

        public static string ActorsPlaced(CutsceneSpec spec, string shotId, int count)
        {
            return Tag + " placed " + count.ToString(CultureInfo.InvariantCulture) + " actor(s) at the end of " + (shotId == null ? "the cutscene" : "shot=" + shotId) + " id=" + spec.Id;
        }

        public static string DuplicateAnchor(string anchorId, string usedName, string ignoredName)
        {
            return Tag + " two CutsceneAnchors share the id '" + anchorId + "'; using '" + usedName + "' and ignoring '" + ignoredName + "'";
        }

        public static string TimeScaleRefused(CutsceneSpec spec, TimeScaleRefusal refusal)
        {
            return Tag + " time keeps running for id=" + spec.Id + " because=" + TimeScaleArbitration.RefusalName(refusal);
        }

        public static string CameraLost(CutsceneSpec spec)
        {
            return Tag + " the camera of id=" + spec.Id + " was destroyed; the cutscene runs on without moving a camera";
        }

        public static string NoSkipAction(CutsceneSpec spec)
        {
            return Tag + " no skip input for id=" + spec.Id + "; only Skip() can skip it";
        }

        public static string Disabled(CutsceneSpec spec)
        {
            return Tag + " the player was disabled while id=" + spec.Id + " was playing; ending it as skipped";
        }

        private static string Started(
            CutsceneSpec spec,
            int firstShotIndex,
            int lastShotIndex,
            float seconds,
            string cameraName,
            float motionScale,
            bool stopsTime,
            bool blendsFromCamera,
            bool holds)
        {
            var text = Tag + " started id=" + spec.Id
                + " shots=" + (lastShotIndex - firstShotIndex + 1).ToString(CultureInfo.InvariantCulture)
                + " seconds=" + Number(seconds)
                + " shot=" + spec.Shots[firstShotIndex].Id
                + " camera='" + cameraName + "'"
                + " motionScale=" + Number(motionScale)
                + " stopsTime=" + (stopsTime ? "true" : "false");
            if (firstShotIndex != 0 || lastShotIndex != spec.Shots.Count - 1)
            {
                text += " range=" + spec.Shots[firstShotIndex].Id + ".." + spec.Shots[lastShotIndex].Id;
            }

            if (blendsFromCamera)
            {
                text += " blendFromCamera=true";
            }

            if (holds)
            {
                text += " hold=true";
            }

            return text;
        }

        private static string Number(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
