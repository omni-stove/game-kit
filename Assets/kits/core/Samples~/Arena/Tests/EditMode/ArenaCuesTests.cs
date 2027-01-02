using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameKit.Core;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Arena.Tests
{
    public sealed class ArenaCuesTests
    {
        private const int Local = 0;
        private const int Foe = 1;
        private const int Ally = 2;
        private const int OtherFoe = 3;

        [Test]
        public void TheKeysAreDistinctAndNamedLikeTheJsonKeys()
        {
            Assert.That(ArenaCues.All, Is.EqualTo(new[] { "fire", "hit", "hurt", "knockedDown", "blocked", "won", "lost", "draw" }));
            Assert.That(ArenaCues.All, Is.Unique);
        }

        [TestCase(DownHit.Taken, Local, Foe, ArenaCues.Hit)]
        [TestCase(DownHit.Taken, Foe, Local, ArenaCues.Hurt)]
        [TestCase(DownHit.Taken, Ally, OtherFoe, null)]
        [TestCase(DownHit.Taken, OtherFoe, Ally, null)]
        [TestCase(DownHit.KnockedDown, Local, Foe, ArenaCues.KnockedDown)]
        [TestCase(DownHit.KnockedDown, Foe, Local, ArenaCues.KnockedDown)]
        [TestCase(DownHit.KnockedDown, OtherFoe, Ally, ArenaCues.KnockedDown)]
        [TestCase(DownHit.Missed, Local, Foe, null)]
        [TestCase(DownHit.Missed, Foe, Local, null)]
        public void AShotIsHeardFromTheLocalRobot(DownHit down, int ownerId, int targetId, string key)
        {
            var hit = new ShotHit(targetId, ownerId, 10, 1f, System.Numerics.Vector3.Zero);

            Assert.That(ArenaCues.OfShot(hit, down, Local), Is.EqualTo(key));
        }

        [Test]
        public void TheEndIsHeardFromTheLocalSide()
        {
            Assert.That(ArenaCues.OfEnd(Side.Alpha, Side.Alpha), Is.EqualTo(ArenaCues.Won));
            Assert.That(ArenaCues.OfEnd(Side.Bravo, Side.Alpha), Is.EqualTo(ArenaCues.Lost));
            Assert.That(ArenaCues.OfEnd(Side.Bravo, Side.Bravo), Is.EqualTo(ArenaCues.Won));
            Assert.That(ArenaCues.OfEnd(null, Side.Alpha), Is.EqualTo(ArenaCues.Draw));
        }

        [Test]
        public void TheSampleSoundsHaveARowForEveryKey()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadSounds(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec.Sounds.Select(s => s.Key), Is.EquivalentTo(ArenaCues.All));
            foreach (var key in ArenaCues.All)
            {
                Assert.That(spec.Find(key).Clips, Is.EqualTo(new[] { key }), "the clip id is the key, so a catalog clip named after it plays");
            }
        }

        [Test]
        public void TheSampleFeedbackIsOnlyForTheBigEvents()
        {
            var problems = new List<string>();

            var spec = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.EquivalentTo(new[] { ArenaCues.KnockedDown, ArenaCues.Won, ArenaCues.Lost }));
            Assert.That(spec.Feedbacks.Where(f => f.HasHitStop).Select(f => f.Key), Is.EqualTo(new[] { ArenaCues.KnockedDown }));
            Assert.That(spec.Find(ArenaCues.KnockedDown).HitStop, Is.EqualTo(HitStopSpec.LightId), "the lightest hit stop");
            foreach (var feedback in spec.Feedbacks)
            {
                Assert.That(feedback.HasRumble, Is.True, feedback.Key);
                Assert.That(feedback.Rumble.Value.Low, Is.LessThanOrEqualTo(0.3f), feedback.Key);
                Assert.That(feedback.Rumble.Value.High, Is.LessThanOrEqualTo(0.3f), feedback.Key);
                Assert.That(feedback.HasSound, Is.False, "the sound is played by its own key, not twice through the feedback");
            }
        }

        [Test]
        public void EveryFeedbackKeyIsAKeyTheBootstrapPlays()
        {
            var spec = Bootstrap.LoadFeedback(ResourcePaths.NewFiles(), new List<string>());

            Assert.That(spec.Feedbacks.Select(f => f.Key), Is.SubsetOf(ArenaCues.All));
        }

        [Test]
        public void WithoutHitStopKeepsEverythingElse()
        {
            var rumble = new RumblePulse(0.2f, 0.1f, 0.3f);
            var spec = new FeedbackSpec(new[]
            {
                new FeedbackEntry(ArenaCues.KnockedDown, HitStopSpec.LightId, rumble, "flash", ArenaCues.Hit),
                new FeedbackEntry(ArenaCues.Won, rumble: rumble),
            });

            var online = Bootstrap.WithoutHitStop(spec);

            Assert.That(online.Feedbacks, Has.Count.EqualTo(2));
            var knockedDown = online.Find(ArenaCues.KnockedDown);
            Assert.That(knockedDown.HasHitStop, Is.False);
            Assert.That(knockedDown.Rumble, Is.EqualTo(rumble));
            Assert.That(knockedDown.ScreenEffect, Is.EqualTo("flash"));
            Assert.That(knockedDown.Sound, Is.EqualTo(ArenaCues.Hit));
            Assert.That(online.Find(ArenaCues.Won), Is.SameAs(spec.Find(ArenaCues.Won)), "a row without a hit stop is kept as it is");
            Assert.Throws<System.ArgumentNullException>(() => Bootstrap.WithoutHitStop(null));
        }

        [Test]
        public void TheSampleJsonFilesAreUnderTheSampleResources()
        {
            Assert.That(Resources.Load<TextAsset>(ResourcePaths.SoundsPath), Is.Not.Null);
            Assert.That(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath), Is.Not.Null);
            Assert.That(Path.GetFileName(ResourcePaths.SoundsPath), Is.EqualTo(ResourcePaths.SoundsFile));
        }
    }
}
