using System;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    public sealed class FighterClipsTests
    {
        [TestCase(FighterState.Idle, "idle")]
        [TestCase(FighterState.Walking, "walk")]
        [TestCase(FighterState.Running, "walk")]
        [TestCase(FighterState.Jumping, "idle")]
        [TestCase(FighterState.Attacking, "attack")]
        [TestCase(FighterState.Held, "hurt")]
        [TestCase(FighterState.Hitstun, "hurt")]
        [TestCase(FighterState.Launched, "hurt")]
        [TestCase(FighterState.Down, "down")]
        [TestCase(FighterState.GettingUp, "down")]
        [TestCase(FighterState.Defeated, "down")]
        public void TheDefaultTableShowsEveryStateWithFiveClips(FighterState state, string clipId)
        {
            Assert.That(FighterClips.ClipFor(ViewSpec.DefaultFlipbook, state, null), Is.EqualTo(clipId));
        }

        [TestCase(FighterState.Running, "dash")]
        [TestCase(FighterState.Held, "grabbed")]
        [TestCase(FighterState.GettingUp, "rise")]
        public void AStateWrittenInTheTableIsPlayedBeforeItsBroaderOne(FighterState state, string clipId)
        {
            var map = new FlipbookStateMap(
                new[]
                {
                    new FlipbookStateClip("walk", "step"),
                    new FlipbookStateClip("run", "dash"),
                    new FlipbookStateClip("hurt", "flinch"),
                    new FlipbookStateClip("held", "grabbed"),
                    new FlipbookStateClip("down", "lie"),
                    new FlipbookStateClip("getUp", "rise"),
                });

            Assert.That(FighterClips.ClipFor(map, state, null), Is.EqualTo(clipId));
        }

        [Test]
        public void AnAttackPlaysTheClipOfItsMoveAndFallsBackToTheAttackClip()
        {
            var map = new FlipbookStateMap(
                new[]
                {
                    new FlipbookStateClip("attack", "punch"),
                    new FlipbookStateClip("attack.jumpKick", "kick"),
                    new FlipbookStateClip("attack.special", "spin"),
                },
                "stand");

            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, "jumpKick"), Is.EqualTo("kick"));
            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, " special "), Is.EqualTo("spin"));
            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, "jab1"), Is.EqualTo("punch"));
            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, null), Is.EqualTo("punch"));
            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, ""), Is.EqualTo("punch"));
            Assert.That(FighterClips.ClipFor(map, FighterState.Idle, "jumpKick"), Is.EqualTo("stand"), "the move is only looked at while attacking");
        }

        [Test]
        public void AnAttackWithNoClipAtAllFallsBackToTheTablesFallback()
        {
            var map = new FlipbookStateMap(new[] { new FlipbookStateClip("idle", "stand") }, "stand");

            Assert.That(FighterClips.ClipFor(map, FighterState.Attacking, "jab1"), Is.EqualTo("stand"));
        }

        [Test]
        public void WithoutAFallbackAStateNotInTheTableGivesNoClip()
        {
            var map = new FlipbookStateMap(new[] { new FlipbookStateClip("idle", "stand") });

            Assert.That(FighterClips.ClipFor(map, FighterState.Jumping, null), Is.Empty);
            Assert.That(FighterClips.ClipFor(map, FighterState.Defeated, null), Is.Empty);
            Assert.That(FighterClips.ClipFor(FlipbookStateMap.Empty, FighterState.Idle, null), Is.Empty);
        }

        [Test]
        public void TheAttackKeyJoinsTheMoveId()
        {
            Assert.That(FighterClips.AttackKeyFor("jab2"), Is.EqualTo("attack.jab2"));
            Assert.That(FighterClips.AttackKeyFor(" throw "), Is.EqualTo("attack.throw"));
            Assert.That(FighterClips.AttackKeyFor(null), Is.EqualTo("attack"));
            Assert.That(FighterClips.AttackKeyFor(" "), Is.EqualTo("attack"));
        }

        [Test]
        public void EveryStateHasItsOwnKey()
        {
            var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            var states = (FighterState[])Enum.GetValues(typeof(FighterState));
#pragma warning restore CA2263
            foreach (var state in states)
            {
                Assert.That(keys.Add(FighterClips.KeyOf(state)), Is.True, state.ToString());
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => FighterClips.KeyOf((FighterState)99));
        }

        [Test]
        public void AMissingTableOrFighterIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => FighterClips.ClipFor(null, FighterState.Idle, null));
            Assert.Throws<ArgumentNullException>(() => FighterClips.ClipFor(ViewSpec.DefaultFlipbook, null));
        }
    }
}
