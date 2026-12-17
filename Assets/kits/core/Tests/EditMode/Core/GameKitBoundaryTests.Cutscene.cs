using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea CutsceneArea = new KitArea(
            "GameKit.Core",
            new[]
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
            },
            new[]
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
                typeof(CameraBlend),
                typeof(CameraPose),
                typeof(CameraShotPose),
            });

        [Test]
        public void CutsceneSpecKeepsTheKitDefaults()
        {
            Assert.That(CutsceneSpec.DefaultSkippable, Is.True);
            Assert.That(CutsceneSpec.DefaultUnskippableSeconds, Is.EqualTo(1f));
            Assert.That(CutsceneSpec.DefaultLocksInput, Is.True);
            Assert.That(CutsceneSpec.DefaultTimeScaleReason, Is.EqualTo("cutscene"));
            Assert.That(CameraShot.DefaultFov, Is.EqualTo(60f));
            Assert.That(CameraShot.DefaultShakeTrauma, Is.EqualTo(0f));
            Assert.That(CameraShotMotion.DefaultAmount, Is.EqualTo(0f));
            Assert.That(CameraBlend.DefaultSeconds, Is.EqualTo(0.5f));
            Assert.That(CutsceneCatalog.Empty.Cutscenes, Is.Empty);
            Assert.That(CutsceneActorMotion.DefaultFadeSeconds, Is.EqualTo(0.2f));
            Assert.That(CutsceneActorMotion.DefaultLayer, Is.EqualTo(0));
            Assert.That(CutsceneCatalogJson.ResourcePath, Is.EqualTo("Tuning/cutscenes"));
        }
    }
}
