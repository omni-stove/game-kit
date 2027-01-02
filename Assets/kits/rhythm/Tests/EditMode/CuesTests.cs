using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using Rhythm.Core;
using Rhythm.Runtime;

namespace Rhythm.Tests
{
    public sealed class CuesTests
    {
        [Test]
        public void AHitCuesTheHitKey()
        {
            var played = new List<string>();
            var cues = new Cues(key =>
            {
                played.Add(key);
                return true;
            });

            Assert.That(cues.PlayHit(), Is.True);

            Assert.That(played, Is.EqualTo(new[] { SoundKeys.Hit }));
            Assert.That(cues.LastKey, Is.EqualTo(SoundKeys.Hit));
        }

        [Test]
        public void AJudgmentCuesItsTierAndAMissCuesTheMiss()
        {
            var played = new List<string>();
            var cues = new Cues(key =>
            {
                played.Add(key);
                return false;
            });
            var great = new Judgment("n1", 0, NotePart.Head, new JudgeResult(1, "great", 0.01), 2.0, 500, 1, 21f);
            var miss = new Judgment("n2", 1, NotePart.Tail, JudgeResult.Miss(0.2), 3.0, 500, 0, 16f);

            Assert.That(cues.PlayJudged(great), Is.False, "what the player returns is passed on");
            cues.PlayJudged(miss);

            Assert.That(played, Is.EqualTo(new[] { "judge.great", SoundKeys.Miss }));
            Assert.That(Cues.KeyOf(great.Result), Is.EqualTo(SoundKeys.Judge("great")));
        }

        [Test]
        public void EveryCueIsReportedEvenWhenNothingSounds()
        {
            var cues = new Cues(_ => false);
            var cued = new List<string>();
            cues.Cued += cued.Add;

            cues.PlayHit();

            Assert.That(cued, Is.EqualTo(new[] { SoundKeys.Hit }));
        }

        [Test]
        public void TheKeysAreTheOldSlotNames()
        {
            Assert.That(SoundKeys.Hit, Is.EqualTo("hit"));
            Assert.That(SoundKeys.Miss, Is.EqualTo("miss"));
            Assert.That(SoundKeys.Calibration, Is.EqualTo("calibration"));
            Assert.That(SoundKeys.Judge("perfect"), Is.EqualTo("judge.perfect"));
            Assert.That(SoundKeys.Song("song.demo"), Is.EqualTo("song.demo"));
            Assert.Throws<ArgumentException>(() => SoundKeys.Judge(" "));
            Assert.Throws<ArgumentException>(() => SoundKeys.Song(null));
            Assert.Throws<ArgumentNullException>(() => new Cues(null));
        }
    }
}
