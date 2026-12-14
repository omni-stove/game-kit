using System;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] CutsceneTypes =
        {
            typeof(CutsceneAnchor),
            typeof(CutsceneAnchorSet),
            typeof(CutsceneActor),
            typeof(CutsceneActorSet),
            typeof(SavedCameraPose),
            typeof(CutscenePlayer),
            typeof(CutsceneLog),
            typeof(CutsceneEndReason),
            typeof(CutscenePlayOptions),
        };

        [Test]
        public void CutscenePlayerKeepsItsTagAndDefaults()
        {
            Assert.That(CutsceneLog.Tag, Is.EqualTo("[Cutscene]"));
            Assert.That(CutscenePlayer.LogTag, Is.EqualTo("[Cutscene]"));
            Assert.That(CutscenePlayer.DefaultTimeScale, Is.EqualTo(0.001f));
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CutscenePlayer)), Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CutsceneAnchor)), Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CutsceneActor)), Is.True);
        }

        [Test]
        public void CutscenePlayOptionsDefaultToTheWholeCutsceneWithoutHolding()
        {
            var options = CutscenePlayOptions.Default;

            Assert.That(options.FromShotId, Is.Null);
            Assert.That(options.ToShotId, Is.Null);
            Assert.That(options.BlendFromCamera, Is.False);
            Assert.That(options.Hold, Is.False);
            Assert.That(
                Enum.GetNames(typeof(CutsceneEndReason)),
                Is.EqualTo(new[] { "Completed", "Skipped", "FastForwarded" }));
        }
    }
}
