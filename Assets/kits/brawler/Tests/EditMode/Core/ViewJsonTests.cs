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
        public void TheHealthBarFacingIsReadFromTheView()
        {
            Assert.That(ViewJson.Parse("{ \"healthBar\": { \"facing\": \"YAxis\" } }", _source).HealthBar.Facing, Is.EqualTo(CameraFacing.YAxis));
            Assert.That(ViewJson.Parse("{}", _source).HealthBar.Facing, Is.EqualTo(CameraFacing.None), "the bar is kept level with the world by default");
        }

        [Test]
        public void TheFlipbookTableIsReadFromTheView()
        {
            var view = ViewJson.Parse(
                "{ \"flipbook\": { \"fallbackClipId\": \"stand\", \"states\": [ { \"stateKey\": \"attack.jab1\", \"clipId\": \"punch\" } ] } }",
                _source);

            Assert.That(FighterClips.ClipFor(view.Flipbook, FighterState.Attacking, "jab1"), Is.EqualTo("punch"));
            Assert.That(FighterClips.ClipFor(view.Flipbook, FighterState.Walking, null), Is.EqualTo("stand"), "a table written replaces the default one");
        }

        [Test]
        public void WithoutAFlipbookItemTheDefaultTableIsKept()
        {
            Assert.That(ViewJson.Parse("{}", _source).Flipbook, Is.SameAs(ViewSpec.DefaultFlipbook));
            Assert.That(ViewSpec.Default.Flipbook, Is.SameAs(ViewSpec.DefaultFlipbook));
        }

        [TestCase("{ \"flipbook\": {} }", "flipbook.states")]
        [TestCase("{ \"flipbook\": { \"states\": [ { \"stateKey\": \"idle\" } ] } }", "flipbook.states[0].clipId")]
        [TestCase("{ \"flipbook\": { \"states\": [], \"clips\": [] } }", "flipbook.clips")]
        public void AFlipbookTableThatCannotWorkIsRefusedAtItsItem(string json, string item)
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse(json, _source)).Item, Is.EqualTo(item));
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
        public void TheFollowSharpnessBecomesTheRigsHalfLifeWithoutLookahead()
        {
            var follow = new ViewSpec(followSharpness: 2f).CameraFollow;

            // 1 秒に 2 の割合で寄るなら、残りが半分になるのは ln 2 / 2 秒。
            Assert.That(follow.HalfLifeSeconds, Is.EqualTo(0.34657f).Within(1e-4f));
            Assert.That(follow.LookaheadSeconds, Is.EqualTo(0f));
            Assert.That(follow.LookaheadMaxDistance, Is.EqualTo(0f));
            Assert.That(follow.DeadZoneX, Is.EqualTo(0f));
            Assert.That(new ViewSpec(followSharpness: 0f).CameraFollow.HalfLifeSeconds, Is.EqualTo(0f), "zero sharpness snaps");
        }

        [Test]
        public void TheFollowingSpringHalvesTheGapInItsHalfLife()
        {
            var follow = new CameraFollowModel(new ViewSpec(followSharpness: 2f).CameraFollow);
            var goal = new System.Numerics.Vector3(10f, 0f, 0f);
            follow.Snap(System.Numerics.Vector3.Zero);

            var steps = 0;
            var halfLife = follow.Spec.HalfLifeSeconds;
            var dt = halfLife / 50f;
            System.Numerics.Vector3 focus = default;
            for (; steps < 50; steps++)
            {
                focus = follow.Step(goal, System.Numerics.Vector3.Zero, dt, 1f);
            }

            Assert.That(focus.X, Is.EqualTo(5f).Within(0.05f));
            Assert.That(focus.Y, Is.EqualTo(0f));
        }

        [Test]
        public void TheClipsAndTiltsWrittenAreRead()
        {
            var view = ViewJson.Parse("{ \"nearClip\": 0.3, \"farClip\": 80, \"downTilt\": 80, \"launchedTilt\": 30 }", _source);

            Assert.That(view.NearClip, Is.EqualTo(0.3f));
            Assert.That(view.FarClip, Is.EqualTo(80f));
            Assert.That(view.DownTilt, Is.EqualTo(80f));
            Assert.That(view.LaunchedTilt, Is.EqualTo(30f));

            var defaults = ViewJson.Parse("{}", _source);
            Assert.That(defaults.NearClip, Is.EqualTo(ViewSpec.DefaultNearClip));
            Assert.That(defaults.FarClip, Is.EqualTo(ViewSpec.DefaultFarClip));
            Assert.That(defaults.DownTilt, Is.EqualTo(ViewSpec.DefaultDownTilt));
            Assert.That(defaults.LaunchedTilt, Is.EqualTo(ViewSpec.DefaultLaunchedTilt));
        }

        [Test]
        public void TheStageSizesWrittenAreRead()
        {
            var view = ViewJson.Parse(
                "{ \"groundThickness\": 0.3, \"groundFront\": 2, \"backdropGap\": 0, \"backdropHeight\": 7, \"propSize\": 1.2, \"pickupSize\": 0.5 }",
                _source);

            Assert.That(view.GroundThickness, Is.EqualTo(0.3f));
            Assert.That(view.GroundFront, Is.EqualTo(2f));
            Assert.That(view.BackdropGap, Is.EqualTo(0f));
            Assert.That(view.BackdropHeight, Is.EqualTo(7f));
            Assert.That(view.PropSize, Is.EqualTo(1.2f));
            Assert.That(view.PickupSize, Is.EqualTo(0.5f));

            var defaults = ViewJson.Parse("{}", _source);
            Assert.That(defaults.GroundThickness, Is.EqualTo(ViewSpec.DefaultGroundThickness));
            Assert.That(defaults.GroundFront, Is.EqualTo(ViewSpec.DefaultGroundFront));
            Assert.That(defaults.BackdropGap, Is.EqualTo(ViewSpec.DefaultBackdropGap));
            Assert.That(defaults.BackdropHeight, Is.EqualTo(ViewSpec.DefaultBackdropHeight));
            Assert.That(defaults.PropSize, Is.EqualTo(ViewSpec.DefaultPropSize));
            Assert.That(defaults.PickupSize, Is.EqualTo(ViewSpec.DefaultPickupSize));
        }

        [TestCase("{ \"nearClip\": 0 }", "nearClip")]
        [TestCase("{ \"farClip\": -1 }", "farClip")]
        [TestCase("{ \"nearClip\": 5, \"farClip\": 5 }", "farClip")]
        [TestCase("{ \"groundThickness\": 0 }", "groundThickness")]
        [TestCase("{ \"groundFront\": -1 }", "groundFront")]
        [TestCase("{ \"backdropGap\": -0.5 }", "backdropGap")]
        [TestCase("{ \"backdropHeight\": 0 }", "backdropHeight")]
        [TestCase("{ \"propSize\": 0 }", "propSize")]
        [TestCase("{ \"pickupSize\": -1 }", "pickupSize")]
        public void AClipThatCannotWorkIsRefusedAtItsItem(string json, string item)
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => ViewJson.Parse(json, _source)).Item, Is.EqualTo(item));
        }
    }
}
