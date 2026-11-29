using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SceneTransitionTests
    {
        private const string _arena = "arena";
        private const string _arenaPath = "Assets/Scenes/Arena.unity";

        [Test]
        public void TheStagesGoFromFadingOutThroughLoadingAndFadingInToFinished()
        {
            var transition = new SceneTransition(Spec(0.5f, 0.25f, 0f), _arena);

            Assert.That(transition.SceneId, Is.EqualTo(_arena));
            Assert.That(transition.ScenePath, Is.EqualTo(_arenaPath));
            Assert.That(transition.Frame, Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingOut, 0f, 0f)));
            Assert.That(transition.Failure, Is.EqualTo(SceneTransitionFailure.None));

            Assert.That(transition.Advance(0.25f, 0f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingOut, 0.5f, 0f)));
            Assert.That(transition.Advance(0.25f, 0f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0f)));
            Assert.That(transition.StageSeconds, Is.EqualTo(0f));
            Assert.That(transition.Advance(0.25f, 0.5f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.5f)));
            Assert.That(transition.Advance(0.25f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingIn, 1f, 1f)));
            Assert.That(transition.Advance(0.125f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingIn, 0.5f, 1f)));
            Assert.That(transition.IsOver, Is.False);
            Assert.That(transition.Advance(0.125f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Finished, 0f, 1f)));
            Assert.That(transition.IsOver, Is.True);
            Assert.That(transition.Failure, Is.EqualTo(SceneTransitionFailure.None));

            Assert.That(transition.Advance(1f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Finished, 0f, 1f)), "a finished transition stays finished");
        }

        [Test]
        public void ALoadThatEndsAtOnceStillKeepsTheLoadingStageForTheMinimumTime()
        {
            var transition = new SceneTransition(Spec(0f, 0f, 2f), _arena);

            Assert.That(transition.Stage, Is.EqualTo(SceneTransitionStage.Loading), "no fade out goes straight to loading");
            Assert.That(transition.Advance(0.5f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.25f)));
            Assert.That(transition.Advance(1f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.75f)));
            Assert.That(transition.Advance(0.25f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.875f)));
            Assert.That(transition.StageSeconds, Is.EqualTo(1.75f));
            Assert.That(transition.Advance(0.25f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Finished, 0f, 1f)));
        }

        [Test]
        public void ALoadSlowerThanTheMinimumShowsItsOwnProgress()
        {
            var transition = new SceneTransition(Spec(0f, 0f, 1f), _arena);

            Assert.That(transition.Advance(0.5f, 0.2f).Progress, Is.EqualTo(0.2f));
            Assert.That(transition.Advance(1f, 0.6f).Progress, Is.EqualTo(0.6f));
            Assert.That(transition.Advance(0.5f, 0.9f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.9f)));
            Assert.That(transition.Advance(0.5f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Finished, 0f, 1f)));
        }

        [Test]
        public void TheShownProgressNeverGoesBackAndStaysBetweenZeroAndOne()
        {
            var transition = new SceneTransition(Spec(0f, 0f, 0f), _arena);

            Assert.That(transition.Advance(0.1f, 0.8f).Progress, Is.EqualTo(0.8f));
            Assert.That(transition.Advance(0.1f, 0.3f).Progress, Is.EqualTo(0.8f));
            Assert.That(transition.Advance(0.1f, -1f).Progress, Is.EqualTo(0.8f));
            Assert.That(transition.Advance(0.1f, 5f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Finished, 0f, 1f)));
        }

        [Test]
        public void TheProgressIsNotReadBeforeTheLoadingStage()
        {
            var transition = new SceneTransition(Spec(0.5f, 0f, 0f), _arena);

            Assert.That(transition.Advance(1f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0f)));
            Assert.That(transition.StageSeconds, Is.EqualTo(0f), "the time left over from the fade out is not carried");
            Assert.That(transition.Advance(0f, 1f).Stage, Is.EqualTo(SceneTransitionStage.Finished));
        }

        [Test]
        public void TheFadeInStartsFromFullDarknessAfterALongLastLoadingFrame()
        {
            var transition = new SceneTransition(Spec(0f, 0.5f, 0f), _arena);

            Assert.That(transition.Advance(3f, 1f), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingIn, 1f, 1f)));
            Assert.That(transition.Advance(0.25f, 1f).Darkness, Is.EqualTo(0.5f));
        }

        [Test]
        public void AnIdOutsideTheScenesFailsAtOnce()
        {
            var transition = new SceneTransition(Spec(0.5f, 0.5f, 1f), "missing");

            Assert.That(transition.Stage, Is.EqualTo(SceneTransitionStage.Failed));
            Assert.That(transition.Failure, Is.EqualTo(SceneTransitionFailure.UnknownScene));
            Assert.That(transition.ScenePath, Is.Empty);
            Assert.That(transition.IsOver, Is.True);
            Assert.That(transition.Frame, Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Failed, 0f, 0f)));
            Assert.That(transition.Advance(1f, 1f).Stage, Is.EqualTo(SceneTransitionStage.Failed));
        }

        [Test]
        public void AFailedLoadEndsTheTransitionAndUncoversTheScreen()
        {
            var transition = new SceneTransition(Spec(0.5f, 0.5f, 1f), _arena);
            transition.Advance(0.5f, 0f);
            transition.Advance(0.25f, 0.4f);

            var failed = transition.Fail(SceneTransitionFailure.LoadRefused);

            Assert.That(failed, Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Failed, 0f, 0.25f)));
            Assert.That(transition.Failure, Is.EqualTo(SceneTransitionFailure.LoadRefused));
            Assert.That(transition.IsOver, Is.True);
            Assert.That(transition.Advance(1f, 1f).Stage, Is.EqualTo(SceneTransitionStage.Failed), "a failed transition does not go on loading");
            Assert.Throws<InvalidOperationException>(() => transition.Fail(SceneTransitionFailure.LoadRefused));
        }

        [Test]
        public void AFadingOutTransitionCanFailToo()
        {
            var transition = new SceneTransition(Spec(0.5f, 0.5f, 1f), _arena);
            transition.Advance(0.25f, 0f);

            Assert.That(transition.Fail(SceneTransitionFailure.LoadRefused).Stage, Is.EqualTo(SceneTransitionStage.Failed));
        }

        [Test]
        public void AFinishedTransitionCannotFail()
        {
            var transition = new SceneTransition(Spec(0f, 0f, 0f), _arena);
            transition.Advance(0f, 1f);

            Assert.Throws<InvalidOperationException>(() => transition.Fail(SceneTransitionFailure.LoadRefused));
            Assert.That(transition.Failure, Is.EqualTo(SceneTransitionFailure.None));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var transition = new SceneTransition(Spec(0.5f, 0.5f, 1f), _arena);

            Assert.Throws<ArgumentNullException>(() => _ = new SceneTransition(null, _arena));
            Assert.Throws<ArgumentException>(() => _ = new SceneTransition(Spec(0f, 0f, 0f), " "));
            Assert.Throws<ArgumentException>(() => _ = new SceneTransition(Spec(0f, 0f, 0f), null));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Advance(-0.1f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Advance(float.NaN, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Advance(float.PositiveInfinity, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Advance(0.1f, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Fail(SceneTransitionFailure.None));
            Assert.Throws<ArgumentOutOfRangeException>(() => transition.Fail((SceneTransitionFailure)99));
            Assert.That(transition.Frame, Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.FadingOut, 0f, 0f)), "a refused call changes nothing");
        }

        [Test]
        public void TheSceneIdIsTrimmed()
        {
            var transition = new SceneTransition(Spec(0f, 0f, 0f), " arena ");

            Assert.That(transition.SceneId, Is.EqualTo(_arena));
            Assert.That(transition.ScenePath, Is.EqualTo(_arenaPath));
        }

        [Test]
        public void AFrameComparesByValue()
        {
            var frame = new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.5f);

            Assert.That(frame == new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.5f), Is.True);
            Assert.That(frame != new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.25f), Is.True);
            Assert.That(frame.GetHashCode(), Is.EqualTo(new SceneTransitionFrame(SceneTransitionStage.Loading, 1f, 0.5f).GetHashCode()));
            Assert.That(frame.ToString(), Is.EqualTo("Loading darkness=1 progress=0.5"));
        }

        [Test]
        public void TheLogNamesTheSceneAndWhyItFailed()
        {
            var started = new SceneTransition(Spec(0.5f, 0f, 0f), _arena);
            var unknown = new SceneTransition(Spec(0.5f, 0f, 0f), "missing");
            var refused = new SceneTransition(Spec(0.5f, 0f, 0f), _arena);
            refused.Fail(SceneTransitionFailure.LoadRefused);

            Assert.That(SceneTransitionLog.Started(started), Is.EqualTo("[Scene] switching to arena (Assets/Scenes/Arena.unity)"));
            Assert.That(SceneTransitionLog.Finished(started), Is.EqualTo("[Scene] switched to arena (Assets/Scenes/Arena.unity)"));
            Assert.That(SceneTransitionLog.Failed(unknown), Is.EqualTo("[Scene] cannot switch to missing: the id is not in the scenes of the scene transition data"));
            Assert.That(
                SceneTransitionLog.Failed(refused),
                Is.EqualTo("[Scene] cannot switch to arena: the scene Assets/Scenes/Arena.unity could not be loaded; check that it is in the build's scene list"));
            Assert.Throws<ArgumentNullException>(() => SceneTransitionLog.Started(null));
        }

        private static SceneTransitionSpec Spec(float fadeOutSeconds, float fadeInSeconds, float minimumLoadingSeconds)
        {
            return new SceneTransitionSpec(fadeOutSeconds, fadeInSeconds, minimumLoadingSeconds, new[] { new SceneEntry(_arena, _arenaPath) });
        }
    }
}
