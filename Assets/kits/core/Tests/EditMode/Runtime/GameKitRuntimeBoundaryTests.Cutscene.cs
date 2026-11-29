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
            typeof(CutscenePlayer),
            typeof(CutsceneLog),
            typeof(CutsceneEndReason),
        };

        [Test]
        public void CutscenePlayerKeepsItsTagAndDefaults()
        {
            Assert.That(CutsceneLog.Tag, Is.EqualTo("[Cutscene]"));
            Assert.That(CutscenePlayer.LogTag, Is.EqualTo("[Cutscene]"));
            Assert.That(CutscenePlayer.DefaultTimeScale, Is.EqualTo(0.001f));
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CutscenePlayer)), Is.True);
            Assert.That(typeof(MonoBehaviour).IsAssignableFrom(typeof(CutsceneAnchor)), Is.True);
        }
    }
}
