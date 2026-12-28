using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace GameKit.Samples.Arena.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Samples.Arena.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class LockOnBrainTests
    {
        private const float _frame = 1f / 60f;

        // 木は既定で 10 回/秒なので、この刻みで Think すると 1 回ごとに木が 1 度回る。
        private const float _treeStep = 0.1f;

        private const int _nearId = 2;
        private const int _farId = 3;

        private static readonly string[] _conditionKeys = { "inRange", "incoming", "inSight" };
        private static readonly string[] _actionKeys = { "approach", "retreat", "strafe", "cover", "evade", "fire", "hold" };
        private static readonly string[] _defaultSlotIds = { "gun", "bomb", "pod" };
        private static readonly string[] _laserMissile = { "laser", "missile" };
        private static readonly string[] _gunBlank = { "gun", " " };
        private static readonly string[] _gunNull = { "gun", null };
        private static readonly string[] _gunGun = { "gun", "gun" };
        private static readonly string[] _laserOnly = { "laser" };

        [Test]
        public void TheLockOnTypesLiveInTheArenaAssemblyAndNotInCore()
        {
            var arena = typeof(Brain).Assembly;

            Assert.That(typeof(LockOnBrain).Assembly, Is.SameAs(arena));
            Assert.That(typeof(ILockOnView).Assembly, Is.SameAs(arena));
            Assert.That(typeof(LockOnSelf).Assembly, Is.SameAs(arena));
            Assert.That(typeof(LockOnFoe).Assembly, Is.SameAs(arena));
            Assert.That(typeof(LockOnWeapon).Assembly, Is.SameAs(arena));
            Assert.That(typeof(LockOnIntent).Assembly, Is.SameAs(arena));
            Assert.That(arena, Is.Not.SameAs(typeof(BehaviorTree).Assembly));
            Assert.That(typeof(LockOnBrain).Namespace, Is.EqualTo("GameKit.Samples.Arena.Core"));
        }

        [Test]
        public void TheDefaultTreesPassTheCheck()
        {
            foreach (var tree in LockOnBrain.DefaultTrees)
            {
                Assert.DoesNotThrow(() => LockOnBrain.DefaultVocabulary.Check(tree), tree.Id);
            }
        }

        [Test]
        public void TheDefaultTreesAreTheBrawlerAndTheSkirmisher()
        {
            var ids = new List<string>();
            foreach (var tree in LockOnBrain.DefaultTrees)
            {
                ids.Add(tree.Id);
            }

            Assert.That(ids, Is.EqualTo(new[] { LockOnBrain.BrawlerId, LockOnBrain.SkirmisherId }));
            Assert.That(ids, Does.Contain(LockOnBrain.DefaultTreeId));
        }

        [Test]
        public void TheVocabularyListsEveryKeyInOrder()
        {
            var vocabulary = LockOnBrain.DefaultVocabulary;

            Assert.That(vocabulary.ConditionKeys, Is.EqualTo(_conditionKeys));
            Assert.That(vocabulary.ActionKeys, Is.EqualTo(_actionKeys));
            Assert.That(LockOnBrain.DefaultWeaponSlotIds, Is.EqualTo(_defaultSlotIds));
        }

        [Test]
        public void UnknownKeysAndArgsAreAllListed()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(LockOnBrain.Strafe, Args(Number("height", 2f))),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("unknown condition 'seesPlayer'"));
            Assert.That(e.Message, Does.Contain("'strafe' has no arg 'height'"));
            Assert.That(e.Message, Does.Contain("unknown action 'fly'"));
        }

        [Test]
        public void TheRefusalNamesTheTreeTheSubjectAndEveryKnownKey()
        {
            var root = BehaviorNodeSpec.Sequence(new[]
            {
                BehaviorNodeSpec.Condition("seesPlayer"),
                BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, "frame"))),
                BehaviorNodeSpec.Action(LockOnBrain.Cover, Args(Number(LockOnBrain.MarginArg, -1f))),
                BehaviorNodeSpec.Action(LockOnBrain.Evade, Args(Number("height", 2f))),
                BehaviorNodeSpec.Action("fly"),
            });

            var e = Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.StartWith(
                "behavior tree 't' cannot drive a lock-on fighter: "
                + "unknown condition 'seesPlayer' (known: inRange, incoming, inSight); "
                + "'fire' arg 'slot' must be one of gun, bomb, pod, but is \"frame\"; "
                + "'cover' arg 'margin' must be 0 or more, but is -1; "
                + "'evade' has no arg 'height'; "
                + "unknown action 'fly' (known: approach, retreat, strafe, cover, evade, fire, hold)"));
        }

        [TestCase("frame")]
        [TestCase("Gun")]
        [TestCase("")]
        public void ASlotThatDoesNotShootIsRefused(string slot)
        {
            var root = BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, slot)));

            var e = Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("must be one of gun, bomb, pod"));
        }

        [Test]
        public void ASlotWrittenAsANumberIsRefused()
        {
            var root = BehaviorNodeSpec.Condition(LockOnBrain.InRange, Args(Number(LockOnBrain.SlotArg, 1f)));

            Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", root)));
        }

        [Test]
        public void TheWeaponSlotsComeFromTheGivenIds()
        {
            var vocabulary = LockOnBrain.VocabularyOf(_laserMissile);
            var laser = BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, "laser")));
            var gun = BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, "gun")));

            Assert.DoesNotThrow(() => vocabulary.Check(new BehaviorTreeSpec("t", laser)));
            var e = Assert.Throws<ArgumentException>(() => vocabulary.Check(new BehaviorTreeSpec("t", gun)));
            Assert.That(e.Message, Does.Contain("must be one of laser, missile"));
        }

        [Test]
        public void WeaponSlotIdsMustNameAtLeastOneSlotAndNoBlankOne()
        {
            Assert.Throws<ArgumentNullException>(() => LockOnBrain.VocabularyOf(null));
            Assert.Throws<ArgumentException>(() => LockOnBrain.VocabularyOf(Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() => LockOnBrain.VocabularyOf(_gunBlank));
            Assert.Throws<ArgumentException>(() => LockOnBrain.VocabularyOf(_gunNull));
            Assert.Throws<ArgumentException>(() => LockOnBrain.VocabularyOf(_gunGun));
        }

        [TestCase(LockOnBrain.InRange, LockOnBrain.FractionArg, 0f)]
        [TestCase(LockOnBrain.InRange, LockOnBrain.FractionArg, -0.5f)]
        [TestCase(LockOnBrain.Incoming, LockOnBrain.SecondsArg, 0f)]
        [TestCase(LockOnBrain.Incoming, LockOnBrain.SecondsArg, float.PositiveInfinity)]
        public void ANonPositiveNumberIsRefused(string key, string arg, float value)
        {
            var root = BehaviorNodeSpec.Condition(key, Args(Number(arg, value)));

            var e = Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", root)));

            Assert.That(e.Message, Does.Contain("must be positive"));
        }

        [Test]
        public void AMarginMayBeZeroButNotNegative()
        {
            var zero = BehaviorNodeSpec.Action(LockOnBrain.Cover, Args(Number(LockOnBrain.MarginArg, 0f)));
            var negative = BehaviorNodeSpec.Condition(LockOnBrain.Incoming, Args(Number(LockOnBrain.MarginArg, -1f)));

            Assert.DoesNotThrow(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", zero)));
            var e = Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(new BehaviorTreeSpec("t", negative)));
            Assert.That(e.Message, Does.Contain("must be 0 or more"));
        }

        [Test]
        public void ABrainNeedsAViewAndATreeItsVocabularyAccepts()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            var hold = new BehaviorTreeSpec("t", BehaviorNodeSpec.Action(LockOnBrain.Hold));
            var laser = new BehaviorTreeSpec("t", BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, "laser"))));

            Assert.Throws<ArgumentNullException>(() => new LockOnBrain(null, hold, 1));
            Assert.Throws<ArgumentNullException>(() => new LockOnBrain(view, null, 1));
            var e = Assert.Throws<ArgumentException>(() => new LockOnBrain(view, laser, 1));
            Assert.That(e.Message, Does.Contain("must be one of gun, bomb, pod"));
            Assert.That(new LockOnBrain(view, laser, 1, _laserOnly).Tree.Spec, Is.SameAs(laser));
        }

        [Test]
        public void ItDoesNothingOutOfPlayAndRefusesABadStep()
        {
            var view = new FakeLockOnView(Vector3.Zero) { IsInPlay = false };
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, 1f, 10f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Approach)), 1);

            var intent = brain.Think(1f);

            Assert.That(intent.Move, Is.EqualTo(Vector3.Zero));
            Assert.That(intent.FireSlotId, Is.Null);
            Assert.That(brain.Tree.TickCount, Is.EqualTo(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => brain.Think(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => brain.Think(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => brain.Think(float.PositiveInfinity));
        }

        [Test]
        public void WithNoFoeItStaysStill()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.ArmAll();
            var brain = new LockOnBrain(view, LockOnBrain.DefaultTrees[1], 1);

            for (var i = 0; i < 30; i++)
            {
                var intent = brain.Think(_treeStep);
                Assert.That(intent.Move, Is.EqualTo(Vector3.Zero));
                Assert.That(intent.FireSlotId, Is.Null);
            }
        }

        [Test]
        public void OutOfRangeItWalksStraightTowardTheFoeAndStopsOnceItCanReach()
        {
            // 70 離すと、銃の届く距離 (60.3) の外から始まる。
            var view = new FakeLockOnView(new Vector3(0f, 0f, -35f));
            view.SetWeapon(LockOnBrain.GunSlotId, FakeLockOnView.Gun);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 35f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[]
                {
                    BehaviorNodeSpec.Condition(LockOnBrain.InRange, Args(Text(LockOnBrain.SlotArg, LockOnBrain.GunSlotId))),
                    BehaviorNodeSpec.Action(LockOnBrain.Hold),
                }),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            })), 1);
            var reach = ShotReach.Of(FakeLockOnView.Gun, FakeLockOnView.AimHeight);
            Assert.That(DistanceTo(view, 0), Is.GreaterThan(reach));

            Run(view, brain, 1f);

            Assert.That(DistanceTo(view, 0), Is.LessThan(65f), "it closed in at walking speed");
            Assert.That(view.Position.X, Is.EqualTo(0f).Within(1e-3f), "straight at the foe");

            Run(view, brain, 5f);

            Assert.That(DistanceTo(view, 0), Is.InRange(reach - 1f, reach), "it stopped just inside its reach");
        }

        [TestCase(-20f, false)]
        [TestCase(15f, true)]
        public void TheReachFollowsTheMuzzleHeightAboveTheFloorNotTheWorldY(float y, bool airborne)
        {
            var view = new FakeLockOnView(new Vector3(0f, y, 0f)) { IsAirborne = airborne, FloorY = y };
            view.SetWeapon(LockOnBrain.BombSlotId, FakeLockOnView.Bomb);
            var reach = ShotReach.Of(FakeLockOnView.Bomb, FakeLockOnView.AimHeight);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, y + FakeLockOnView.AimHeight, reach - 1f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[]
                {
                    BehaviorNodeSpec.Condition(LockOnBrain.InRange, Args(Text(LockOnBrain.SlotArg, LockOnBrain.BombSlotId))),
                    BehaviorNodeSpec.Action(LockOnBrain.Hold),
                }),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            })), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Move, Is.EqualTo(Vector3.Zero), "inside its reach it holds");
        }

        [Test]
        public void InTheAirTheReachIsMeasuredFromTheFloorSoAFarFoeIsInRange()
        {
            var view = new FakeLockOnView(new Vector3(0f, 3f, 0f)) { IsAirborne = true, FloorY = 0f };
            view.SetWeapon(LockOnBrain.BombSlotId, FakeLockOnView.Bomb);
            var groundReach = ShotReach.Of(FakeLockOnView.Bomb, FakeLockOnView.AimHeight);
            var airReach = ShotReach.Of(FakeLockOnView.Bomb, 3f + FakeLockOnView.AimHeight);
            Assert.That(airReach, Is.GreaterThan(groundReach + 2f));
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, 3f + FakeLockOnView.AimHeight, airReach - 1f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[]
                {
                    BehaviorNodeSpec.Condition(LockOnBrain.InRange, Args(Text(LockOnBrain.SlotArg, LockOnBrain.BombSlotId))),
                    BehaviorNodeSpec.Action(LockOnBrain.Hold),
                }),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            })), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Move, Is.EqualTo(Vector3.Zero), "in the air the foe is within its reach");
        }

        [Test]
        public void WithTwoFoesItApproachesTheNearerOne()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_farId, new Vector3(0f, FakeLockOnView.AimHeight, -20f)));
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(10f, FakeLockOnView.AimHeight, 0f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Approach)), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Move.X, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(intent.Move.Z, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(brain.TryGetFocus(out var focus), Is.True);
            Assert.That(focus.Id, Is.EqualTo(_nearId));

            view.Step(intent, _treeStep);
            Run(view, brain, 1f);

            Assert.That(DistanceTo(view, 1), Is.LessThan(10f - 5f), "it walked toward the nearer foe");
            Assert.That(DistanceTo(view, 0), Is.GreaterThan(20f), "and away from the farther one");
        }

        [Test]
        public void ALockedFoeIsFocusedEvenWhenAnotherIsNearer()
        {
            var view = new FakeLockOnView(Vector3.Zero) { TargetId = _farId };
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(10f, FakeLockOnView.AimHeight, 0f)));
            view.FoeList.Add(new LockOnFoe(_farId, new Vector3(0f, FakeLockOnView.AimHeight, -20f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Approach)), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Move.X, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(intent.Move.Z, Is.EqualTo(-1f).Within(1e-5f));
        }

        [Test]
        public void ALockOnAFoeThatIsNotListedFallsBackToTheNearest()
        {
            var view = new FakeLockOnView(Vector3.Zero) { TargetId = 9 };
            view.FoeList.Add(new LockOnFoe(_farId, new Vector3(0f, FakeLockOnView.AimHeight, -20f)));
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(10f, FakeLockOnView.AimHeight, 0f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Approach)), 1);

            Assert.That(brain.TryGetFocus(out var focus), Is.True);
            Assert.That(focus.Id, Is.EqualTo(_nearId));
        }

        [Test]
        public void RetreatWalksStraightAwayFromTheFocus()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Retreat)), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Move.Z, Is.EqualTo(-1f).Within(1e-5f));
        }

        [Test]
        public void ItFiresOnlyAtALockedFoeWithAReadyWeapon()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.SetWeapon(LockOnBrain.GunSlotId, FakeLockOnView.Gun);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, LockOnBrain.GunSlotId)))), 1);

            Assert.That(brain.Think(_treeStep).FireSlotId, Is.Null, "not locked yet");

            view.TargetId = _nearId;
            Assert.That(brain.Think(_treeStep).FireSlotId, Is.EqualTo(LockOnBrain.GunSlotId));
            Assert.That(brain.Think(0f).FireSlotId, Is.Null, "a shot is asked for only on the think the tree chose it");

            view.SetWeapon(LockOnBrain.GunSlotId, FakeLockOnView.Gun, false);
            Assert.That(brain.Think(_treeStep).FireSlotId, Is.Null, "the gun is cooling down");

            view.SetWeapon(LockOnBrain.GunSlotId, FakeLockOnView.Gun);
            view.IsDowned = true;
            Assert.That(brain.Think(_treeStep).FireSlotId, Is.Null, "downed");
        }

        [Test]
        public void ItDoesNotFireASlotThatIsNotEquipped()
        {
            var view = new FakeLockOnView(Vector3.Zero) { TargetId = _nearId };
            view.SetWeapon(LockOnBrain.GunSlotId, FakeLockOnView.Gun);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, LockOnBrain.PodSlotId)))), 1);

            Assert.That(brain.Think(_treeStep).FireSlotId, Is.Null);
        }

        [Test]
        public void AFireWithoutASlotUsesTheFirstWeaponSlot()
        {
            var view = new FakeLockOnView(Vector3.Zero) { TargetId = _nearId };
            view.SetWeapon("laser", FakeLockOnView.Gun);
            view.SetWeapon("missile", FakeLockOnView.Pod);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var slots = new[] { "laser", "missile" };

            var bare = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Fire)), 1, slots);
            var missile = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Fire, Args(Text(LockOnBrain.SlotArg, "missile")))), 1, slots);

            Assert.That(bare.Think(_treeStep).FireSlotId, Is.EqualTo("laser"));
            Assert.That(missile.Think(_treeStep).FireSlotId, Is.EqualTo("missile"));
        }

        [Test]
        public void InRangeMeasuresTheReachOfTheNamedSlotFromItsShot()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.ArmAll();
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 20f)));
            var gun = InRangeBrain(view, LockOnBrain.GunSlotId, 1f);
            var gunThird = InRangeBrain(view, LockOnBrain.GunSlotId, 0.3f);
            var bomb = InRangeBrain(view, LockOnBrain.BombSlotId, 1f);

            Assert.That(gun.Think(_treeStep).Move.Z, Is.EqualTo(0f), "20 is inside the gun's 60.3, so it holds");
            Assert.That(gunThird.Think(_treeStep).Move.Z, Is.EqualTo(1f).Within(1e-5f), "but outside 30% of it");
            Assert.That(bomb.Think(_treeStep).Move.Z, Is.EqualTo(1f).Within(1e-5f), "and outside the bomb's arc");
        }

        [Test]
        public void ItJumpsOutOfTheWayOfAShotComingAtIt()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, _nearId, new Vector3(0f, FakeLockOnView.AimHeight, 5f), new Vector3(0f, 0f, -1f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);

            var first = brain.Think(_treeStep);

            Assert.That(first.Jump, Is.True);
            Assert.That(first.Dash, Is.False);
            Assert.That(Math.Abs(first.Move.X), Is.EqualTo(1f).Within(1e-5f), "sideways off the shot's path");
            Assert.That(first.Move.Z, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(brain.Think(0f).Jump, Is.False, "the jump is let go for one think so the next one is a new press");
        }

        [Test]
        public void InTheAirItDashesAwayInstead()
        {
            var view = new FakeLockOnView(new Vector3(0f, 1f, 0f)) { IsAirborne = true, JumpsLeft = 1 };
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, _nearId, new Vector3(0f, 2f, 5f), new Vector3(0f, 0f, -1f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Dash, Is.True);
            Assert.That(intent.Jump, Is.False);
        }

        [Test]
        public void WithNothingLeftToDodgeWithTheEvadeFails()
        {
            var view = new FakeLockOnView(new Vector3(0f, 1f, 0f)) { IsAirborne = true, JumpsLeft = 0, AirDashesLeft = 0 };
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, _nearId, new Vector3(0f, 2f, 5f), new Vector3(0f, 0f, -1f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);

            var intent = brain.Think(_treeStep);

            Assert.That(intent.Jump || intent.Dash, Is.False);
            Assert.That(brain.Tree.LastStatus, Is.EqualTo(BehaviorStatus.Failure));
        }

        [Test]
        public void ItIgnoresItsOwnShotsAndShotsThatMiss()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, FakeLockOnView.SelfId, new Vector3(0f, FakeLockOnView.AimHeight, 5f), new Vector3(0f, 0f, -1f)));
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, _nearId, new Vector3(5f, FakeLockOnView.AimHeight, 5f), new Vector3(0f, 0f, -1f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);

            Assert.That(brain.Think(_treeStep).Jump, Is.False);
        }

        [Test]
        public void ItStaysOnTheFloorWhenNothingIsComing()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);

            Run(view, brain, 1f);

            Assert.That(view.Jumps, Is.EqualTo(0));
            Assert.That(view.Position.Y, Is.EqualTo(0f));
        }

        [Test]
        public void ItDodgesAShotThatWouldHaveHitIt()
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            view.ProjectileList.Add(new Projectile(FakeLockOnView.Gun, _nearId, new Vector3(0f, FakeLockOnView.AimHeight, 9f), new Vector3(0f, 0f, -1f)));
            var brain = new LockOnBrain(view, Tree(Evader()), 1);
            var highest = 0f;

            for (var i = 0; i < 30; i++)
            {
                view.Step(brain.Think(_frame), _frame);
                highest = Math.Max(highest, view.Position.Y);
            }

            Assert.That(view.Jumps, Is.GreaterThanOrEqualTo(1));
            Assert.That(highest, Is.GreaterThan(1f));
        }

        [Test]
        public void InSightIsFalseBehindAWall()
        {
            var view = new FakeLockOnView(new Vector3(0f, 0f, -5f));
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 5f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[] { BehaviorNodeSpec.Condition(LockOnBrain.InSight), BehaviorNodeSpec.Action(LockOnBrain.Retreat) }),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            })), 1);

            Assert.That(brain.Think(_treeStep).Move.Z, Is.EqualTo(-1f).Within(1e-5f), "in sight, so it retreats");

            view.ObstacleList.Add(Aabb3.FromCenter(new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 1f)));
            Assert.That(brain.Think(_treeStep).Move.Z, Is.EqualTo(1f).Within(1e-5f), "behind the wall, so it approaches");
        }

        [Test]
        public void ItGoesBehindAnObstacleOutOfTheFoesSight()
        {
            var view = new FakeLockOnView(new Vector3(0f, 0f, -5f), 10f, 10f);
            view.ObstacleList.Add(Aabb3.FromCenter(new Vector3(4f, 2f, 0f), new Vector3(2f, 4f, 2f)));
            var foe = new Vector3(0f, FakeLockOnView.AimHeight, 5f);
            view.FoeList.Add(new LockOnFoe(_nearId, foe));
            var brain = new LockOnBrain(view, Tree(Coverer()), 1);
            Assert.That(HasSight(view, foe), Is.True);

            Run(view, brain, 3f);

            // 敵 (0, 5) から箱の中心 (4, 0) を通した先で、箱の面から機体の半径 (0.5) と margin (0.75) の分だけ離れた所。
            var away = Vector2.Normalize(new Vector2(4f, -5f));
            var spot = new Vector2(4f, 0f) + (away * (Math.Abs(away.X) + Math.Abs(away.Y) + 0.5f + 0.75f));
            var at = new Vector2(view.Position.X, view.Position.Z);
            Assert.That(Vector2.Distance(at, spot), Is.LessThan(0.6f));
            Assert.That(HasSight(view, foe), Is.False);
        }

        [Test]
        public void TheArriveArgSetsHowNearTheCoverSpotCountsAsThere()
        {
            // 陰の位置は ItGoesBehindAnObstacleOutOfTheFoesSight と同じ。そこから 1 だけ外へ離れた所に立たせる。
            var away = Vector2.Normalize(new Vector2(4f, -5f));
            var spot = new Vector2(4f, 0f) + (away * (Math.Abs(away.X) + Math.Abs(away.Y) + 0.5f + 0.75f));
            var at = spot + away;

            LockOnBrain BrainAt(FakeLockOnView view, BehaviorArgs args)
            {
                view.ObstacleList.Add(Aabb3.FromCenter(new Vector3(4f, 2f, 0f), new Vector3(2f, 4f, 2f)));
                view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 5f)));
                return new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Cover, args)), 1);
            }

            var near = new FakeLockOnView(new Vector3(at.X, 0f, at.Y), 10f, 10f);
            var far = new FakeLockOnView(new Vector3(at.X, 0f, at.Y), 10f, 10f);
            var byDefault = BrainAt(near, Args(Number(LockOnBrain.MarginArg, 0.75f)));
            var wide = BrainAt(far, Args(Number(LockOnBrain.MarginArg, 0.75f), Number(LockOnBrain.ArriveArg, 1.5f)));

            Assert.That(byDefault.Think(_treeStep).Move.Length(), Is.EqualTo(1f).Within(1e-5f), "1 is beyond the default 0.3, so it keeps going");
            Assert.That(wide.Think(_treeStep).Move, Is.EqualTo(Vector3.Zero), "1 is within the configured 1.5, so it stops");
        }

        [Test]
        public void ANonPositiveArriveArgIsRefused()
        {
            var tree = Tree(BehaviorNodeSpec.Action(LockOnBrain.Cover, Args(Number(LockOnBrain.ArriveArg, 0f))));

            Assert.Throws<ArgumentException>(() => LockOnBrain.DefaultVocabulary.Check(tree));
        }

        [Test]
        public void WithNoObstacleToHideBehindItDoesTheNextThing()
        {
            var view = new FakeLockOnView(new Vector3(0f, 0f, -5f), 10f, 10f);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 5f)));
            var brain = new LockOnBrain(view, Tree(Coverer()), 1);
            var start = DistanceTo(view, 0);

            Run(view, brain, 0.5f);

            Assert.That(DistanceTo(view, 0), Is.LessThan(start - 1f), "cover failed, so it approached");
        }

        [Test]
        public void ALowObstacleOrOneWithNoRoomBehindIsNoCover()
        {
            var low = new FakeLockOnView(new Vector3(0f, 0f, -5f), 10f, 10f);
            low.ObstacleList.Add(Aabb3.FromCenter(new Vector3(4f, 0.25f, 0f), new Vector3(2f, 0.5f, 2f)));
            low.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 5f)));

            // 箱の陰の位置が床の外に出る狭さにする。
            var cramped = new FakeLockOnView(new Vector3(0f, 0f, -2f), 6f, 3f);
            cramped.ObstacleList.Add(Aabb3.FromCenter(new Vector3(4f, 2f, 0f), new Vector3(2f, 4f, 2f)));
            cramped.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 2.5f)));

            foreach (var view in new[] { low, cramped })
            {
                var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Cover)), 1);
                brain.Think(_treeStep);
                Assert.That(brain.Tree.LastStatus, Is.EqualTo(BehaviorStatus.Failure));
            }
        }

        [Test]
        public void TheDefaultTreesCloseInFromAfar()
        {
            foreach (var tree in LockOnBrain.DefaultTrees)
            {
                var view = new FakeLockOnView(new Vector3(0f, 0f, -35f));
                view.ArmAll();
                view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 35f)));
                var brain = new LockOnBrain(view, tree, 1);
                var start = DistanceTo(view, 0);

                Run(view, brain, 1f);

                Assert.That(DistanceTo(view, 0), Is.LessThan(start - 4f), tree.Id);
            }
        }

        [Test]
        public void TheSameSeedMakesTheSameMoves()
        {
            var first = Trace(1);

            Assert.That(Trace(1), Is.EqualTo(first));
        }

        [Test]
        public void OtherSeedsMakeOtherMoves()
        {
            var first = Trace(1);
            var differs = false;
            for (var seed = 2; seed < 10 && !differs; seed++)
            {
                differs = !Equal(first, Trace(seed));
            }

            Assert.That(differs, Is.True);
        }

        [Test]
        public void TheViewPartsRefuseBadValues()
        {
            var body = new BodyCapsule(1, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 1.5f, 0f), 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnFoe(1, new Vector3(float.NaN, 0f, 0f)));
            Assert.Throws<ArgumentNullException>(() => new LockOnWeapon(null, true));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSelf(1, new Vector3(float.PositiveInfinity, 0f, 0f), Vector3.One, body, true, 1, 1, false, false, false, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSelf(1, Vector3.One, Vector3.Zero, body, true, 1, 1, false, false, false, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSelf(1, Vector3.Zero, Vector3.One, body, true, -1, 1, false, false, false, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LockOnSelf(1, Vector3.Zero, Vector3.One, body, true, 1, -1, false, false, false, null));
            Assert.That(new LockOnSelf(1, new Vector3(0f, 2f, 0f), new Vector3(0f, 3.5f, 0f), body, true, 1, 1, false, false, false, null).MuzzleHeight, Is.EqualTo(1.5f));
        }

        private static List<float> Trace(int seed)
        {
            var view = new FakeLockOnView(Vector3.Zero);
            view.FoeList.Add(new LockOnFoe(_nearId, new Vector3(0f, FakeLockOnView.AimHeight, 10f)));
            var brain = new LockOnBrain(view, Tree(BehaviorNodeSpec.Action(LockOnBrain.Strafe, Args(Number(LockOnBrain.SecondsArg, 0.3f)))), seed);
            var trace = new List<float>();
            for (var i = 0; i < 180; i++)
            {
                var intent = brain.Think(_frame);
                trace.Add(intent.Move.X);
                trace.Add(intent.Move.Z);
                view.Step(intent, _frame);
            }

            return trace;
        }

        private static bool Equal(List<float> a, List<float> b)
        {
            if (a.Count != b.Count)
            {
                return false;
            }

            for (var i = 0; i < a.Count; i++)
            {
                if (!a[i].Equals(b[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static void Run(FakeLockOnView view, LockOnBrain brain, float seconds)
        {
            var steps = (int)(seconds / _frame);
            for (var i = 0; i < steps; i++)
            {
                view.Step(brain.Think(_frame), _frame);
            }
        }

        private static float DistanceTo(FakeLockOnView view, int foeIndex)
        {
            return Vector3.Distance(view.AimPoint, view.FoeList[foeIndex].AimPoint);
        }

        private static bool HasSight(FakeLockOnView view, Vector3 foe)
        {
            var from = view.AimPoint;
            var offset = foe - from;
            return !view.Raycast(from, Vector3.Normalize(offset), offset.Length());
        }

        private static LockOnBrain InRangeBrain(FakeLockOnView view, string slotId, float fraction)
        {
            return new LockOnBrain(view, Tree(BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Sequence(new[]
                {
                    BehaviorNodeSpec.Condition(LockOnBrain.InRange, Args(Text(LockOnBrain.SlotArg, slotId), Number(LockOnBrain.FractionArg, fraction))),
                    BehaviorNodeSpec.Action(LockOnBrain.Hold),
                }),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            })), 1);
        }

        private static BehaviorTreeSpec Tree(BehaviorNodeSpec root)
        {
            return new BehaviorTreeSpec("t", root);
        }

        private static BehaviorNodeSpec Evader()
        {
            return BehaviorNodeSpec.Sequence(new[] { BehaviorNodeSpec.Condition(LockOnBrain.Incoming), BehaviorNodeSpec.Action(LockOnBrain.Evade) });
        }

        private static BehaviorNodeSpec Coverer()
        {
            return BehaviorNodeSpec.Selector(new[]
            {
                BehaviorNodeSpec.Action(LockOnBrain.Cover, Args(Number(LockOnBrain.MarginArg, 0.75f))),
                BehaviorNodeSpec.Action(LockOnBrain.Approach),
            });
        }

        private static BehaviorArgs Args(params KeyValuePair<string, BlackboardValue>[] values)
        {
            return new BehaviorArgs(values);
        }

        private static KeyValuePair<string, BlackboardValue> Number(string name, float value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromFloat(value));
        }

        private static KeyValuePair<string, BlackboardValue> Text(string name, string value)
        {
            return new KeyValuePair<string, BlackboardValue>(name, BlackboardValue.FromText(value));
        }
    }
}
