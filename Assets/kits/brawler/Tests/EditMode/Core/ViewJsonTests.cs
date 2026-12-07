using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class ViewJsonTests
    {
        private const string _source = "view.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var view = ViewJson.Parse(
                "{ \"cameraHeight\": 4, \"cameraDistance\": 10, \"lookHeight\": 0.5, \"fieldOfView\": 60, \"followSharpness\": 3, "
                + "\"hitPulse\": \"punch\", \"specialPulse\": \"blast\" }",
                _source);

            Assert.That(view.CameraHeight, Is.EqualTo(4f));
            Assert.That(view.CameraDistance, Is.EqualTo(10f));
            Assert.That(view.LookHeight, Is.EqualTo(0.5f));
            Assert.That(view.FieldOfView, Is.EqualTo(60f));
            Assert.That(view.FollowSharpness, Is.EqualTo(3f));
            Assert.That(view.HitPulse, Is.EqualTo("punch"));
            Assert.That(view.SpecialPulse, Is.EqualTo("blast"));
        }

        [Test]
        public void AnItemLeftOutKeepsItsDefault()
        {
            var view = ViewJson.Parse("{ \"cameraHeight\": 5 }", _source);

            Assert.That(view.CameraHeight, Is.EqualTo(5f));
            Assert.That(view.CameraDistance, Is.EqualTo(ViewSpec.DefaultCameraDistance));
            Assert.That(view.HitPulse, Is.EqualTo(ScreenEffectSpec.HitId));
            Assert.That(view.SpecialPulse, Is.EqualTo(ScreenEffectSpec.SpecialId));
        }

        [Test]
        public void AnEmptyPulseSendsNothing()
        {
            Assert.That(ViewJson.Parse("{ \"hitPulse\": \" \" }", _source).HitPulse, Is.Empty);
        }

        [Test]
        public void AValueThatCannotWorkIsRefusedAtItsItem()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse("{ \"cameraDistance\": 0 }", _source)).Item, Is.EqualTo("cameraDistance"));
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse("{ \"fieldOfView\": 0 }", _source)).Item, Is.EqualTo("fieldOfView"));
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse("{ \"fieldOfView\": 180 }", _source)).Item, Is.EqualTo("fieldOfView"));
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse("{ \"followSharpness\": -1 }", _source)).Item, Is.EqualTo("followSharpness"));
        }

        [Test]
        public void AMissingOrBrokenFileFallsBackToTheDefaultsWithOneLine()
        {
            var problems = new List<string>();

            Assert.That(ViewJson.Read(null, _source, problems), Is.SameAs(ViewSpec.Default));
            Assert.That(ViewJson.Read("{ not json", _source, problems), Is.SameAs(ViewSpec.Default));

            Assert.That(problems, Has.Count.EqualTo(2));
            Assert.That(problems[0], Is.EqualTo("[Brawler] no 'view.json' was found; using the built-in defaults"));
            Assert.That(problems[1], Does.StartWith("[Brawler] ").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void TheViewIsAsWideAsTheFieldOfViewReachesAtTheLane()
        {
            // 高さの差 0・離れ 10・縦の視野 90 度なら、縦の半分は 10、横は縦横比を掛けた長さになる。
            var view = new ViewSpec(cameraHeight: 1f, cameraDistance: 10f, lookHeight: 1f, fieldOfView: 90f);

            Assert.That(view.HalfWidth(1f), Is.EqualTo(10f).Within(1e-3f));
            Assert.That(view.HalfWidth(2f), Is.EqualTo(20f).Within(1e-3f));
            Assert.That(view.HalfWidth(0f), Is.EqualTo(10f).Within(1e-3f), "an unknown aspect is taken as square");
        }

        [Test]
        public void TheHealthBarSizeIsReadFromTheView()
        {
            var view = ViewJson.Parse("{ \"healthBar\": { \"width\": 2, \"gap\": 0.5 } }", _source);

            Assert.That(view.HealthBar.Width, Is.EqualTo(2f));
            Assert.That(view.HealthBar.Gap, Is.EqualTo(0.5f));
            Assert.That(view.HealthBar.Height, Is.EqualTo(0.1f), "a size left out keeps the brawler default");
            Assert.That(view.HealthBar.Depth, Is.EqualTo(0.1f));
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse("{ \"healthBar\": { \"width\": 0 } }", _source)).Item, Is.EqualTo("healthBar.width"));
        }

        [Test]
        public void WithoutAHealthBarItemTheBrawlerSizesAreKept()
        {
            var bar = ViewJson.Parse("{}", _source).HealthBar;

            Assert.That(bar, Is.SameAs(ViewSpec.DefaultHealthBar));
            Assert.That(bar.Width, Is.EqualTo(1f));
            Assert.That(bar.Height, Is.EqualTo(0.1f));
            Assert.That(bar.Depth, Is.EqualTo(0.1f));
            Assert.That(bar.Gap, Is.EqualTo(0.3f));
            Assert.That(ViewSpec.Default.HealthBar, Is.SameAs(ViewSpec.DefaultHealthBar));
        }

        [Test]
        public void TheCameraStopsAtTheSectionEdges()
        {
            // core の CameraBounds に区画の左右と、ViewSpec の映す幅の半分を渡す。
            var view = new ViewSpec(cameraHeight: 1f, cameraDistance: 10f, lookHeight: 1f, fieldOfView: 90f);

            Assert.That(CameraBounds.Center(1f, 0f, 40f, view.HalfWidth(1f)), Is.EqualTo(10f).Within(1e-3f));
            Assert.That(CameraBounds.Center(1f, 0f, 16f, view.HalfWidth(1f)), Is.EqualTo(8f), "a section narrower than the view is held at its middle");
        }

        [Test]
        public void FollowingClosesTheGapAtTheSameRateWhateverTheStep()
        {
            var view = new ViewSpec(followSharpness: 2f);
            var once = view.Follow(0f, 10f, 0.5f);
            var twice = view.Follow(view.Follow(0f, 10f, 0.25f), 10f, 0.25f);

            Assert.That(once, Is.EqualTo(twice).Within(1e-4f));
            Assert.That(once, Is.GreaterThan(0f).And.LessThan(10f));
            Assert.That(view.Follow(3f, 10f, 0f), Is.EqualTo(3f), "no time, no move");
            Assert.That(new ViewSpec(followSharpness: 0f).Follow(0f, 10f, 0.01f), Is.EqualTo(10f), "zero sharpness snaps");
        }
    }
}
