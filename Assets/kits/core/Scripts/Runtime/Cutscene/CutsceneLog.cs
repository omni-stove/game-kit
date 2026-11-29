using System.Globalization;
using GameKit.Core;

namespace GameKit.Runtime
{
    public static class CutsceneLog
    {
        public const string Tag = "[Cutscene]";

        public static string Started(CutsceneSpec spec, string cameraName, float motionScale, bool stopsTime)
        {
            return Tag + " started id=" + spec.Id
                + " shots=" + spec.Shots.Count.ToString(CultureInfo.InvariantCulture)
                + " seconds=" + Number(spec.TotalSeconds)
                + " shot=" + spec.Shots[0].Id
                + " camera='" + cameraName + "'"
                + " motionScale=" + Number(motionScale)
                + " stopsTime=" + (stopsTime ? "true" : "false");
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

        private static string Number(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
