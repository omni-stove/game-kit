using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameKit.Runtime.Tests
{
    public sealed class SubtitleFeedTests
    {
        [TearDown]
        public void TearDown()
        {
            SubtitleFeed.ClearSubscribers();
        }

        [Test]
        public void RaiseHandsTheKindPositionAndDistanceToEverySubscriber()
        {
            var first = new List<SoundCueSource>();
            var second = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += first.Add;
            SubtitleFeed.CuePlayed += second.Add;

            SubtitleFeed.Raise("gunshot", new Vector3(1f, 2f, 3f), 80f);

            Assert.That(first, Has.Count.EqualTo(1));
            Assert.That(first[0].KindId, Is.EqualTo("gunshot"));
            Assert.That(first[0].Position, Is.EqualTo((Vector3?)new Vector3(1f, 2f, 3f)));
            Assert.That(first[0].AudibleDistance, Is.EqualTo(80f));
            Assert.That(second, Has.Count.EqualTo(1));
            Assert.That(second[0].KindId, Is.EqualTo("gunshot"));
        }

        [Test]
        public void AnUnlocatedSoundIsRaisedWithoutAPosition()
        {
            var received = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += received.Add;

            SubtitleFeed.Raise(" reload ", null, 30f);

            Assert.That(received, Has.Count.EqualTo(1));
            Assert.That(received[0].KindId, Is.EqualTo("reload"));
            Assert.That(received[0].Position.HasValue, Is.False);
        }

        [Test]
        public void EachRaiseIsHandedInOrder()
        {
            var received = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += received.Add;

            SubtitleFeed.Raise("footstep", Vector3.zero, 10f);
            SubtitleFeed.Raise("explosion", Vector3.one, 120f);

            Assert.That(received, Has.Count.EqualTo(2));
            Assert.That(received[0].KindId, Is.EqualTo("footstep"));
            Assert.That(received[1].KindId, Is.EqualTo("explosion"));
            Assert.That(received[1].AudibleDistance, Is.EqualTo(120f));
        }

        [Test]
        public void RaiseWithoutSubscribersDoesNothing()
        {
            Assert.DoesNotThrow(() => SubtitleFeed.Raise("gunshot", Vector3.zero, 10f));
        }

        [Test]
        public void RaiseRefusesAMissingKindEvenWithoutSubscribers()
        {
            Assert.Throws<ArgumentException>(() => SubtitleFeed.Raise(null, Vector3.zero, 10f));
            Assert.Throws<ArgumentException>(() => SubtitleFeed.Raise(" ", null, 10f));
        }

        [Test]
        public void AThrowingSubscriberIsLoggedAndTheOthersStillHearIt()
        {
            var before = new List<SoundCueSource>();
            var after = new List<SoundCueSource>();
            Action<SoundCueSource> thrower = _ => throw new InvalidOperationException("boom");
            SubtitleFeed.CuePlayed += before.Add;
            SubtitleFeed.CuePlayed += thrower;
            SubtitleFeed.CuePlayed += after.Add;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            SubtitleFeed.Raise("gunshot", Vector3.zero, 10f);

            Assert.That(before, Has.Count.EqualTo(1));
            Assert.That(after, Has.Count.EqualTo(1));
        }

        [Test]
        public void AnUnsubscribedHandlerHearsNothing()
        {
            var received = new List<SoundCueSource>();
            Action<SoundCueSource> handler = received.Add;
            SubtitleFeed.CuePlayed += handler;
            SubtitleFeed.CuePlayed -= handler;

            SubtitleFeed.Raise("gunshot", Vector3.zero, 10f);

            Assert.That(received, Is.Empty);
        }

        [Test]
        public void ClearSubscribersDropsEveryHandler()
        {
            var received = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += received.Add;

            SubtitleFeed.ClearSubscribers();
            SubtitleFeed.Raise("gunshot", Vector3.zero, 10f);

            Assert.That(received, Is.Empty);
        }

        [Test]
        public void SubscribersAreDroppedWhenPlayStarts()
        {
            var reset = typeof(SubtitleFeed).GetMethod("ResetOnPlay", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(reset, Is.Not.Null);
            var attribute = (RuntimeInitializeOnLoadMethodAttribute)Attribute.GetCustomAttribute(reset, typeof(RuntimeInitializeOnLoadMethodAttribute));
            Assert.That(attribute, Is.Not.Null);
            Assert.That(attribute.loadType, Is.EqualTo(RuntimeInitializeLoadType.SubsystemRegistration));

            var received = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += received.Add;
            reset.Invoke(null, null);
            SubtitleFeed.Raise("gunshot", Vector3.zero, 10f);

            Assert.That(received, Is.Empty);
        }

        // (10, 0, 10) で +Z を向いて聞き、(16, 0, 18) で鳴った音は右前の 10 m 先
        [Test]
        public void ARaisedSoundIsLocatedFromTheListener()
        {
            var received = new List<SoundCueSource>();
            SubtitleFeed.CuePlayed += received.Add;
            SubtitleFeed.Raise("gunshot", new Vector3(16f, 0f, 18f), 50f);

            Assert.That(received[0].TryLocate(new Vector3(10f, 0f, 10f), 0f, out var cue), Is.True);
            Assert.That(cue.KindId, Is.EqualTo("gunshot"));
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.FrontRight));
            Assert.That(cue.Distance, Is.EqualTo(10f).Within(1e-4f));
        }

        [Test]
        public void ASoundBeyondItsAudibleDistanceIsNotLocated()
        {
            var source = new SoundCueSource("footstep", new Vector3(0f, 0f, 31f), 30f);

            Assert.That(source.TryLocate(Vector3.zero, 0f, out _), Is.False);
        }

        [Test]
        public void AnUnlocatedSourceHasNoDirectionOrDistance()
        {
            var source = new SoundCueSource("reload", null, 0f);

            Assert.That(source.TryLocate(new Vector3(5f, 0f, 5f), 90f, out var cue), Is.True);
            Assert.That(cue.Direction, Is.EqualTo(SoundCueDirection.None));
            Assert.That(cue.HasDistance, Is.False);
        }
    }
}
