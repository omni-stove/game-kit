using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class ViewJsonTests
    {
        [Test]
        public void AnEmptyFileTakesTheDefaults()
        {
            var view = Parse("{}");

            Assert.That(view.StepsPerSecond, Is.EqualTo(ViewSpec.DefaultStepsPerSecond));
            Assert.That(view.MaxStepsPerFrame, Is.EqualTo(ViewSpec.DefaultMaxStepsPerFrame));
            Assert.That(view.CameraDistance, Is.EqualTo(ViewSpec.DefaultCameraDistance));
            Assert.That(view.CameraTiltDegrees, Is.EqualTo(ViewSpec.DefaultCameraTiltDegrees));
            Assert.That(view.GuideSpacing, Is.EqualTo(ViewSpec.DefaultGuideSpacing));
        }

        [Test]
        public void TheWrittenValuesAreRead()
        {
            var view = Parse(
                "{'stepsPerSecond':50,'maxStepsPerFrame':4,'cameraDistance':14,'cameraHeight':3,'cameraLookAhead':40,'cameraFollow':0.25," +
                "'cameraTiltDegrees':30,'cameraTiltSeconds':0.5,'guideSpacing':20,'guideDrop':5,'lockMarkMargin':1.5,'aimSize':2,'rollTurns':2}");

            Assert.That(view.StepsPerSecond, Is.EqualTo(50));
            Assert.That(view.MaxStepsPerFrame, Is.EqualTo(4));
            Assert.That(view.CameraDistance, Is.EqualTo(14f));
            Assert.That(view.CameraHeight, Is.EqualTo(3f));
            Assert.That(view.CameraLookAhead, Is.EqualTo(40f));
            Assert.That(view.CameraFollow, Is.EqualTo(0.25f));
            Assert.That(view.CameraTiltDegrees, Is.EqualTo(30f));
            Assert.That(view.CameraTiltSeconds, Is.EqualTo(0.5f));
            Assert.That(view.GuideSpacing, Is.EqualTo(20f));
            Assert.That(view.GuideDrop, Is.EqualTo(5f));
            Assert.That(view.LockMarkMargin, Is.EqualTo(1.5f));
            Assert.That(view.AimSize, Is.EqualTo(2f));
            Assert.That(view.RollTurns, Is.EqualTo(2f));
        }

        [Test]
        public void TheMarkAimAndRollDefaultsKeepTheOldLook()
        {
            var view = Parse("{}");

            Assert.That(view.LockMarkMargin, Is.EqualTo(1.3f));
            Assert.That(view.AimSize, Is.EqualTo(1.6f));
            Assert.That(view.RollTurns, Is.EqualTo(1f));
            Assert.That(Parse("{'rollTurns':0}").RollTurns, Is.EqualTo(0f), "a roll may leave the ship unturned");
        }

        [TestCase("{'stepsPerSecond':0}", "stepsPerSecond")]
        [TestCase("{'maxStepsPerFrame':0}", "maxStepsPerFrame")]
        [TestCase("{'cameraDistance':0}", "cameraDistance")]
        [TestCase("{'cameraHeight':-1}", "cameraHeight")]
        [TestCase("{'cameraLookAhead':0}", "cameraLookAhead")]
        [TestCase("{'cameraFollow':1.5}", "cameraFollow")]
        [TestCase("{'cameraTiltDegrees':120}", "cameraTiltDegrees")]
        [TestCase("{'cameraTiltSeconds':-0.1}", "cameraTiltSeconds")]
        [TestCase("{'guideSpacing':0}", "guideSpacing")]
        [TestCase("{'guideDrop':-1}", "guideDrop")]
        [TestCase("{'mouseAimSensitivity':-0.1}", "mouseAimSensitivity")]
        [TestCase("{'lockMarkMargin':0}", "lockMarkMargin")]
        [TestCase("{'aimSize':0}", "aimSize")]
        [TestCase("{'rollTurns':-1}", "rollTurns")]
        [TestCase("{'cameraFov':60}", "cameraFov")]
        public void AWrongItemIsRefusedWithItsPath(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => Parse(json));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo("view.json"));
        }

        [Test]
        public void AMissingFileFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var view = ViewJson.Read(new ContentSource(null, "Resources/RailShooter/view.json"), problems);

            Assert.That(view, Is.SameAs(ViewSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[RailShooter] no 'Resources/RailShooter/view.json' was found; using the built-in defaults"));
        }

        [Test]
        public void AFileThatCannotBeReadFallsBackToTheDefaultsAndSaysSo()
        {
            var problems = new List<string>();

            var view = ViewJson.Read(new ContentSource("{ not json", "view.json"), problems);

            Assert.That(view, Is.SameAs(ViewSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
        }

        [Test]
        public void TheShippedViewMatchesTheDefaults()
        {
            var problems = new List<string>();

            var view = ViewJson.Read(new ContentSource(TestFiles.Read("view.json"), "view.json"), problems);
            var want = ViewSpec.Default;

            Assert.That(problems, Is.Empty);
            Assert.That(view, Is.Not.SameAs(want), "the file was read, not replaced by the defaults");
            Assert.That(view.StepsPerSecond, Is.EqualTo(want.StepsPerSecond));
            Assert.That(view.MaxStepsPerFrame, Is.EqualTo(want.MaxStepsPerFrame));
            Assert.That(view.CameraDistance, Is.EqualTo(want.CameraDistance));
            Assert.That(view.CameraHeight, Is.EqualTo(want.CameraHeight));
            Assert.That(view.CameraLookAhead, Is.EqualTo(want.CameraLookAhead));
            Assert.That(view.CameraFollow, Is.EqualTo(want.CameraFollow));
            Assert.That(view.CameraTiltDegrees, Is.EqualTo(want.CameraTiltDegrees));
            Assert.That(view.CameraTiltSeconds, Is.EqualTo(want.CameraTiltSeconds));
            Assert.That(view.GuideSpacing, Is.EqualTo(want.GuideSpacing));
            Assert.That(view.GuideDrop, Is.EqualTo(want.GuideDrop));
            Assert.That(view.MouseAimSensitivity, Is.EqualTo(want.MouseAimSensitivity).Within(1e-6f));
            Assert.That(view.LockMarkMargin, Is.EqualTo(want.LockMarkMargin));
            Assert.That(view.AimSize, Is.EqualTo(want.AimSize));
            Assert.That(view.RollTurns, Is.EqualTo(want.RollTurns));
        }

        [Test]
        public void TheMouseAimSensitivityIsReadAndMayBeZero()
        {
            Assert.That(Parse("{}").MouseAimSensitivity, Is.EqualTo(ViewSpec.DefaultMouseAimSensitivity));
            Assert.That(Parse("{'mouseAimSensitivity':0.05}").MouseAimSensitivity, Is.EqualTo(0.05f));
            Assert.That(Parse("{'mouseAimSensitivity':0}").MouseAimSensitivity, Is.EqualTo(0f));
        }

        [Test]
        public void TheDefaultMouseAimSensitivityKeepsTheOldFeel()
        {
            Assert.That(ViewSpec.DefaultMouseAimSensitivity, Is.EqualTo(1f / 60f));
        }

        private static ViewSpec Parse(string json)
        {
            return ViewJson.Parse(json.Replace('\'', '"'), "view.json");
        }
    }
}
