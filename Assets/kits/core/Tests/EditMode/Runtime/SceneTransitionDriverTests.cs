using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class SceneTransitionDriverTests
    {
        private const string _arena = "arena";
        private const string _arenaPath = "Assets/Scenes/Arena.unity";

        private readonly List<string> _loaded = new List<string>();
        private readonly List<SceneTransition> _ended = new List<SceneTransition>();
        private float _progress;
        private bool _refuse;
        private SceneTransitionDriver _driver;
        private RecordingScreen _screen;

        [SetUp]
        public void SetUp()
        {
            _loaded.Clear();
            _ended.Clear();
            _progress = 0f;
            _refuse = false;
            _driver = new SceneTransitionDriver(path =>
            {
                _loaded.Add(path);
                return _refuse ? null : (Func<float>)(() => _progress);
            });
            _driver.Ended += _ended.Add;
            _screen = new RecordingScreen();
        }

        [Test]
        public void TheSceneIsLoadedOnceTheScreenIsDark()
        {
            _driver.Begin(Spec(0.5f, 0.5f, 0f), _arena, _screen);

            Assert.That(_driver.IsRunning, Is.True);
            Assert.That(_loaded, Is.Empty, "nothing is loaded while the screen is fading out");
            Assert.That(_screen.Shown, Is.EqualTo(new[] { (0f, 0f) }));

            _driver.Step(0.25f);
            Assert.That(_loaded, Is.Empty);

            _driver.Step(0.25f);
            Assert.That(_loaded, Is.EqualTo(new[] { _arenaPath }));
            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Loading));

            _progress = 0.5f;
            _driver.Step(0.25f);
            _progress = 1f;
            _driver.Step(0.25f);
            _driver.Step(0.25f);
            _driver.Step(0.25f);

            Assert.That(_loaded.Count, Is.EqualTo(1), "the scene is loaded once");
            Assert.That(
                _screen.Shown,
                Is.EqualTo(new[] { (0f, 0f), (0.5f, 0f), (1f, 0f), (1f, 0.5f), (1f, 1f), (0.5f, 1f), (0f, 1f) }));
            Assert.That(_driver.IsRunning, Is.False);
            Assert.That(_ended.Count, Is.EqualTo(1));
            Assert.That(_ended[0].Stage, Is.EqualTo(SceneTransitionStage.Finished));
        }

        [Test]
        public void AQuickLoadKeepsTheScreenUpForTheMinimumTime()
        {
            _progress = 1f;
            _driver.Begin(Spec(0f, 0f, 1f), _arena, _screen);

            Assert.That(_loaded, Is.EqualTo(new[] { _arenaPath }), "no fade out starts the load at once");

            _driver.Step(0.5f);
            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Loading));
            Assert.That(_ended, Is.Empty);

            _driver.Step(0.5f);
            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Finished));
            Assert.That(_screen.Shown, Is.EqualTo(new[] { (1f, 0f), (1f, 0.5f), (0f, 1f) }));
        }

        [Test]
        public void WithoutAScreenTheSceneIsSwitchedWithoutWaiting()
        {
            _progress = 1f;
            _driver.Begin(Spec(0.5f, 0.5f, 2f), _arena, null);

            Assert.That(_loaded, Is.EqualTo(new[] { _arenaPath }));

            _driver.Step(0.01f);

            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Finished));
            Assert.That(_ended.Count, Is.EqualTo(1));
        }

        [Test]
        public void AScreenDestroyedOnTheWayIsLeftAlone()
        {
            var host = new GameObject("SceneTransitionDriverTestsScreen");
            var screen = host.AddComponent<RecordingScreenBehaviour>();
            _driver.Begin(Spec(0.5f, 0f, 0f), _arena, screen);
            Assert.That(screen.Count, Is.EqualTo(1));

            Object.DestroyImmediate(host);
            _progress = 1f;

            Assert.DoesNotThrow(() => _driver.Step(0.5f));
            Assert.DoesNotThrow(() => _driver.Step(0f));
            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Finished));
        }

        [Test]
        public void ARefusedLoadEndsAsAFailure()
        {
            _refuse = true;
            _driver.Begin(Spec(0f, 0.5f, 1f), _arena, _screen);

            Assert.That(_driver.IsRunning, Is.False);
            Assert.That(_driver.Current.Stage, Is.EqualTo(SceneTransitionStage.Failed));
            Assert.That(_driver.Current.Failure, Is.EqualTo(SceneTransitionFailure.LoadRefused));
            Assert.That(_screen.Shown, Is.EqualTo(new[] { (0f, 0f) }), "the screen is uncovered after a failure");
            Assert.That(_ended.Count, Is.EqualTo(1));
        }

        [Test]
        public void AnUnknownSceneIsNeverLoaded()
        {
            _driver.Begin(Spec(0.5f, 0.5f, 1f), "missing", _screen);

            Assert.That(_loaded, Is.Empty);
            Assert.That(_driver.Current.Failure, Is.EqualTo(SceneTransitionFailure.UnknownScene));
            Assert.That(_ended.Count, Is.EqualTo(1));
        }

        [Test]
        public void OneTransitionRunsAtATime()
        {
            _driver.Begin(Spec(0.5f, 0.5f, 1f), _arena, _screen);

            Assert.Throws<InvalidOperationException>(() => _driver.Begin(Spec(0.5f, 0.5f, 1f), _arena, _screen));

            _driver.Current.Fail(SceneTransitionFailure.LoadRefused);
            Assert.DoesNotThrow(() => _driver.Begin(Spec(0.5f, 0.5f, 1f), _arena, _screen), "a new transition can start once the last is over");
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new SceneTransitionDriver(null));
            Assert.Throws<ArgumentNullException>(() => _driver.Begin(null, _arena, _screen));
            Assert.DoesNotThrow(() => _driver.Step(0.1f), "stepping with nothing running does nothing");
        }

        private static SceneTransitionSpec Spec(float fadeOutSeconds, float fadeInSeconds, float minimumLoadingSeconds)
        {
            return new SceneTransitionSpec(fadeOutSeconds, fadeInSeconds, minimumLoadingSeconds, new[] { new SceneEntry(_arena, _arenaPath) });
        }

        private sealed class RecordingScreen : ILoadingScreen
        {
            public List<(float Darkness, float Progress)> Shown { get; } = new List<(float Darkness, float Progress)>();

            public void Show(float darkness, float progress)
            {
                Shown.Add((darkness, progress));
            }
        }
    }
}
