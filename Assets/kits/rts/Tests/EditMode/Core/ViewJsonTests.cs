using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class ViewJsonTests
    {
        private const string _source = "Rts/view";

        private static readonly float[] _twelve = { 12f };

        [Test]
        public void TheShippedViewMatchesTheDefault()
        {
            var view = ViewJson.Parse(Shipped(), "view.json");
            var expected = ViewSpec.Default;

            Assert.That(
                (view.PanSpeed, view.EdgePanPixels, view.RotateSpeed, view.ZoomStep, view.MinDistance, view.MaxDistance, view.StartDistance),
                Is.EqualTo((expected.PanSpeed, expected.EdgePanPixels, expected.RotateSpeed, expected.ZoomStep, expected.MinDistance, expected.MaxDistance, expected.StartDistance)));
            Assert.That(
                (view.Pitch, view.BoundsMargin, view.DragPixels, view.DoubleClickSeconds, view.PickRadius, view.MinimapSize, view.MinimapMargin),
                Is.EqualTo((expected.Pitch, expected.BoundsMargin, expected.DragPixels, expected.DoubleClickSeconds, expected.PickRadius, expected.MinimapSize, expected.MinimapMargin)));
            Assert.That(view.Detail.LevelDistances, Is.EqualTo(expected.Detail.LevelDistances));
            Assert.That(
                (view.Detail.CullDistance, view.Detail.Hysteresis, view.Detail.ChecksPerFrame),
                Is.EqualTo((expected.Detail.CullDistance, expected.Detail.Hysteresis, expected.Detail.ChecksPerFrame)));
        }

        [Test]
        public void TheDetailIsReadAndByDefaultNothingIsHiddenByDistance()
        {
            var view = ViewJson.Parse(Json.Of("{ 'detail': { 'levels': [12], 'cullDistance': 30 } }"), _source);

            Assert.That(view.Detail.LevelDistances, Is.EqualTo(_twelve));
            Assert.That(view.Detail.CullDistance, Is.EqualTo(30f));
            Assert.That(view.Detail.Hysteresis, Is.EqualTo(DetailSpec.DefaultHysteresis));
            Assert.That(view.Detail.ChecksPerFrame, Is.EqualTo(DetailSpec.DefaultChecksPerFrame));
            Assert.That(ViewJson.Parse("{}", _source).Detail, Is.SameAs(ViewSpec.DefaultDetail));
            Assert.That(ViewSpec.Default.Detail.Culls, Is.False);
            Assert.That(ViewSpec.Default.Detail.ChangesWithDistance, Is.False);
        }

        [Test]
        public void TheCameraAndSelectionValuesAreReadFromTheData()
        {
            var view = ViewJson.Parse(
                Json.Of("{ 'panSpeed': 20, 'edgePanPixels': 0, 'minDistance': 5, 'maxDistance': 50, 'startDistance': 10, 'pitch': 70, 'doubleClickSeconds': 0.5, 'minimapSize': 0 }"),
                _source);

            Assert.That(view.PanSpeed, Is.EqualTo(20f));
            Assert.That(view.EdgePanPixels, Is.EqualTo(0f));
            Assert.That((view.MinDistance, view.MaxDistance, view.StartDistance), Is.EqualTo((5f, 50f, 10f)));
            Assert.That(view.Pitch, Is.EqualTo(70f));
            Assert.That(view.DoubleClickSeconds, Is.EqualTo(0.5f));
            Assert.That(view.MinimapSize, Is.EqualTo(0f));
            Assert.That(view.RotateSpeed, Is.EqualTo(ViewSpec.DefaultRotateSpeed));
        }

        [Test]
        public void TheHealthBarSizeIsReadAndKeepsTheRtsDefaultForTheRest()
        {
            var view = ViewJson.Parse(Json.Of("{ 'healthBar': { 'gap': 0.5 } }"), _source);

            Assert.That(view.HealthBar.Gap, Is.EqualTo(0.5f));
            Assert.That(view.HealthBar.Width, Is.EqualTo(0.8f));
            Assert.That(view.HealthBar.Height, Is.EqualTo(0.08f));
            Assert.That(view.HealthBar.Depth, Is.EqualTo(0.1f));
            Assert.That(ViewJson.Parse("{}", _source).HealthBar, Is.SameAs(ViewSpec.DefaultHealthBar));
            Assert.That(ViewSpec.Default.HealthBar.Gap, Is.EqualTo(0.25f));
        }

        [TestCase("{ 'healthBar': { 'width': 0 } }", "healthBar.width")]
        [TestCase("{ 'detail': { 'levels': [20], 'cullDistance': 10 } }", "detail.cullDistance")]
        [TestCase("{ 'detail': { 'checksPerFrame': 0 } }", "detail.checksPerFrame")]
        [TestCase("{ 'minDistance': 30, 'maxDistance': 10, 'startDistance': 20 }", "maxDistance")]
        [TestCase("{ 'startDistance': 100 }", "startDistance")]
        [TestCase("{ 'pitch': 0 }", "pitch")]
        [TestCase("{ 'minimapSize': 2 }", "minimapSize")]
        [TestCase("{ 'panSpeed': -1 }", "panSpeed")]
        [TestCase("{ 'zoom': 1 }", "zoom")]
        public void ValuesOutOfRangeAreRejectedWithTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => ViewJson.Parse(Json.Of(json), _source));

            Assert.That(e.Message, Does.Contain(item));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackToTheDefault()
        {
            var problems = new List<string>();

            Assert.That(ViewJson.Read(new ContentSource(null, _source), problems), Is.SameAs(ViewSpec.Default));
            Assert.That(ViewJson.Read(new ContentSource(Json.Of("{ 'pitch': 120 }"), _source), problems), Is.SameAs(ViewSpec.Default));
            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Does.StartWith(Log.Tag));
        }

        [Test]
        public void TheStartDistanceMustLieBetweenTheLimits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ViewSpec(minDistance: 10f, maxDistance: 20f, startDistance: 5f));
        }

        private static string Shipped()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "rts", "Resources", "Rts", "view.json");
                    if (File.Exists(path))
                    {
                        return File.ReadAllText(path);
                    }
                }
            }

            throw new FileNotFoundException("the shipped view.json was not found above the test directory", "view.json");
        }
    }
}
