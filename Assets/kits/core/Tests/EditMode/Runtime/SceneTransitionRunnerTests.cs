using System.Collections.Generic;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SceneTransitionRunnerTests
    {
        private const string _arena = "arena";

        private GameObject _host;
        private SceneTransitionRunner _runner;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("SceneTransitionRunnerTests");
            _runner = _host.AddComponent<SceneTransitionRunner>();
            _runner.Use(new SceneTransitionSpec(0.5f, 0.5f, 1f, new[] { new SceneEntry(_arena, "Assets/Scenes/Arena.unity") }));
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
            }
        }

        [TestCase(0f, false, 0f)]
        [TestCase(0.45f, false, 0.5f)]
        [TestCase(0.9f, false, 0.99f)]
        [TestCase(0.9f, true, 1f)]
        [TestCase(1f, false, 0.99f)]
        [TestCase(-1f, false, 0f)]
        public void TheEngineProgressReachesOneOnlyOnceTheSceneIsActive(float operationProgress, bool isDone, float expected)
        {
            Assert.That(SceneTransitionRunner.ProgressOf(operationProgress, isDone), Is.EqualTo(expected).Within(1e-6f));
        }

        [Test]
        public void TheTuningIsReadFromTheJson()
        {
            var spec = SceneTransitionRunner.ReadSpec(
                "{\"fadeOutSeconds\": 0.5, \"scenes\": [{\"id\": \"arena\", \"scenePath\": \"Assets/Scenes/Arena.unity\"}]}", "scene-transition");

            Assert.That(spec.FadeOutSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Find(_arena).ScenePath, Is.EqualTo("Assets/Scenes/Arena.unity"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BrokenTuningFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"(?s)^\[Scene\] scene transition JSON 'scene-transition' item 'fadeInSeconds' is invalid: .*; using the built-in defaults$"));

            var spec = SceneTransitionRunner.ReadSpec("{\"fadeInSeconds\": -1}", "scene-transition");

            Assert.That(spec, Is.SameAs(SceneTransitionSpec.Default));
        }

        [Test]
        public void MissingTuningFallsBackToTheDefaults()
        {
            LogAssert.Expect(LogType.Error, new Regex(@"^\[Scene\] no scene transition data at Resources/Tuning/scene-transition\.json"));

            var spec = SceneTransitionRunner.ReadSpec(null, "scene-transition");

            Assert.That(spec, Is.SameAs(SceneTransitionSpec.Default));
        }

        [Test]
        public void AnUnknownSceneIdIsReportedAsAFailure()
        {
            var ended = new List<SceneTransition>();
            _runner.Ended += ended.Add;
            LogAssert.Expect(LogType.Error, "[Scene] cannot switch to missing: the id is not in the scenes of the scene transition data");

            Assert.That(_runner.Go("missing"), Is.False);

            Assert.That(_runner.IsRunning, Is.False);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Failure, Is.EqualTo(SceneTransitionFailure.UnknownScene));
        }

        [Test]
        public void ASecondSwitchWhileOneRunsIsIgnored()
        {
            var screen = _host.AddComponent<RecordingScreenBehaviour>();
            _runner.Screen = screen;
            LogAssert.Expect(LogType.Log, "[Scene] switching to arena (Assets/Scenes/Arena.unity)");
            LogAssert.Expect(LogType.Warning, "[Scene] already switching to arena; ignoring the switch to arena");

            Assert.That(_runner.Go(_arena), Is.True);
            Assert.That(_runner.Go(_arena), Is.False);

            Assert.That(_runner.IsRunning, Is.True);
            Assert.That(_runner.Current.Stage, Is.EqualTo(SceneTransitionStage.FadingOut));
            Assert.That(_runner.Screen, Is.SameAs(screen));
            Assert.That(screen.Count, Is.EqualTo(1));
            Assert.That(screen.Darkness, Is.EqualTo(0f));
        }

        [Test]
        public void WithNoScreenTheLoadingCurtainIsMadeAsAChild()
        {
            var screen = _runner.Screen;

            Assert.That(screen, Is.InstanceOf<LoadingCurtain>());
            Assert.That(screen, Is.SameAs(_runner.Curtain));
            Assert.That(_runner.Curtain.transform.parent, Is.SameAs(_host.transform));
            Assert.That(_runner.Curtain.name, Is.EqualTo("LoadingCurtain"));
        }

        [Test]
        public void TheLoadingCurtainIsMadeOnlyOnce()
        {
            var first = _runner.Screen;
            var second = _runner.Screen;

            Assert.That(second, Is.SameAs(first));
            Assert.That(_host.GetComponentsInChildren<LoadingCurtain>(true).Length, Is.EqualTo(1));
        }

        [Test]
        public void ADestroyedScreenFallsBackToTheLoadingCurtain()
        {
            var screen = _host.AddComponent<RecordingScreenBehaviour>();
            _runner.Screen = screen;
            Object.DestroyImmediate(screen);

            Assert.That(_runner.Screen, Is.SameAs(_runner.Curtain));
        }

        [Test]
        public void TheSwitchDarkensTheLoadingCurtainByDefault()
        {
            LogAssert.Expect(LogType.Log, "[Scene] switching to arena (Assets/Scenes/Arena.unity)");

            Assert.That(_runner.Go(_arena), Is.True);

            Assert.That(_runner.Curtain.Darkness, Is.EqualTo(0f));
            Assert.That(_runner.Curtain.Progress, Is.EqualTo(0f));
        }
    }
}
