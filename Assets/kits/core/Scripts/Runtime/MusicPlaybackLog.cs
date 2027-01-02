using System.Globalization;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public static class MusicPlaybackLog
    {
        public const string Tag = "[Music]";

        public static string CueChanged(MusicCue from, MusicCue to, AudioClip clip)
        {
            return Tag + " " + from + " -> " + to + ": " + (clip != null ? "playing '" + clip.name + "'" : "no clip in the music catalog; silent");
        }

        public static string AreaChanged(string from, string to, AudioClip clip)
        {
            return Tag + " area '" + from + "' -> '" + to + "': " + (clip != null ? "the music is '" + clip.name + "'" : "silent");
        }

        public static string ZoneWithoutId(string zoneName)
        {
            return Tag + " the music area zone '" + zoneName + "' has no area id; it is ignored";
        }

        public static string ZoneWithoutShape(string zoneName)
        {
            return Tag + " the music area zone '" + zoneName + "' has no box, sphere, capsule or convex mesh collider; nobody can be inside it";
        }

        public static string SwitchScheduled(AudioClip clip, double waitSeconds)
        {
            return Tag + " '" + clip.name + "' starts at the next seam in " + waitSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " s";
        }

        public static string MixScheduled(AudioClip clip, double waitSeconds, MusicMixPlan plan)
        {
            return Tag + " '" + clip.name + "' is mixed in from the next seam in " + waitSeconds.ToString("0.00", CultureInfo.InvariantCulture)
                + " s, for " + plan.Seconds.ToString("0.00", CultureInfo.InvariantCulture)
                + " s at x" + plan.Rate.ToString("0.000", CultureInfo.InvariantCulture) + " speed";
        }

        public static string InvalidTiming(AudioClip clip, string problem)
        {
            return Tag + " the timing of '" + clip.name + "' cannot be used: " + problem + "; fading instead";
        }

        public static string NoCatalog()
        {
            return Tag + " no music catalog in the game content or at Resources/" + MusicCatalog.ResourcePath + "; no music plays";
        }

        public static string UsingCatalog(MusicCatalog catalog)
        {
            return Tag + " using the music catalog '" + catalog.name + "'";
        }

        public static string CatalogSourceThrew(string message)
        {
            return Tag + " reading the music catalog threw: " + message + "; no music plays";
        }

        public static string DuckTuningRejected(string detail)
        {
            return Tag + " the music duck JSON cannot be used: " + detail + "; ducking with the built-in defaults";
        }
    }
}
