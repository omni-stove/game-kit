using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SafeAreaTests
    {
        // 2532x1170 の横向きで、左にノッチ (132px)、右に角の丸み (132px)、下にホームバー (63px) がある機種。
        private static readonly ScreenSafeArea _notched = ScreenSafeArea.Of(2532f, 1170f, 132f, 63f, 2268f, 1107f);

        // 同じ機種を反対に回すと、ノッチは右へ移る。
        private static readonly ScreenSafeArea _turned = ScreenSafeArea.Of(2532f, 1170f, 100f, 63f, 2300f, 1107f);

        private static readonly ScreenSafeArea _plain = ScreenSafeArea.Full(800f, 600f);

        private GameObject _host;

        [TearDown]
        public void TearDown()
        {
            SafeAreaScreen.Source = null;
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }
        }

        [Test]
        public void TheScreenSafeAreaIsReadFromAUnityRect()
        {
            var area = SafeAreaScreen.Of(2532f, 1170f, new Rect(132f, 63f, 2268f, 1107f));

            Assert.That(area, Is.EqualTo(_notched));
        }

        [Test]
        public void AGivenSourceStandsInForTheScreen()
        {
            SafeAreaScreen.Source = () => _notched;

            Assert.That(SafeAreaScreen.Current, Is.EqualTo(_notched));
        }

        [Test]
        public void TheGuiRectCountsDownFromTheTop()
        {
            var area = ScreenSafeArea.Of(1000f, 500f, 100f, 20f, 800f, 430f);

            AssertRect(SafeAreaScreen.GuiRect(area), new Rect(100f, 50f, 800f, 430f));
            AssertRect(SafeAreaScreen.ScreenRect(area), new Rect(100f, 20f, 800f, 430f));
        }

        [Test]
        public void APlainScreenDrawsWhereItDidBefore()
        {
            var bounds = SafeAreaScreen.GuiRect(_plain);

            Assert.That(bounds, Is.EqualTo(new Rect(0f, 0f, 800f, 600f)));
            AssertRect(StandInMessageWindowView.WindowRect(bounds), new Rect(16f, 416f, 768f, 168f));
            AssertRect(StandInChoiceView.RowRect(bounds, 1), new Rect(160f, 138f, 480f, 40f));
            AssertRect(StandInBacklogView.WindowRect(bounds), new Rect(24f, 24f, 752f, 552f));
            AssertRect(LoadingCurtain.HintRect(_plain), LoadingCurtain.HintRect(800f, 600f));
        }

        private static void AssertRect(Rect actual, Rect expected)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(1e-3f), "x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(1e-3f), "y");
            Assert.That(actual.width, Is.EqualTo(expected.width).Within(1e-3f), "width");
            Assert.That(actual.height, Is.EqualTo(expected.height).Within(1e-3f), "height");
        }

        [Test]
        public void TheMessageWindowStaysOffTheNotchAndTheHomeBar()
        {
            var bounds = SafeAreaScreen.GuiRect(_notched);
            var window = StandInMessageWindowView.WindowRect(bounds);

            Assert.That(window.xMin, Is.EqualTo(132f + StandInMessageWindowView.MarginPixels));
            Assert.That(window.xMax, Is.EqualTo(2532f - 132f - StandInMessageWindowView.MarginPixels).Within(1e-3f));
            Assert.That(window.yMax, Is.EqualTo(1170f - 63f - StandInMessageWindowView.MarginPixels).Within(1e-3f));
        }

        [Test]
        public void ChoicesAndListsSitInsideTheSafeArea()
        {
            var bounds = SafeAreaScreen.GuiRect(_notched);
            var row = StandInChoiceView.RowRect(bounds, 0);

            Assert.That(row.center.x, Is.EqualTo(bounds.center.x).Within(1e-3f));
            Assert.That(row.y, Is.EqualTo(bounds.y + (bounds.height * StandInChoiceView.TopFraction)).Within(1e-3f));

            _host = new GameObject("SafeAreaTests");
            var list = _host.AddComponent<StandInListMenuView>();
            var content = list.ContentRect(bounds);
            Assert.That(content.xMin, Is.GreaterThan(bounds.xMin));
            Assert.That(content.xMax, Is.LessThan(bounds.xMax));
            Assert.That(content.yMax, Is.EqualTo(bounds.yMax).Within(1e-3f));

            var backlog = StandInBacklogView.WindowRect(bounds);
            Assert.That(backlog.xMin, Is.EqualTo(132f + StandInBacklogView.MarginPixels));
            Assert.That(backlog.yMax, Is.EqualTo(1170f - 63f - StandInBacklogView.MarginPixels).Within(1e-3f));
        }

        [Test]
        public void TheCurtainHintMovesInButTheCurtainStaysFull()
        {
            var hint = LoadingCurtain.HintRect(_notched);

            Assert.That(hint.x, Is.EqualTo(132f + LoadingCurtain.BarMargin));
            Assert.That(hint.width, Is.EqualTo(2268f - (LoadingCurtain.BarMargin * 2f)));
            Assert.That(hint.y, Is.EqualTo(1107f * LoadingCurtain.HintTop).Within(1e-3f));
            Assert.That(LoadingCurtain.CurtainRect(2532f, 1170f), Is.EqualTo(new Rect(0f, 0f, 2532f, 1170f)));
        }

        [Test]
        public void TouchControlsMoveTheirPictureAndTheirReachTogether()
        {
            var area = new TouchArea(0.15f, 0.25f, 0.12f);
            var plainCenter = OnScreenTouchControl.CenterPixels(area, _plain);
            var center = OnScreenTouchControl.CenterPixels(area, _notched);
            var radius = OnScreenTouchControl.RadiusPixels(area, _notched);

            Assert.That(plainCenter.x, Is.EqualTo(120f).Within(1e-3f), "a plain screen keeps the old place");
            Assert.That(plainCenter.y, Is.EqualTo(150f).Within(1e-3f));
            Assert.That(OnScreenTouchControl.RadiusPixels(area, _plain), Is.EqualTo(72f).Within(1e-3f));
            Assert.That(center.x, Is.EqualTo(132f + (2268f * 0.15f)).Within(1e-2f));
            Assert.That(center.y, Is.EqualTo(63f + (1107f * 0.25f)).Within(1e-2f));
            Assert.That(radius, Is.EqualTo(1107f * 0.12f).Within(1e-2f));
            Assert.That(center.x - radius, Is.GreaterThan(132f), "the stick clears the notch");

            Assert.That(OnScreenTouchControl.Contains(area, _notched, center), Is.True);
            Assert.That(OnScreenTouchControl.Contains(area, _notched, center + new Vector2(radius - 1f, 0f)), Is.True);
            Assert.That(OnScreenTouchControl.Contains(area, _notched, center + new Vector2(radius + 1f, 0f)), Is.False);

            var drawn = OnScreenTouchControl.GuiRect(center, radius, _notched.ScreenHeight);
            Assert.That(drawn.center.x, Is.EqualTo(center.x).Within(1e-2f));
            Assert.That(drawn.center.y, Is.EqualTo(1170f - center.y).Within(1e-2f));
        }

        [Test]
        public void TurningTheScreenOverMovesTheControlsWithTheNotch()
        {
            var area = new TouchArea(0.85f, 0.25f, 0.12f);

            var before = OnScreenTouchControl.CenterPixels(area, _notched);
            var after = OnScreenTouchControl.CenterPixels(area, _turned);

            Assert.That(after.x, Is.EqualTo(100f + (2300f * 0.85f)).Within(1e-2f));
            Assert.That(after.x, Is.Not.EqualTo(before.x).Within(1e-2f));
        }

        [Test]
        public void TheFitterAnchorsToTheSafeAreaAndFollowsItWhenItTurns()
        {
            _host = new GameObject("SafeAreaTests", typeof(RectTransform));
            var fitter = _host.AddComponent<SafeAreaFitter>();
            var area = _notched;
            var fitted = 0;
            fitter.Fitted += _ => fitted++;
            fitter.Source = () => area;

            Assert.That(fitter.Refresh(), Is.True);
            var rect = (RectTransform)_host.transform;
            Assert.That(rect.anchorMin.x, Is.EqualTo(132f / 2532f).Within(1e-5f));
            Assert.That(rect.anchorMin.y, Is.EqualTo(63f / 1170f).Within(1e-5f));
            Assert.That(rect.anchorMax.x, Is.EqualTo(1f - (132f / 2532f)).Within(1e-5f));
            Assert.That(rect.anchorMax.y, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(rect.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.offsetMax, Is.EqualTo(Vector2.zero));

            Assert.That(fitter.Refresh(), Is.False, "nothing changed, so nothing is done");

            area = _turned;
            Assert.That(fitter.Refresh(), Is.True);
            Assert.That(fitter.Applied, Is.EqualTo(_turned));
            Assert.That(rect.anchorMin.x, Is.EqualTo(100f / 2532f).Within(1e-5f));
            Assert.That(fitted, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void TheFitterFillsAPlainScreen()
        {
            _host = new GameObject("SafeAreaTests", typeof(RectTransform));
            var fitter = _host.AddComponent<SafeAreaFitter>();

            fitter.Apply(_plain);

            var rect = (RectTransform)_host.transform;
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one));
        }
    }
}
