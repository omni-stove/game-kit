using System;

namespace GameKit.Core
{
    public static class SceneTransitionLog
    {
        public const string Tag = "[Scene]";

        public static string Started(SceneTransition transition)
        {
            Require(transition);
            return Tag + " switching to " + transition.SceneId + " (" + transition.ScenePath + ")";
        }

        public static string Finished(SceneTransition transition)
        {
            Require(transition);
            return Tag + " switched to " + transition.SceneId + " (" + transition.ScenePath + ")";
        }

        public static string Failed(SceneTransition transition)
        {
            Require(transition);
            switch (transition.Failure)
            {
                case SceneTransitionFailure.UnknownScene:
                    return Tag + " cannot switch to " + transition.SceneId + ": the id is not in the scenes of the scene transition data";
                case SceneTransitionFailure.LoadRefused:
                    return Tag + " cannot switch to " + transition.SceneId + ": the scene " + transition.ScenePath
                        + " could not be loaded; check that it is in the build's scene list";
                default:
                    return Tag + " cannot switch to " + transition.SceneId + ": " + transition.Failure;
            }
        }

        private static void Require(SceneTransition transition)
        {
            if (transition == null)
            {
                throw new ArgumentNullException(nameof(transition));
            }
        }
    }
}
