using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] CutsceneTypes =
        {
            typeof(CutsceneSpec),
            typeof(CutsceneJson),
            typeof(CutsceneCatalog),
            typeof(CutsceneCatalogJson),
            typeof(CutscenePlayback),
            typeof(CutsceneSubtitle),
            typeof(CutsceneActorMove),
            typeof(CutsceneActorMotion),
            typeof(CutsceneActorPoses),
            typeof(ICutsceneActors),
            typeof(CutsceneAnchorPose),
            typeof(CutsceneAnchorLookup),
            typeof(CameraShot),
            typeof(CameraShotMotion),
            typeof(CameraShotMotionKind),
            typeof(CameraBlend),
            typeof(CameraBlendKind),
            typeof(CameraPose),
            typeof(CameraShotPose),
        };
    }
}
