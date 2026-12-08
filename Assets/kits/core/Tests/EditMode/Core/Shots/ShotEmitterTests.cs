using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ShotEmitterTests
    {
        private const float _tolerance = 1e-4f;
        private const float _dt = 0.25f;
        private const int _owner = 7;
        private static readonly int[] _everyFourthFrame = { 0, 4, 8 };
        private static readonly int[] _afterEachDelay = { 2, 4, 6 };
        private static readonly int[] _everyFrame = { 0, 1, 2, 3 };
        private static readonly int[] _every48thFrame = { 0, 48, 96 };
        private static readonly int[] _everyOtherFrame = { 0, 2, 4 };

        [Test]
        public void OneShotGoesAlongTheAim()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 1f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, new Vector3(1f, 2f, 3f), new Vector3(0f, 0f, 4f), spawned);

            Assert.That(spawned, Has.Count.EqualTo(1));
            Assert.That(spawned[0].OwnerId, Is.EqualTo(_owner));
            Assert.That(spawned[0].Position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            AssertNear(spawned[0].Direction, Vector3.UnitZ);
            Assert.That(spawned[0].Spec, Is.SameAs(emitter.Spec));
        }

        [Test]
        public void ReleaseCountCountsEachReleaseNotEachProjectile()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, count: 3, spread: 20f, cooldown: 1f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, false, Vector3.Zero, Vector3.UnitZ, spawned);
            Assert.That(emitter.ReleaseCount, Is.EqualTo(0));

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
            Assert.That(emitter.ReleaseCount, Is.EqualTo(1));

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
            Assert.That(emitter.ReleaseCount, Is.EqualTo(1));
        }

        [Test]
        public void CountShotsAreSpreadEvenlyAcrossTheSpread()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, count: 3, spread: 20f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.That(spawned, Has.Count.EqualTo(3));
            AssertNear(spawned[0].Direction, Yawed(-10f));
            AssertNear(spawned[1].Direction, Vector3.UnitZ);
            AssertNear(spawned[2].Direction, Yawed(10f));
        }

        [Test]
        public void AFullCircleSpreadDoesNotDoubleTheEnds()
        {
            var spec = new ShotPatternSpec(ShotKind.Placed, count: 4, spread: 360f);

            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitZ, 0), Vector3.UnitZ);
            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitZ, 1), Vector3.UnitX);
            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitZ, 2), -Vector3.UnitZ);
            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitZ, 3), -Vector3.UnitX);
        }

        [Test]
        public void NoSpreadSendsEveryShotAlongTheAim()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight, count: 2, spread: 0f);

            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitX, 0), Vector3.UnitX);
            AssertNear(ShotEmitter.DirectionOf(spec, Vector3.UnitX, 1), Vector3.UnitX);
            Assert.Throws<ArgumentOutOfRangeException>(() => ShotEmitter.DirectionOf(spec, Vector3.UnitX, 2));
        }

        [Test]
        public void TheCooldownSpacesTheShots()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 1f), _owner);

            var fired = HoldTrigger(emitter, 12);

            Assert.That(fired, Is.EqualTo(_everyFourthFrame), "a 1 s cooldown at 0.25 s a frame fires every 4th frame");
        }

        [Test]
        public void AReleasedTriggerWaitsForTheNextPull()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 0.5f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
            for (var i = 0; i < 4; i++)
            {
                emitter.Tick(_dt, false, Vector3.Zero, Vector3.UnitZ, spawned);
            }

            Assert.That(spawned, Has.Count.EqualTo(1));
            Assert.That(emitter.IsReady, Is.True);
            Assert.That(emitter.CooldownRemaining, Is.Zero);
        }

        [Test]
        public void TheDelayHoldsTheShotsBackAfterThePull()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, delay: 0.5f, cooldown: 2f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
            Assert.That(spawned, Is.Empty);
            Assert.That(emitter.IsPending, Is.True);
            Assert.That(emitter.DelayRemaining, Is.EqualTo(0.5f));

            emitter.Tick(_dt, false, Vector3.Zero, Vector3.UnitZ, spawned);
            Assert.That(spawned, Is.Empty);

            emitter.Tick(_dt, false, new Vector3(0f, 0f, 9f), Vector3.UnitX, spawned);
            Assert.That(spawned, Has.Count.EqualTo(1), "out 0.5 s after the pull");
            Assert.That(spawned[0].Position, Is.EqualTo(new Vector3(0f, 0f, 9f)), "from the muzzle of the frame it comes out");
            AssertNear(spawned[0].Direction, Vector3.UnitX);
            Assert.That(emitter.IsPending, Is.False);
            Assert.That(emitter.CooldownRemaining, Is.EqualTo(1.5f), "the cooldown counts from the pull");
        }

        [Test]
        public void ACooldownShorterThanTheDelayStillWaitsForTheShotsToGoOut()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, delay: 0.5f, cooldown: 0f), _owner);
            var released = new List<int>();
            var spawned = new List<Projectile>();

            for (var frame = 0; frame < 8; frame++)
            {
                var before = spawned.Count;
                emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
                if (spawned.Count > before)
                {
                    released.Add(frame);
                }
            }

            Assert.That(released, Is.EqualTo(_afterEachDelay));
        }

        [Test]
        public void NoCooldownAndNoDelayFiresEveryFrame()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 0f), _owner);

            Assert.That(HoldTrigger(emitter, 4), Is.EqualTo(_everyFrame));
        }

        [Test]
        public void TheCooldownHoldsAtSixtyFramesASecond()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 0.8f), _owner);
            var fired = new List<int>();
            var spawned = new List<Projectile>();

            for (var frame = 0; frame < 120; frame++)
            {
                var before = spawned.Count;
                emitter.Tick(1f / 60f, true, Vector3.Zero, Vector3.UnitZ, spawned);
                if (spawned.Count > before)
                {
                    fired.Add(frame);
                }
            }

            Assert.That(fired, Is.EqualTo(_every48thFrame), "0.8 s is 48 frames");
        }

        [Test]
        public void CancelDropsTheShotsNotYetOutAndKeepsTheCooldown()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Pod, delay: 0.5f, cooldown: 1f), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
            emitter.Cancel();
            emitter.Tick(_dt, false, Vector3.Zero, Vector3.UnitZ, spawned);
            emitter.Tick(_dt, false, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.That(spawned, Is.Empty);
            Assert.That(emitter.IsPending, Is.False);
            Assert.That(emitter.CooldownRemaining, Is.EqualTo(0.5f));
            Assert.That(emitter.IsReady, Is.False);
        }

        [Test]
        public void APatternWrittenOnlyInJsonFiresAndFlies()
        {
            var shot = ShotPatternJson.Parse(
                "{ \"kind\": \"homing\", \"count\": 2, \"spread\": 90, \"speed\": 10, \"turnRate\": 360, \"lifetime\": 3, "
                + "\"damage\": 12, \"downPower\": 4, \"cooldown\": 0.5, \"radius\": 0.25 }",
                "curl.json");
            var emitter = new ShotEmitter(shot, _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.That(spawned, Has.Count.EqualTo(2));
            AssertNear(spawned[0].Direction, Yawed(-45f));
            AssertNear(spawned[1].Direction, Yawed(45f));

            var target = new BodyCapsule(1, new Vector3(0f, -1f, 6f), new Vector3(0f, 1f, 6f), 0.5f);
            var hits = 0;
            for (var frame = 0; frame < 40; frame++)
            {
                foreach (var projectile in spawned)
                {
                    projectile.Advance(0.05f, target);
                    if (projectile.TryHit(target, out var hit))
                    {
                        hits++;
                        Assert.That(hit.Damage, Is.EqualTo(12));
                        Assert.That(hit.DownPower, Is.EqualTo(4f));
                    }
                }
            }

            Assert.That(hits, Is.EqualTo(2), "both curl in from the sides to the target ahead");
        }

        [Test]
        public void AWeaponItemFiresTheShotOfItsPart()
        {
            var shot = new ShotPatternSpec(ShotKind.Straight, count: 3, spread: 30f);
            var gun = new ItemSpec("4d5e6f7a-8b9c-4d0e-9f1a-2b3c4d5e6f7a", parts: new IItemPart[] { new ShotPatternPart(shot) });
            var emitter = new ShotEmitter(ShotPatternPart.ShotOf(gun), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.That(spawned, Has.Count.EqualTo(3));
            Assert.That(spawned[0].Spec, Is.SameAs(shot));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight), _owner);

            Assert.Throws<ArgumentNullException>(() => new ShotEmitter(null, _owner));
            Assert.Throws<ArgumentNullException>(() => emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => emitter.Tick(-_dt, true, Vector3.Zero, Vector3.UnitZ, new List<Projectile>()));
            Assert.Throws<ArgumentException>(() => emitter.Tick(_dt, true, Vector3.Zero, Vector3.Zero, new List<Projectile>()));
            Assert.Throws<ArgumentNullException>(() => ShotEmitter.DirectionOf(null, Vector3.UnitZ, 0));
        }

        [Test]
        public void ABurstLetsOutEachVolleyAfterTheInterval()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, count: 2, spread: 10f, cooldown: 10f, burst: 3, burstInterval: 2 * _dt), _owner);
            var spawned = new List<Projectile>();
            var volleys = new List<int>();

            for (var frame = 0; frame < 8; frame++)
            {
                var before = emitter.ReleaseCount;
                emitter.Tick(_dt, frame == 0, Vector3.Zero, Vector3.UnitZ, spawned);
                if (emitter.ReleaseCount != before)
                {
                    volleys.Add(frame);
                }
            }

            Assert.That(volleys, Is.EqualTo(_everyOtherFrame));
            Assert.That(spawned, Has.Count.EqualTo(6));
            Assert.That(emitter.IsPending, Is.False);
            Assert.That(emitter.VolleysLeft, Is.EqualTo(0));
        }

        [Test]
        public void ABurstIsPendingUntilItsLastVolley()
        {
            var emitter = new ShotEmitter(new ShotPatternSpec(ShotKind.Straight, cooldown: 0f, burst: 2, burstInterval: _dt), _owner);
            var spawned = new List<Projectile>();

            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.That(emitter.IsPending, Is.True);
            Assert.That(emitter.IsReady, Is.False, "a new pull waits for the burst to finish");
            Assert.That(emitter.VolleysLeft, Is.EqualTo(1));

            emitter.Cancel();
            Assert.That(emitter.VolleysLeft, Is.EqualTo(0));
            Assert.That(emitter.IsPending, Is.False);
        }

        [Test]
        public void LoadChangesTheNextShotButNotWhileOneIsGoingOut()
        {
            var ground = new ShotPatternSpec(ShotKind.Straight, cooldown: 1f, delay: _dt);
            var air = new ShotPatternSpec(ShotKind.Straight, damage: 99, cooldown: 1f);
            var emitter = new ShotEmitter(ground, _owner);
            var spawned = new List<Projectile>();

            emitter.Load(air);
            Assert.That(emitter.Spec, Is.SameAs(air));
            emitter.Load(ground);
            emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);

            Assert.Throws<InvalidOperationException>(() => emitter.Load(air));
            Assert.Throws<ArgumentNullException>(() => emitter.Load(null));
        }

        [Test]
        public void YawAndPitchTurnTheLaunchAwayFromTheAim()
        {
            var right = new ShotPatternSpec(ShotKind.Straight, yaw: 90f);
            var up = new ShotPatternSpec(ShotKind.Straight, pitch: 90f);
            var fanned = new ShotPatternSpec(ShotKind.Straight, count: 2, spread: 20f, yaw: 30f);

            AssertNear(ShotEmitter.DirectionOf(right, Vector3.UnitZ, 0), Vector3.UnitX);
            AssertNear(ShotEmitter.DirectionOf(up, Vector3.UnitZ, 0), Vector3.UnitY);
            AssertNear(ShotEmitter.DirectionOf(fanned, Vector3.UnitZ, 0), Yawed(20f));
            AssertNear(ShotEmitter.DirectionOf(fanned, Vector3.UnitZ, 1), Yawed(40f));
            AssertNear(ShotEmitter.DirectionOf(up, Vector3.UnitY, 0), Vector3.UnitY);
        }

        private static List<int> HoldTrigger(ShotEmitter emitter, int frames)
        {
            var fired = new List<int>();
            var spawned = new List<Projectile>();
            for (var frame = 0; frame < frames; frame++)
            {
                var before = spawned.Count;
                emitter.Tick(_dt, true, Vector3.Zero, Vector3.UnitZ, spawned);
                if (spawned.Count > before)
                {
                    fired.Add(frame);
                }
            }

            return fired;
        }

        private static Vector3 Yawed(float degrees)
        {
            var radians = degrees * Math.PI / 180.0;
            return new Vector3((float)Math.Sin(radians), 0f, (float)Math.Cos(radians));
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance));
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance));
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance));
        }
    }
}
