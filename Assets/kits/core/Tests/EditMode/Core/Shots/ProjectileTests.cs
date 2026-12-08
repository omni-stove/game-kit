using System;
using System.Numerics;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ProjectileTests
    {
        private const float _tolerance = 1e-4f;
        private const int _owner = 1;
        private const int _enemy = 2;

        [Test]
        public void AStraightShotKeepsItsLineAndSpeed()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 1f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.25f, Body(new Vector3(5f, 0f, 5f)));

            AssertNear(shot.Position, new Vector3(0f, 0f, 2.5f));
            AssertNear(shot.PreviousPosition, Vector3.Zero);
            AssertNear(shot.Velocity, new Vector3(0f, 0f, 10f));
            Assert.That(shot.IsAlive, Is.True);
        }

        [Test]
        public void AShotEndsWhenItsLifetimeRunsOut()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 1f), _owner, Vector3.Zero, Vector3.UnitZ);

            for (var i = 0; i < 3; i++)
            {
                shot.Advance(0.25f);
            }

            Assert.That(shot.IsAlive, Is.True, "0.75 s of a 1 s lifetime");
            shot.Advance(0.25f);
            Assert.That(shot.IsAlive, Is.False);
            AssertNear(shot.Position, new Vector3(0f, 0f, 10f));

            shot.Advance(0.25f);
            AssertNear(shot.Position, new Vector3(0f, 0f, 10f), "a spent shot does not move");
        }

        [Test]
        public void TheLastStepOfTheLifetimeStillHits()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 1f), _owner, Vector3.Zero, Vector3.UnitZ);
            var target = Body(new Vector3(0f, 0f, 9f));

            for (var i = 0; i < 4; i++)
            {
                shot.Advance(0.25f);
            }

            Assert.That(shot.IsAlive, Is.False);
            Assert.That(shot.TryHit(target, out var hit), Is.True, "z 7.5 to 10 is within the 1 s lifetime");
            Assert.That(hit.TargetId, Is.EqualTo(_enemy));
            Assert.That(shot.TryHit(target, out _), Is.False, "a spent shot hits once");
        }

        [Test]
        public void TheLastStepIsGoneAfterTheNextAdvance()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 1f), _owner, Vector3.Zero, Vector3.UnitZ);

            for (var i = 0; i < 5; i++)
            {
                shot.Advance(0.25f);
            }

            Assert.That(shot.TryHit(Body(new Vector3(0f, 0f, 9f)), out _), Is.False);
        }

        [Test]
        public void TheDirectionIsMadeUnitLength()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f), _owner, Vector3.Zero, new Vector3(0f, 0f, 5f));

            AssertNear(shot.Direction, Vector3.UnitZ);
            AssertNear(shot.Velocity, new Vector3(0f, 0f, 10f));
        }

        [Test]
        public void AHomingShotTurnsNoMoreThanItsTurnRate()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 90f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f, Body(new Vector3(1000f, 0f, 0f)));

            var half = (float)Math.Sqrt(0.5);
            AssertNear(shot.Direction, new Vector3(half, 0f, half), "90 degrees a second for 0.5 s turns 45 degrees");
            AssertNear(shot.Position, new Vector3(half, 0f, half) * 5f);
            Assert.That(shot.Velocity.Length(), Is.EqualTo(10f).Within(_tolerance));
        }

        [Test]
        public void AHomingShotPointsStraightAtATargetWithinItsTurn()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 90f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f, Body(new Vector3(10f, 0f, 100f)));

            AssertNear(shot.Direction, Vector3.Normalize(new Vector3(10f, 0f, 100f)));
        }

        [Test]
        public void AHomingShotTurnsAroundToATargetBehindIt()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 90f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);
            var behind = Body(new Vector3(0f, 0f, -100f));

            shot.Advance(1f, behind);
            Assert.That(shot.Direction.Z, Is.EqualTo(0f).Within(_tolerance), "a quarter turn to the side after 1 s");
            Assert.That(shot.Direction.Y, Is.EqualTo(0f).Within(_tolerance), "it turns on the ground plane");

            shot.Advance(1f, behind);
            Assert.That(shot.Direction.Z, Is.LessThan(-0.9f));
        }

        [Test]
        public void AHomingShotWithoutATargetFliesStraight()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 90f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f);

            AssertNear(shot.Direction, Vector3.UnitZ);
            AssertNear(shot.Position, new Vector3(0f, 0f, 5f));
        }

        [Test]
        public void AHomingShotGoesStraightOnTheStepsItIsGivenNoTarget()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: 90f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);
            var aside = Body(new Vector3(1000f, 0f, 0f));

            shot.Advance(0.5f, aside);
            var turned = shot.Direction;
            var before = shot.Position;

            shot.Advance(0.5f);
            shot.Advance(0.5f);

            AssertNear(shot.Direction, turned, "the lock is off, so it keeps the heading it had");
            AssertNear(shot.Position, before + (turned * 10f), "1 s at 10 along that heading");

            shot.Advance(0.5f, aside);
            Assert.That(shot.Direction.X, Is.GreaterThan(turned.X + 0.1f), "it bends again once the target is given back");
        }

        [Test]
        public void APodGoesStraightOnTheStepsItIsGivenNoTarget()
        {
            var spec = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: float.PositiveInfinity, lifetime: 6f);
            var pod = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            pod.Advance(0.5f);

            AssertNear(pod.Direction, Vector3.UnitZ);
            AssertNear(pod.Position, new Vector3(0f, 0f, 2f));
            Assert.That(pod.IsBurst, Is.False);
        }

        [Test]
        public void AnInfiniteTurnRateFacesTheTargetInOneStep()
        {
            var spec = new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: float.PositiveInfinity, lifetime: 5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.1f, Body(new Vector3(0f, 0f, -100f)));

            AssertNear(shot.Direction, -Vector3.UnitZ, "a target straight behind is faced at once");
            AssertNear(shot.Position, new Vector3(0f, 0f, -1f));
            AssertNear(shot.Velocity, new Vector3(0f, 0f, -10f));

            shot.Advance(0.1f, Body(new Vector3(100f, 0f, -1f)));

            AssertNear(shot.Direction, Vector3.UnitX, "and faced again when it moves");
        }

        [Test]
        public void AnInfiniteTurnRateFacesTheTargetEvenOnAZeroLengthStep()
        {
            var spec = new ShotPatternSpec(ShotKind.Homing, speed: 10f, turnRate: float.PositiveInfinity, lifetime: 5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0f, Body(new Vector3(100f, 0f, 0f)));

            AssertNear(shot.Direction, Vector3.UnitX);
            AssertNear(shot.Position, Vector3.Zero);
        }

        [Test]
        public void APodWithAnInfiniteTurnRateFacesTheTargetInOneStep()
        {
            var spec = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: float.PositiveInfinity, lifetime: 6f, burstRadius: 0.5f);
            var pod = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitX);

            pod.Advance(0.25f, Body(new Vector3(0f, 0f, 100f)));

            AssertNear(pod.Direction, Vector3.UnitZ);
            AssertNear(pod.Position, new Vector3(0f, 0f, 1f));
        }

        [Test]
        public void AnArcShotFallsByItsGravity()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Arc, speed: 10f, gravity: 20f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.25f, Body(new Vector3(0f, 0f, 20f)));
            shot.Advance(0.25f, Body(new Vector3(0f, 0f, 20f)));

            AssertNear(shot.Position, new Vector3(0f, -2.5f, 5f), "0.5 * 20 * 0.5^2 down after 0.5 s");
            AssertNear(shot.Velocity, new Vector3(0f, -10f, 10f));
            AssertNear(shot.Direction, Vector3.Normalize(new Vector3(0f, -1f, 1f)));
        }

        [Test]
        public void AnArcLandsOnTheSamePointWhateverTheFrameLength()
        {
            var spec = new ShotPatternSpec(ShotKind.Arc, speed: 10f, gravity: 20f, lifetime: 5f);
            var aim = Vector3.Normalize(new Vector3(0f, 1f, 1f));
            var coarse = new Projectile(spec, _owner, Vector3.Zero, aim);
            var fine = new Projectile(spec, _owner, Vector3.Zero, aim);

            coarse.Advance(0.5f);
            for (var i = 0; i < 8; i++)
            {
                fine.Advance(0.0625f);
            }

            AssertNear(fine.Position, coarse.Position);
            var up = 10f * (float)Math.Sqrt(0.5);
            AssertNear(coarse.Position, new Vector3(0f, (up * 0.5f) - 2.5f, up * 0.5f));
        }

        [Test]
        public void APlacedShotStaysWhereItWasPutForItsLifetime()
        {
            var spec = new ShotPatternSpec(ShotKind.Placed, speed: 30f, lifetime: 2f);
            var mine = new Projectile(spec, _owner, new Vector3(3f, 0f, 4f), Vector3.UnitZ);

            for (var i = 0; i < 7; i++)
            {
                mine.Advance(0.25f, Body(new Vector3(10f, 0f, 10f)));
            }

            AssertNear(mine.Position, new Vector3(3f, 0f, 4f));
            Assert.That(mine.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(mine.IsAlive, Is.True, "1.75 s of a 2 s lifetime");

            mine.Advance(0.25f);
            Assert.That(mine.IsAlive, Is.False);
        }

        [Test]
        public void APodClosesInAndBurstsNearTheTarget()
        {
            var spec = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: 90f, lifetime: 6f, damage: 40, downPower: 30f, radius: 0.2f, burstRadius: 1f);
            var pod = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var target = Body(new Vector3(0f, 0f, 10f));

            for (var i = 0; i < 8; i++)
            {
                pod.Advance(0.25f, target);
            }

            AssertNear(pod.Position, new Vector3(0f, 0f, 8f));
            Assert.That(pod.IsBurst, Is.False, "the surface is 1.5 away, more than the burst radius of 1");
            Assert.That(pod.TryHit(target, out _), Is.False, "a pod does not hit before it bursts");

            pod.Advance(0.25f, target);

            Assert.That(pod.IsBurst, Is.True);
            Assert.That(pod.HitRadius, Is.EqualTo(1f));
            Assert.That(pod.TryHit(target, out var hit), Is.True);
            Assert.That(hit.Damage, Is.EqualTo(40));
            Assert.That(hit.DownPower, Is.EqualTo(30f));
            Assert.That(pod.IsAlive, Is.False);
        }

        [Test]
        public void APodTurnsTowardTheTargetAtItsTurnRate()
        {
            var spec = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: 90f, lifetime: 6f);
            var pod = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitX);

            pod.Advance(0.5f, Body(new Vector3(0f, 0f, 100f)));

            var half = (float)Math.Sqrt(0.5);
            AssertNear(pod.Direction, new Vector3(half, 0f, half));
        }

        [Test]
        public void APodBurstsWhereItIsWhenItsLifetimeRunsOutAndThenEnds()
        {
            var spec = new ShotPatternSpec(ShotKind.Pod, speed: 4f, turnRate: 90f, lifetime: 1f, burstRadius: 3f);
            var hitting = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var missing = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var bystander = Body(new Vector3(2f, 0f, 4f));

            hitting.Advance(0.5f);
            missing.Advance(0.5f);
            Assert.That(hitting.IsBurst, Is.False);
            hitting.Advance(0.5f);
            missing.Advance(0.5f);

            Assert.That(hitting.IsBurst, Is.True);
            Assert.That(hitting.IsAlive, Is.True, "the burst stays for one step");
            AssertNear(hitting.Position, new Vector3(0f, 0f, 4f));
            Assert.That(hitting.TryHit(bystander, out _), Is.True, "the axis is 2 away, inside 3 + 0.5");

            missing.Advance(0.5f);
            Assert.That(missing.IsAlive, Is.False);
            Assert.That(missing.TryHit(bystander, out _), Is.False);
        }

        [Test]
        public void AHitGivesDamageAndDownPowerApartAndSpendsTheShot()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight, speed: 10f, damage: 25, downPower: 7.5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var target = Body(new Vector3(0f, 0f, 2f));

            shot.Advance(0.25f, target);

            Assert.That(shot.TryHit(target, out var hit), Is.True);
            Assert.That(hit.TargetId, Is.EqualTo(_enemy));
            Assert.That(hit.OwnerId, Is.EqualTo(_owner));
            Assert.That(hit.Damage, Is.EqualTo(25));
            Assert.That(hit.DownPower, Is.EqualTo(7.5f));
            Assert.That(shot.IsAlive, Is.False);
            Assert.That(shot.TryHit(target, out _), Is.False, "a spent shot hits once");
        }

        [Test]
        public void PeekFindsTheSameHitWithoutSpendingTheShot()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight, speed: 10f, damage: 25, downPower: 7.5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var target = Body(new Vector3(0f, 0f, 2f));

            shot.Advance(0.25f, target);

            Assert.That(shot.Peek(target, out var peeked), Is.True);
            Assert.That(shot.IsAlive, Is.True, "peeking leaves the shot flying");
            Assert.That(shot.Peek(target, out _), Is.True, "a peek can be repeated");
            Assert.That(shot.TryHit(target, out var hit), Is.True);
            Assert.That(hit.TargetId, Is.EqualTo(peeked.TargetId));
            Assert.That(hit.Damage, Is.EqualTo(peeked.Damage));
            AssertNear(hit.Point, peeked.Point);
            Assert.That(shot.Peek(target, out _), Is.False, "a spent shot shows no hit");
        }

        [Test]
        public void PeekSkipsTheOwnerAndAPodBeforeItBursts()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Placed), _owner, Vector3.Zero, Vector3.UnitZ);
            var pod = new Projectile(new ShotPatternSpec(ShotKind.Pod, speed: 1f, burstRadius: 0.1f), _owner, Vector3.Zero, Vector3.UnitZ);

            Assert.That(shot.Peek(new BodyCapsule(_owner, new Vector3(0f, -1f, 0f), new Vector3(0f, 1f, 0f), 0.5f), out _), Is.False);
            Assert.That(pod.Peek(Body(Vector3.Zero), out _), Is.False);
        }

        [Test]
        public void AShotDoesNotHitItsOwner()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Placed), _owner, Vector3.Zero, Vector3.UnitZ);

            Assert.That(shot.TryHit(new BodyCapsule(_owner, new Vector3(0f, -1f, 0f), new Vector3(0f, 1f, 0f), 0.5f), out _), Is.False);
            Assert.That(shot.IsAlive, Is.True);
        }

        [Test]
        public void AFastShotHitsABodyItPassedThroughInOneStep()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight, speed: 100f, radius: 0.1f);
            var through = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            var beside = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            through.Advance(0.1f);
            beside.Advance(0.1f);

            Assert.That(through.Position.Z, Is.EqualTo(10f).Within(_tolerance));
            Assert.That(through.TryHit(Body(new Vector3(0f, 0f, 5f), 0.3f), out var hit), Is.True);
            AssertNear(hit.Point, new Vector3(0f, 0f, 5f));
            Assert.That(beside.TryHit(Body(new Vector3(2f, 0f, 5f), 0.3f), out _), Is.False);
        }

        [Test]
        public void TheShotRadiusDecidesTheOverlap()
        {
            var body = Body(Vector3.Zero, 0.5f);

            var small = new Projectile(new ShotPatternSpec(ShotKind.Placed, radius: 0.4f), _owner, new Vector3(1f, 0f, 0f), Vector3.UnitZ);
            var large = new Projectile(new ShotPatternSpec(ShotKind.Placed, radius: 0.6f), _owner, new Vector3(1f, 0f, 0f), Vector3.UnitZ);

            Assert.That(small.TryHit(body, out _), Is.False, "0.4 + 0.5 is short of 1");
            Assert.That(large.TryHit(body, out _), Is.True, "0.6 + 0.5 reaches 1");
        }

        [Test]
        public void TheCapsuleLengthCounts()
        {
            var body = new BodyCapsule(_enemy, new Vector3(0f, 0f, 0f), new Vector3(0f, 3f, 0f), 0.5f);

            var high = new Projectile(new ShotPatternSpec(ShotKind.Placed, radius: 0.2f), _owner, new Vector3(0.6f, 2.5f, 0f), Vector3.UnitZ);
            var over = new Projectile(new ShotPatternSpec(ShotKind.Placed, radius: 0.2f), _owner, new Vector3(0f, 3.8f, 0f), Vector3.UnitZ);

            Assert.That(high.TryHit(body, out _), Is.True);
            Assert.That(over.TryHit(body, out _), Is.False);
        }

        [Test]
        public void AnExpiredShotNeitherMovesNorHits()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Expire();
            shot.Advance(0.5f);

            Assert.That(shot.IsAlive, Is.False);
            Assert.That(shot.Position, Is.EqualTo(Vector3.Zero));
            Assert.That(shot.TryHit(Body(Vector3.Zero), out _), Is.False);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var spec = new ShotPatternSpec(ShotKind.Straight);

            Assert.Throws<ArgumentNullException>(() => new Projectile(null, _owner, Vector3.Zero, Vector3.UnitZ));
            Assert.Throws<ArgumentException>(() => new Projectile(spec, _owner, Vector3.Zero, Vector3.Zero));
            Assert.Throws<ArgumentException>(() => new Projectile(spec, _owner, new Vector3(float.NaN, 0f, 0f), Vector3.UnitZ));
            Assert.Throws<ArgumentException>(() => new Projectile(spec, _owner, Vector3.Zero, new Vector3(float.PositiveInfinity, 0f, 0f)));

            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);
            Assert.Throws<ArgumentOutOfRangeException>(() => shot.Advance(-0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => shot.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => shot.Advance(float.PositiveInfinity));
        }

        [Test]
        public void AShotGoesOnToItsNextStageWhereItsLifetimeRunsOut()
        {
            var last = new ShotPatternSpec(ShotKind.Straight, speed: 2f, lifetime: 1f, damage: 5, radius: 0.6f);
            var first = new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, damage: 30, then: last);
            var shot = new Projectile(first, _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.25f);
            shot.Advance(0.25f);

            Assert.That(shot.IsAlive, Is.True);
            Assert.That(shot.Spec, Is.SameAs(last));
            Assert.That(shot.Age, Is.EqualTo(0f));
            AssertNear(shot.Position, new Vector3(0f, 0f, 5f));
            AssertNear(shot.Velocity, new Vector3(0f, 0f, 2f), "the next stage flies at its own speed along the same line");
            Assert.That(shot.HitRadius, Is.EqualTo(0.6f));

            shot.Advance(0.5f);
            AssertNear(shot.Position, new Vector3(0f, 0f, 6f));
            Assert.That(shot.TryHit(Body(new Vector3(0f, 0f, 6.5f)), out var hit), Is.True);
            Assert.That(hit.Damage, Is.EqualTo(5), "the stage it is in decides the damage");
        }

        [Test]
        public void TheLastStageEndsTheShot()
        {
            var last = new ShotPatternSpec(ShotKind.Straight, speed: 2f, lifetime: 0.5f);
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, then: last), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f);
            Assert.That(shot.IsAlive, Is.True);
            shot.Advance(0.5f);
            Assert.That(shot.IsAlive, Is.False);
        }

        [Test]
        public void ASlowStageWithAnInstantTurnAimsAgainBeforeTheNextStage()
        {
            var dash = new ShotPatternSpec(ShotKind.Straight, speed: 40f, lifetime: 2f);
            var hover = new ShotPatternSpec(ShotKind.Homing, speed: 0.2f, turnRate: float.PositiveInfinity, lifetime: 0.1f, then: dash);
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.1f, then: hover), _owner, Vector3.Zero, Vector3.UnitX);
            var target = Body(new Vector3(1f, 0f, 20f));

            shot.Advance(0.1f, target);
            shot.Advance(0.1f, target);

            Assert.That(shot.Spec, Is.SameAs(dash));
            Assert.That(shot.Direction.Z, Is.GreaterThan(0.99f), "it turned toward the target while hovering");
        }

        [Test]
        public void ASplitTurnLimitsLeftRightAndUpDownApart()
        {
            var spec = new ShotPatternSpec(ShotKind.Homing, speed: 1f, turnRate: 10f, verticalTurnRate: 40f, lifetime: 5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(1f, Body(new Vector3(100f, 100f, 0.0001f)));

            var yaw = Math.Atan2(shot.Direction.X, shot.Direction.Z) * 180.0 / Math.PI;
            var pitch = Math.Asin(shot.Direction.Y) * 180.0 / Math.PI;
            Assert.That(yaw, Is.EqualTo(10.0).Within(1e-3), "left and right by turnRate");
            Assert.That(pitch, Is.EqualTo(40.0).Within(1e-3), "up and down by verticalTurnRate");
        }

        [Test]
        public void AShotWithOnlyAnUpDownTurnKeepsItsHeading()
        {
            var spec = new ShotPatternSpec(ShotKind.Homing, speed: 1f, verticalTurnRate: float.PositiveInfinity, lifetime: 5f);
            var shot = new Projectile(spec, _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.1f, Body(new Vector3(10f, 10f, 10f)));

            Assert.That(shot.Direction.X, Is.EqualTo(0f).Within(_tolerance), "no left-right turn");
            Assert.That(shot.Direction.Y, Is.GreaterThan(0.5f), "it rose toward the target's height");
        }

        [Test]
        public void AShotThatLingersStaysWhereItsLifetimeRanOutAndStillHits()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, linger: 0.5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f);

            Assert.That(shot.IsAlive, Is.True);
            Assert.That(shot.IsLingering, Is.True);
            AssertNear(shot.Velocity, Vector3.Zero);

            shot.Advance(0.25f);
            AssertNear(shot.Position, new Vector3(0f, 0f, 5f), "it does not move while it lingers");
            Assert.That(shot.TryHit(Body(new Vector3(0f, 0f, 5.5f)), out _), Is.True);
            Assert.That(shot.IsAlive, Is.False, "a hit spends it as usual");
        }

        [Test]
        public void ALingeringShotEndsWhenItsLingerRunsOut()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, linger: 0.5f), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f);
            shot.Advance(0.25f);
            Assert.That(shot.IsAlive, Is.True);
            shot.Advance(0.25f);

            Assert.That(shot.IsAlive, Is.False);
            Assert.That(shot.IsLingering, Is.False);
            Assert.That(shot.Peek(Body(new Vector3(0f, 0f, 5f)), out _), Is.False);
        }

        [Test]
        public void TheStageAShotStopsInDecidesHowLongItLingers()
        {
            var last = new ShotPatternSpec(ShotKind.Straight, speed: 1f, lifetime: 1f, linger: 2f);
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 0.5f, linger: 0.1f, then: last), _owner, Vector3.Zero, Vector3.UnitZ);

            shot.Advance(0.5f);
            Assert.That(shot.IsLingering, Is.False, "an earlier stage goes on to the next instead of lingering");

            shot.Advance(1f);
            Assert.That(shot.LingerRemaining, Is.EqualTo(2f));
        }

        [Test]
        public void AStuckShotLingersWhereItStuck()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 5f, linger: 0.5f), _owner, Vector3.Zero, Vector3.UnitZ);
            shot.Advance(0.25f);

            shot.Stick(new Vector3(0f, 0f, 2f));

            Assert.That(shot.IsLingering, Is.True);
            AssertNear(shot.Position, new Vector3(0f, 0f, 2f));
            AssertNear(shot.PreviousPosition, new Vector3(0f, 0f, 2f), "the path through the wall does not hit");
            Assert.That(shot.TryHit(Body(new Vector3(0f, 0f, 2.5f)), out _), Is.True);
        }

        [Test]
        public void AStuckShotWithoutLingerIsGone()
        {
            var shot = new Projectile(new ShotPatternSpec(ShotKind.Straight, speed: 10f, lifetime: 5f), _owner, Vector3.Zero, Vector3.UnitZ);
            shot.Advance(0.25f);

            shot.Stick(new Vector3(0f, 0f, 2f));

            Assert.That(shot.IsAlive, Is.False);
            Assert.That(shot.Peek(Body(new Vector3(0f, 0f, 2f)), out _), Is.False);
        }

        private static BodyCapsule Body(Vector3 center, float radius = 0.5f)
        {
            return new BodyCapsule(_enemy, center - Vector3.UnitY, center + Vector3.UnitY, radius);
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, string message = "")
        {
            Assert.That(actual.X, Is.EqualTo(expected.X).Within(_tolerance), message);
            Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(_tolerance), message);
            Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(_tolerance), message);
        }
    }
}
