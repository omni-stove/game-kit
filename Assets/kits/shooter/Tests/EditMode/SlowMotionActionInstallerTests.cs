using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class SlowMotionActionInstallerTests
    {
        private const string TestCleanupReason = "testCleanup";

        private GameObject _owner;
        private IPauseState _pauseBefore;
        private bool _dedicatedServerBefore;

        [SetUp]
        public void SetUp()
        {
            _pauseBefore = TimeScaleArbiter.Pause;
            _dedicatedServerBefore = TimeScaleArbiter.IsDedicatedServer;
            TimeScaleArbiter.CancelAll(TestCleanupReason);
            TimeScaleArbiter.Pause = null;
            GameUi.Pause = null;
            _owner = new GameObject("SlowMotionOwner");
        }

        [TearDown]
        public void TearDown()
        {
            if (_owner != null)
            {
                Object.DestroyImmediate(_owner);
            }

            TimeScaleArbiter.CancelAll(TestCleanupReason);
            TimeScaleArbiter.Pause = _pauseBefore;
            TimeScaleArbiter.IsDedicatedServer = _dedicatedServerBefore;
            GameUi.Pause = null;
        }

        [Test]
        public void PlayerActionsHandTheRuleToTheArbiter()
        {
            PlayerActions.Attach(_owner, GameRules.Default.WithActions(ActionRules.Default.WithSlowMotion(SlowMotion.On)));
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.On));

            PlayerActions.Attach(_owner, GameRules.Default);
            Assert.That(TimeScaleArbiter.Rule, Is.EqualTo(SlowMotion.Off));
        }

        [Test]
        public void TheInstallerHandsOverWhetherThisIsADedicatedServer()
        {
            TimeScaleArbiter.IsDedicatedServer = !NetStartup.IsDedicatedServerBuild;

            new SlowMotionActionInstaller().Install(_owner, GameRules.Default);

            Assert.That(TimeScaleArbiter.IsDedicatedServer, Is.EqualTo(NetStartup.IsDedicatedServerBuild));
        }

        [Test]
        public void TheArbiterFollowsThePauseMenuEvenWhenItIsReplacedLater()
        {
            new SlowMotionActionInstaller().Install(_owner, GameRules.Default);
            Assert.That(TimeScaleArbiter.Pause, Is.Not.Null);

            var pause = new FakePause();
            GameUi.Pause = pause;
            Assert.That(TimeScaleArbiter.IsPaused, Is.False);

            pause.IsOpen = true;
            Assert.That(TimeScaleArbiter.IsPaused, Is.True);
            Assert.That(TimeScaleArbiter.IsPaused, Is.EqualTo(GameUi.IsPauseOpen));
        }

        private sealed class FakePause : IPauseState
        {
            public bool IsOpen { get; set; }
        }
    }
}
