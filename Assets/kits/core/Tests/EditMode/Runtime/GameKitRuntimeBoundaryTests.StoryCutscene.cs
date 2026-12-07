using System;
using System.Linq;
using System.Reflection;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] StoryCutsceneTypes =
        {
            typeof(StoryCutsceneDirector),
            typeof(StoryCutsceneLog),
        };

        [Test]
        public void TheStoryCutsceneDirectorKeepsItsTagAndDefaults()
        {
            Assert.That(StoryCutsceneLog.Tag, Is.EqualTo("[StoryCutscene]"));
            Assert.That(StoryCutsceneDirector.LogTag, Is.EqualTo("[StoryCutscene]"));
            Assert.That(StoryCutsceneDirector.ResumeReason, Is.EqualTo("resume"));
            Assert.That(StoryCutsceneDirector.EventSkipReason, Is.EqualTo("eventSkip"));
            Assert.That(StoryCutsceneDirector.TimeScaleLeaseSeconds, Is.EqualTo(60f));
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(StoryCutsceneDirector)), Is.True);
        }

        [Test]
        public void TheStoryCutsceneDirectorHoldsNoUiType()
        {
            var fields = typeof(StoryCutsceneDirector).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var namespaces = fields.Select(field => field.FieldType.Namespace ?? string.Empty).ToArray();

            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UI"));
            Assert.That(namespaces, Has.None.StartsWith("UnityEngine.UIElements"));
            Assert.That(namespaces, Has.None.StartsWith("TMPro"));
        }

        [Test]
        public void TheStoryCutsceneLogNamesTheScriptAndTheCommand()
        {
            Assert.That(
                StoryCutsceneLog.Bound("scene", StoryRunnerState.Line, 3, true, "story", false),
                Is.EqualTo("[StoryCutscene] bound script=scene state=Line index=3 locksInput=true timeScaleReason=story eventSkippable=false"));
            Assert.That(
                StoryCutsceneLog.Bound("scene", StoryRunnerState.NotStarted, 0, false, "", true),
                Is.EqualTo("[StoryCutscene] bound script=scene state=NotStarted index=0 locksInput=false timeScaleReason=none eventSkippable=true"));
            Assert.That(
                StoryCutsceneLog.Playing("scene", 2, "shot", "room", "wide", true, false),
                Is.EqualTo("[StoryCutscene] shot script=scene index=2 cutscene=room shot=wide read=true fastForward=false"));
            Assert.That(
                StoryCutsceneLog.Playing("scene", 0, "cutscene", "intro", null, false, true),
                Is.EqualTo("[StoryCutscene] cutscene script=scene index=0 cutscene=intro read=false fastForward=true"));
            Assert.That(
                StoryCutsceneLog.Placed("scene", 1, "intro", "second", StoryCutsceneDirector.ResumeReason),
                Is.EqualTo("[StoryCutscene] placed the camera at the end of shot=second cutscene=intro script=scene index=1 because=resume"));
            Assert.That(
                StoryCutsceneLog.EventSkipped("scene", 4, ""),
                Is.EqualTo("[StoryCutscene] skipping the event script=scene from=4 to=stop"));
            Assert.That(
                StoryCutsceneLog.EventSkipped("scene", 4, "after"),
                Is.EqualTo("[StoryCutscene] skipping the event script=scene from=4 to=after"));
            Assert.That(
                StoryCutsceneLog.EventSkipRefused(null, "notBound"),
                Is.EqualTo("[StoryCutscene] event skip refused script=none because=notBound"));
            Assert.That(
                StoryCutsceneLog.FastForwardedBySkip("scene", 0, MessageSkipMode.ReadOnly),
                Is.EqualTo("[StoryCutscene] fast-forwarded the camera of script=scene index=0 because skip=ReadOnly"));
        }
    }
}
