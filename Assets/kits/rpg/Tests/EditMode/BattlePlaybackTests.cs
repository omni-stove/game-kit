using System;
using System.Collections.Generic;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;

namespace Rpg.Tests
{
    public sealed class BattlePlaybackTests
    {
        private static readonly BattleEvent[] _round =
        {
            new BattleEvent(BattleEventKind.RoundStarted, 1),
            new BattleEvent(BattleEventKind.TurnStarted, 1, "hero"),
            new BattleEvent(BattleEventKind.Attacked, 1, "hero"),
            new BattleEvent(BattleEventKind.Damaged, 1, "hero", "slime#1", amount: 7),
            new BattleEvent(BattleEventKind.TurnStarted, 1, "slime#1"),
            new BattleEvent(BattleEventKind.Defeated, 1, null, "slime#1"),
        };

        [Test]
        public void RoundAndTurnStartsAreNotShown()
        {
            var playback = new BattlePlayback(1f);
            playback.Enqueue(_round);

            Assert.That(playback.Pending, Is.EqualTo(3));
            Assert.That(BattlePlayback.IsShown(BattleEventKind.RoundStarted), Is.False);
            Assert.That(BattlePlayback.IsShown(BattleEventKind.TurnStarted), Is.False);
            Assert.That(BattlePlayback.IsShown(BattleEventKind.Damaged), Is.True);
        }

        [Test]
        public void EachEventIsShownForTheStep()
        {
            var playback = new BattlePlayback(1f);
            playback.Enqueue(_round);
            var started = new List<BattleEvent>();

            playback.Advance(0.5f, started);
            Assert.That(started, Has.Count.EqualTo(1));
            Assert.That(playback.Current.Kind, Is.EqualTo(BattleEventKind.Attacked));

            started.Clear();
            playback.Advance(0.4f, started);
            Assert.That(started, Is.Empty, "0.9 of the 1 second step has passed");

            playback.Advance(0.2f, started);
            Assert.That(started, Has.Count.EqualTo(1));
            Assert.That(playback.Current.Kind, Is.EqualTo(BattleEventKind.Damaged));

            started.Clear();
            playback.Advance(5f, started);
            Assert.That(started, Has.Count.EqualTo(1), "only the defeat was left");
            Assert.That(playback.IsPlaying, Is.False);
            Assert.That(playback.Current, Is.Null);
        }

        [Test]
        public void ZeroStepPassesEveryEventAtOnce()
        {
            var playback = new BattlePlayback(0f);
            playback.Enqueue(_round);
            var started = new List<BattleEvent>();

            playback.Advance(0f, started);

            Assert.That(started, Has.Count.EqualTo(3));
            Assert.That(playback.IsPlaying, Is.False);
        }

        [Test]
        public void SkipStartsTheNextEvent()
        {
            var playback = new BattlePlayback(10f);
            playback.Enqueue(_round);
            var started = new List<BattleEvent>();
            playback.Advance(0f, started);

            started.Clear();
            playback.Skip(started);

            Assert.That(started, Has.Count.EqualTo(1));
            Assert.That(playback.Current.Kind, Is.EqualTo(BattleEventKind.Damaged));
            Assert.That(playback.Pending, Is.EqualTo(1));
        }

        [Test]
        public void BadSecondsAreRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattlePlayback(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattlePlayback(1f).Advance(float.NaN, null));
            Assert.Throws<ArgumentNullException>(() => new BattlePlayback(1f).Enqueue(null));
        }
    }
}
