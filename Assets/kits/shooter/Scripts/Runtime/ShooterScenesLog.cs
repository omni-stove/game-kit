using System.Collections.Generic;

namespace Shooter.Runtime
{
    public static class ShooterScenesLog
    {
        public const string Tag = GameKit.Core.SceneTransitionLog.Tag;

        public static string NotInTable(string scenePath, IReadOnlyList<string> ids)
        {
            var known = ids == null || ids.Count == 0 ? "(none)" : string.Join(", ", ids);
            return $"{Tag} the active scene '{scenePath}' is not in the scene table (Resources/{KitTuning.SceneTransitionResourcePath}.json or GameContent); "
                + $"add it with an id to switch back to it. Known ids: {known}";
        }

        public static string UnknownId(string sceneId, IReadOnlyList<string> ids)
        {
            var known = ids == null || ids.Count == 0 ? "(none)" : string.Join(", ", ids);
            return $"{Tag} '{sceneId}' is not an id in the scene table (Resources/{KitTuning.SceneTransitionResourcePath}.json or GameContent). Known ids: {known}";
        }

        public static string NotInBuild(string sceneId, string scenePath)
        {
            return $"{Tag} {sceneId} ({scenePath}) is not in the build settings; build the scene and run Shooter/Register Build Scenes";
        }

        public static string Reloading(string sceneId)
        {
            return $"{Tag} reloading {sceneId}";
        }
    }
}
