using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class CutsceneAnchorSetTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var created in _created)
            {
                if (created != null)
                {
                    Object.DestroyImmediate(created);
                }
            }

            _created.Clear();
        }

        [Test]
        public void ACollectedAnchorIsLookedUpByItsIdUntilItIsHiddenOrTheSetIsCleared()
        {
            var anchor = Anchor("set.a", new Vector3(1f, 2f, 3f));
            var set = new CutsceneAnchorSet();
            Assert.That(set.TryGetPose("set.a", out _), Is.False, "nothing is looked up before collecting");

            set.Collect();

            Assert.That(set.IsCollected, Is.True);
            Assert.That(set.LookUp("set.a", out var pose), Is.True);
            Assert.That(System.Numerics.Vector3.Distance(pose.Position, new System.Numerics.Vector3(1f, 2f, 3f)), Is.LessThan(1e-4f));
            Assert.That(set.TryGetPose("set.unknown", out _), Is.False);
            Assert.That(set.TryGetPose(null, out _), Is.False);

            anchor.gameObject.SetActive(false);
            Assert.That(set.TryGetPose("set.a", out _), Is.False, "a hidden anchor is not looked up");
            anchor.gameObject.SetActive(true);

            set.Clear();
            Assert.That(set.IsCollected, Is.False);
            Assert.That(set.TryGetPose("set.a", out _), Is.False);
        }

        [Test]
        public void ADuplicateIdIsReportedOnceUntilTheReportsAreForgotten()
        {
            Anchor("set.twice", Vector3.zero);
            Anchor("set.twice", Vector3.one);
            var set = new CutsceneAnchorSet();
            var duplicate = new Regex(Regex.Escape("[Cutscene] two CutsceneAnchors share the id 'set.twice'"));

            LogAssert.Expect(LogType.Warning, duplicate);
            set.Collect();
            set.Collect();
            LogAssert.NoUnexpectedReceived();

            set.ForgetReported();
            LogAssert.Expect(LogType.Warning, duplicate);
            set.Collect();
        }

        [Test]
        public void MissingIdsAreReportedOnceEach()
        {
            var set = new CutsceneAnchorSet();
            var reported = new List<string>();

            set.ReportMissing(new[] { "x" }, reported.Add);
            set.ReportMissing(new[] { "x", "y" }, reported.Add);
            set.ReportMissing(new[] { "x", "y" }, reported.Add);
            Assert.That(reported, Is.EqualTo(new[] { "x", "y" }));

            set.ForgetReported();
            set.ReportMissing(new[] { "x" }, reported.Add);
            Assert.That(reported, Is.EqualTo(new[] { "x", "y", "x" }));

            Assert.Throws<ArgumentNullException>(() => set.ReportMissing(null, reported.Add));
            Assert.Throws<ArgumentNullException>(() => set.ReportMissing(new string[0], null));
        }

        private CutsceneAnchor Anchor(string anchorId, Vector3 position)
        {
            var target = new GameObject("anchor " + anchorId);
            _created.Add(target);
            target.transform.position = position;
            return CutsceneAnchor.Mark(target, anchorId);
        }
    }
}
