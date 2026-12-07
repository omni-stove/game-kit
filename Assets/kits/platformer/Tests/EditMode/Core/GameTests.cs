using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class GameTests
    {
        private const float _tolerance = 1e-4f;

        private static readonly InputFrame _runRight = new InputFrame(1f, false, false, false);

        // 9 マスの穴の手前の足場の端。足場は 10 列目までなので、足の真ん中がここなら箱はまだ足場に乗っている。
        private const float _pitEdge = 9.8f;

        [Test]
        public void WithoutTheDashTheLongPitCannotBeCrossed()
        {
            var map = TestContent.Map("a", new Spot(2, 1), "b", TestContent.PitRoom("a", "b", "west"), TestContent.WestDoorRoom("b", "a", "east"));
            var lines = new List<string>();
            var game = new Game(TestContent.With(map), log: lines.Add);

            TestContent.Drive(game, "b", TestContent.JumpThePit(_pitEdge));

            Assert.That(game.Player.Abilities.Has(AbilitySet.Dash), Is.False);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(game.Health.IsDead, Is.True);
            Assert.That(lines, Does.Contain("[Platformer] fell out of room 'a'"));
        }

        [Test]
        public void FallingFromThePitBesideADownExitIsALoss()
        {
            var roomA = new RoomSpec(
                "a",
                TestContent.Of(
                    "##############################",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#..#######.........###########"),
                exits: new[] { new ExitSpec("low", ExitSide.Down, 1, 2, "b", "top") });
            var roomB = new RoomSpec(
                "b",
                TestContent.Of(
                    "#..#####",
                    "#......#",
                    "#......#",
                    "########"),
                exits: new[] { new ExitSpec("top", ExitSide.Up, 1, 2, "a", "low") });
            var map = TestContent.Map("a", new Spot(5, 1), "b", roomA, roomB);
            var lines = new List<string>();
            var game = new Game(TestContent.With(map), log: lines.Add);

            TestContent.Drive(game, "never", g => _runRight);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(lines, Does.Contain("[Platformer] fell out of room 'a'"));
        }

        [Test]
        public void AfterTakingTheDashTheSameJumpCrossesTheLongPit()
        {
            var pickups = new[] { new PickupSpec("orb", AbilitySet.Dash, new Spot(5, 1)) };
            var map = TestContent.Map("a", new Spot(2, 1), "b", TestContent.PitRoom("a", "b", "west", pickups), TestContent.WestDoorRoom("b", "a", "east"));
            var lines = new List<string>();
            var game = new Game(TestContent.With(map), log: lines.Add);
            var gained = new List<string>();
            game.AbilityGained += (ability, pickup) => gained.Add(ability.Id + "/" + pickup.Id);

            TestContent.Drive(game, "b", TestContent.JumpThePit(_pitEdge));

            Assert.That(gained, Is.EqualTo(TestContent.Of("dash/orb")));
            Assert.That(game.Room.Id, Is.EqualTo("b"));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.IsTaken("orb"), Is.True);
            Assert.That(lines, Does.Contain("[Platformer] gained ability 'dash' from pickup 'orb'"));
            Assert.That(lines, Does.Contain("[Platformer] entered room 'b' through exit 'west'"));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Platformer] Won in "));
        }

        [Test]
        public void SavingThenLosingReturnsToTheSavedRoomWithTheSavedAbilities()
        {
            var storage = new MemoryStorage();
            var lines = new List<string>();
            var game = new Game(TestContent.With(SaveMap()), storage, log: lines.Add);
            var saves = new List<Progress>();
            game.Saved += saves.Add;

            TestContent.Drive(game, "never", g => _runRight);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Room.Id, Is.EqualTo("b"));
            Assert.That(game.Player.Abilities.Has(AbilitySet.DoubleJump), Is.True, "took the double jump after saving");
            Assert.That(saves, Has.Count.EqualTo(1));
            Assert.That(storage.Slots, Does.ContainKey(Game.DefaultSaveSlot));

            var continued = game.Continue();

            Assert.That(continued, Is.True);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(game.Player.Body.Feet, Is.EqualTo(new Vector2(6.5f, 1f)));
            Assert.That(game.Player.Abilities.Has(AbilitySet.Dash), Is.True);
            Assert.That(game.Player.Abilities.Has(AbilitySet.DoubleJump), Is.False);
            Assert.That(game.IsTaken("a-dash"), Is.True);
            Assert.That(game.IsTaken("b-double"), Is.False);
            Assert.That(game.Health.Current, Is.EqualTo(game.Spec.PlayerMaxHealth));
            Assert.That(lines, Does.Contain("[Platformer] saved at 'a-save' in room 'a'"));
            Assert.That(lines, Does.Contain("[Platformer] continued from 'a-save' in room 'a'"));
        }

        [Test]
        public void ContinuingOnTheSavePointDoesNotSaveAgainUntilItIsLeft()
        {
            var game = new Game(TestContent.With(SaveMap()), new MemoryStorage());
            var saves = 0;
            game.Saved += _ => saves++;
            TestContent.Drive(game, "never", g => _runRight);
            game.Continue();

            TestContent.Frames(game, InputFrame.None, 10);

            Assert.That(saves, Is.EqualTo(1));
        }

        [Test]
        public void WithoutStorageTheSaveIsKeptInTheGame()
        {
            var game = new Game(TestContent.With(SaveMap()));
            TestContent.Drive(game, "never", g => _runRight);

            Assert.That(game.Continue(), Is.True);
            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(game.Player.Abilities.Has(AbilitySet.Dash), Is.True);
        }

        [Test]
        public void ContinuingWithoutASaveStartsOver()
        {
            var map = TestContent.Map("a", new Spot(2, 1), "b", TestContent.PitRoom("a", "b", "west"), TestContent.WestDoorRoom("b", "a", "east"));
            var lines = new List<string>();
            var game = new Game(TestContent.With(map), new MemoryStorage(), log: lines.Add);
            TestContent.Drive(game, "b", g => _runRight);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));

            var continued = game.Continue();

            Assert.That(continued, Is.False);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(game.Player.Body.Feet, Is.EqualTo(new Vector2(2.5f, 1f)));
            Assert.That(lines, Does.Contain("[Platformer] no save to continue from; starting over in room 'a'"));
        }

        [Test]
        public void ContinuingTellsItsReceiversOnceTheNewHealthIsInPlace()
        {
            var game = new Game(TestContent.With(SpikeMap(), new Spec(playerMaxHealth: 1)));
            var lost = game.Health;
            TestContent.Frame(game, InputFrame.None);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            var seen = new List<Health>();
            var changes = 0;
            game.Continued += () =>
            {
                seen.Add(game.Health);
                game.Health.Changed += () => changes++;
            };

            game.Continue();

            Assert.That(seen, Has.Count.EqualTo(1));
            Assert.That(seen[0], Is.SameAs(game.Health));
            Assert.That(seen[0], Is.Not.SameAs(lost));
            Assert.That(seen[0].Current, Is.EqualTo(1));

            TestContent.Frame(game, InputFrame.None);

            Assert.That(changes, Is.EqualTo(1), "the receiver attached in Continued hears the new health");
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
        }

        [Test]
        public void ContinuingFromASaveAlsoTellsItsReceivers()
        {
            var game = new Game(TestContent.With(SaveMap()));
            TestContent.Drive(game, "never", g => _runRight);
            var continued = 0;
            game.Continued += () => continued++;

            Assert.That(game.Continue(), Is.True);

            Assert.That(continued, Is.EqualTo(1));
        }

        [Test]
        public void ABrokenSaveIsReportedAndStartsOver()
        {
            var storage = new MemoryStorage();
            storage.Slots[Game.DefaultSaveSlot] = "{ \"version\": 1, \"room\": \"nowhere\", \"savePoint\": \"x\", \"abilities\": [], \"taken\": [] }";
            var lines = new List<string>();
            var game = new Game(TestContent.With(SaveMap()), storage, log: lines.Add);

            Assert.That(game.Continue(), Is.False);

            Assert.That(game.Room.Id, Is.EqualTo("a"));
            Assert.That(lines.Exists(line => line.StartsWith("[Platformer] ", StringComparison.Ordinal) && line.Contains("nowhere") && line.EndsWith("; starting over from the beginning", StringComparison.Ordinal)), Is.True);
        }

        [Test]
        public void ASaveThatCannotBeWrittenIsLoggedAndPlayGoesOn()
        {
            var storage = new MemoryStorage { FailWrites = true };
            var lines = new List<string>();
            var game = new Game(TestContent.With(SaveMap()), storage, log: lines.Add);

            TestContent.Frames(game, _runRight, 60);

            Assert.That(game.LastSave, Is.Null);
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(lines, Does.Contain("[Platformer] could not write the save (the disk is full); playing on, and a loss returns to the last save that was written"));
        }

        [Test]
        public void CrossingAnExitKeepsTheHeightWithinTheExitAndTheSpeed()
        {
            var a = new RoomSpec(
                "a",
                TestContent.Of(
                    "##########",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#.........",
                    "#.........",
                    "#.........",
                    "#.........",
                    "##########"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, "b", "west") });
            var b = new RoomSpec(
                "b",
                TestContent.Of(
                    "##########",
                    "#........#",
                    ".........#",
                    ".........#",
                    ".........#",
                    ".........#",
                    "##########",
                    "##########",
                    "##########"),
                exits: new[] { new ExitSpec("west", ExitSide.Left, 3, 4, "a", "east") });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, a, b, TestContent.ClosedGoal())));
            var entered = new List<string>();
            game.RoomEntered += (room, exit) => entered.Add(room.Id + "/" + exit);

            TestContent.Drive(game, "b", g => _runRight);

            var spec = game.Spec;
            Assert.That(entered, Is.EqualTo(TestContent.Of("b/west")));
            Assert.That(game.Player.Body.Feet.X, Is.EqualTo((spec.BodyWidth / 2f) + 0.05f).Within(_tolerance));

            // 出た出口の下の端から 0 の高さで出たので、入った出口の下の端 (3 行目) に足が着く。
            Assert.That(game.Player.Body.Feet.Y, Is.EqualTo(3f).Within(_tolerance));
            Assert.That(game.Player.Body.Velocity.X, Is.EqualTo(spec.RunSpeed));
        }

        [Test]
        public void TouchingAnEnemyHurtsKnocksBackAndGivesInvulnerability()
        {
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(8, 1)) });
            var lines = new List<string>();
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, room, TestContent.ClosedGoal())), log: lines.Add);
            var hurts = new List<string>();
            game.PlayerHurt += (damage, source) => hurts.Add(source + ":" + damage);

            for (var i = 0; i < 300 && hurts.Count == 0; i++)
            {
                TestContent.Frame(game, InputFrame.None);
            }

            var spec = game.Spec;
            var walker = EnemyCatalog.Default.Find(EnemyCatalog.WalkerId);
            Assert.That(hurts, Is.EqualTo(new[] { "walker:" + walker.ContactDamage }));
            Assert.That(game.Health.Current, Is.EqualTo(spec.PlayerMaxHealth - walker.ContactDamage));
            Assert.That(game.IsInvulnerable, Is.True);
            Assert.That(game.InvulnerableSeconds, Is.EqualTo(spec.InvulnerableSeconds));
            Assert.That(game.Invulnerability.BlinkSeconds, Is.EqualTo(spec.BlinkSeconds));

            // 敵は右から来たので、左へ飛ばされる。
            Assert.That(game.Player.Body.Velocity, Is.EqualTo(new Vector2(-spec.KnockbackSpeed, spec.KnockbackVerticalSpeed)));
            Assert.That(lines, Does.Contain("[Platformer] hurt by 'walker' for 1 (" + (spec.PlayerMaxHealth - 1) + " left)"));
        }

        [Test]
        public void SpikesHurtOnceAndThenWaitForTheInvulnerabilityToRunOut()
        {
            var game = new Game(TestContent.With(SpikeMap()));
            var hurts = new List<double>();
            game.PlayerHurt += (damage, source) =>
            {
                Assert.That(source, Is.EqualTo(Game.SpikeSourceId));
                hurts.Add(game.ElapsedSeconds);
            };
            var spec = game.Spec;

            TestContent.Frame(game, InputFrame.None);
            Assert.That(hurts, Has.Count.EqualTo(1));

            // 無敵の終わりの 2 刻み手前まで。終わりちょうどを狙うと、秒の誤差で 1 刻みずれて結果が揺れる。
            TestContent.Frames(game, InputFrame.None, (int)Math.Floor(spec.InvulnerableSeconds / spec.StepSeconds) - 2);
            Assert.That(hurts, Has.Count.EqualTo(1), "still invulnerable");

            for (var i = 0; i < 300 && hurts.Count < 2; i++)
            {
                TestContent.Frame(game, InputFrame.None);
            }

            Assert.That(hurts, Has.Count.EqualTo(2));
            Assert.That(hurts[1] - hurts[0], Is.GreaterThanOrEqualTo(spec.InvulnerableSeconds - spec.StepSeconds));
            Assert.That(game.Health.Current, Is.EqualTo(spec.PlayerMaxHealth - (2 * spec.SpikeDamage)));
        }

        [Test]
        public void RunningOutOfHealthLoses()
        {
            var lines = new List<string>();
            var game = new Game(TestContent.With(SpikeMap(), new Spec(playerMaxHealth: 1)), log: lines.Add);
            var ended = new List<Outcome>();
            game.Ended += ended.Add;

            TestContent.Frame(game, InputFrame.None);

            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(ended, Is.EqualTo(TestContent.Of(Outcome.Lost)));
            Assert.That(lines[lines.Count - 1], Does.StartWith("[Platformer] Lost in "));

            var feet = game.Player.Body.Feet;
            TestContent.Frame(game, _runRight);
            Assert.That(game.Player.Body.Feet, Is.EqualTo(feet), "nothing moves after the end");
        }

        [Test]
        public void TheMeleeAttackHitsOncePerSwingAndKillsWhenTheHealthRunsOut()
        {
            var dummy = new EnemySpec("dummy", EnemyCatalog.WalkerId, maxHealth: 2, moveSpeed: 0f, contactDamage: 0);
            var enemies = new EnemyCatalog(new[] { dummy });
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec("dummy", new Spot(6, 1)) });
            var lines = new List<string>();
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, room, TestContent.ClosedGoal()), enemies: enemies), log: lines.Add);
            var killed = new List<Enemy>();
            game.EnemyKilled += killed.Add;
            var attack = new InputFrame(0f, false, false, false, true);
            var spec = game.Spec;
            var enemy = game.Enemies[0];

            TestContent.Frame(game, attack);
            Assert.That(game.IsAttacking, Is.True);
            Assert.That(enemy.Health.Current, Is.EqualTo(1));

            TestContent.Frames(game, InputFrame.None, (int)Math.Ceiling(spec.AttackSeconds / spec.StepSeconds));
            Assert.That(enemy.Health.Current, Is.EqualTo(1), "one hit per swing");
            Assert.That(game.IsAttacking, Is.False);

            TestContent.Frames(game, InputFrame.None, (int)Math.Ceiling(spec.AttackCooldownSeconds / spec.StepSeconds));
            TestContent.Frame(game, attack);

            Assert.That(enemy.IsDead, Is.True);
            Assert.That(killed, Is.EqualTo(new[] { enemy }));
            Assert.That(lines, Does.Contain("[Platformer] defeated 'dummy' #0 in room 'a'"));
        }

        [Test]
        public void TheAttackReachesOnlyTheWayThePlayerFaces()
        {
            var dummy = new EnemySpec("dummy", EnemyCatalog.WalkerId, moveSpeed: 0f, contactDamage: 0);
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec("dummy", new Spot(4, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, room, TestContent.ClosedGoal()), enemies: new EnemyCatalog(new[] { dummy })));

            TestContent.Frame(game, new InputFrame(0f, false, false, false, true));

            Assert.That(game.Player.Facing, Is.EqualTo(1));
            Assert.That(game.Enemies[0].Health.Current, Is.EqualTo(dummy.MaxHealth));
        }

        [Test]
        public void AnAttackPressedInAFrameWithNoStepIsCarriedToTheNextStep()
        {
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, TestContent.Arena("a"), TestContent.ClosedGoal())));

            var clock = new FixedStep(game.Spec.StepsPerSecond, game.Spec.MaxStepsPerFrame);
            var presses = new ButtonLatch();

            TestContent.Frame(game, clock, presses, new InputFrame(0f, false, false, false, true), 0.0);
            Assert.That(game.IsAttacking, Is.False);
            TestContent.Frame(game, clock, presses, InputFrame.None, game.Spec.StepSeconds);

            Assert.That(game.IsAttacking, Is.True);
        }

        [Test]
        public void ALongFrameSwingsTheAttackOnce()
        {
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, TestContent.Arena("a"), TestContent.ClosedGoal())));
            var swings = 0;
            game.PlayerAttacked += () => swings++;
            var clock = new FixedStep(game.Spec.StepsPerSecond, game.Spec.MaxStepsPerFrame);

            TestContent.Frame(game, clock, new ButtonLatch(), new InputFrame(0f, false, false, false, true), game.Spec.StepSeconds * game.Spec.MaxStepsPerFrame);

            Assert.That(swings, Is.EqualTo(1));
        }

        [Test]
        public void AShooterShootsAtThePlayerWithinItsDistance()
        {
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec(EnemyCatalog.ShooterId, new Spot(10, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(4, 1), TestContent.GoalId, room, TestContent.ClosedGoal())));
            var shots = 0;
            game.EnemyShot += _ => shots++;
            var hurts = new List<string>();
            game.PlayerHurt += (damage, source) => hurts.Add(source);

            for (var i = 0; i < 300 && hurts.Count == 0; i++)
            {
                TestContent.Frame(game, InputFrame.None);
            }

            Assert.That(shots, Is.GreaterThanOrEqualTo(1));
            Assert.That(hurts, Is.EqualTo(TestContent.Of(EnemyCatalog.ShooterId)));
            Assert.That(game.Enemies[0].Facing, Is.EqualTo(-1));
            Assert.That(game.Player.Body.Velocity.X, Is.EqualTo(-game.Spec.KnockbackSpeed), "pushed the way the shot flew");
        }

        [Test]
        public void AShotStopsAtAWall()
        {
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "####################",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#.......#..........#",
                    "#.......#..........#",
                    "#.......#..........#",
                    "#.......#..........#",
                    "#.......#..........#",
                    "####################"),
                enemies: new[] { new RoomEnemySpec(EnemyCatalog.ShooterId, new Spot(12, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, room, TestContent.ClosedGoal())));
            var hurts = 0;
            game.PlayerHurt += (damage, source) => hurts++;

            TestContent.Frames(game, InputFrame.None, 180);

            Assert.That(hurts, Is.Zero);
            foreach (var shot in game.Shots)
            {
                Assert.That(shot.Center.X, Is.GreaterThanOrEqualTo(9f), "no shot gets past the wall at column 8");
            }
        }

        // 遅い弾を先に並べ、速い弾が先に当たるようにする。弾は後ろから進めるので、当たった後に先の弾が残る。
        [Test]
        public void AShotThatHitsThePlayerLetsTheOtherShotsFlyOnInTheSameStep()
        {
            var slow = new EnemySpec("slow", EnemyCatalog.ShooterId, moveSpeed: 0f, contactDamage: 0, shotSpeed: 1f, shotCooldownSeconds: 100f);
            var fast = new EnemySpec("fast", EnemyCatalog.ShooterId, moveSpeed: 0f, contactDamage: 0, shotSpeed: 20f, shotCooldownSeconds: 100f);
            var room = TestContent.Arena("a", new[] { new RoomEnemySpec("slow", new Spot(17, 1)), new RoomEnemySpec("fast", new Spot(12, 1)) });
            var game = new Game(TestContent.With(
                TestContent.Map("a", new Spot(9, 1), TestContent.GoalId, room, TestContent.ClosedGoal()), enemies: new EnemyCatalog(new[] { slow, fast })));
            var hurts = new List<string>();
            game.PlayerHurt += (damage, source) => hurts.Add(source);
            var before = new Dictionary<Shot, Vector2>();

            for (var i = 0; i < 300 && hurts.Count == 0; i++)
            {
                before.Clear();
                foreach (var shot in game.Shots)
                {
                    before[shot] = shot.Center;
                }

                TestContent.Frame(game, InputFrame.None);
            }

            Assert.That(hurts, Is.EqualTo(TestContent.Of("fast")));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.None));
            Assert.That(game.Shots, Has.Count.EqualTo(1));
            var flying = game.Shots[0];
            Assert.That(flying.From.Id, Is.EqualTo("slow"));
            Assert.That(before, Does.ContainKey(flying));
            Assert.That(flying.Center.X, Is.LessThan(before[flying].X), "the slow shot moved on in the step the fast one hit");
        }

        [Test]
        public void AWalkerTurnsAtTheLedgeInsteadOfFallingOff()
        {
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "####################",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "##########....######"),
                enemies: new[] { new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(5, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(17, 1), TestContent.GoalId, room, TestContent.ClosedGoal())));
            var walker = game.Enemies[0];
            Assert.That(walker.Facing, Is.EqualTo(1), "starts facing the player");

            var rightmost = 0f;
            for (var i = 0; i < 180; i++)
            {
                TestContent.Frame(game, InputFrame.None);
                rightmost = Math.Max(rightmost, walker.Body.Box.Right);
            }

            Assert.That(walker.IsDead, Is.False);
            Assert.That(walker.Facing, Is.EqualTo(-1));
            Assert.That(walker.Body.Feet.Y, Is.EqualTo(1f));
            Assert.That(rightmost, Is.LessThanOrEqualTo(10f));
        }

        [Test]
        public void AWalkerTurnsAtAWall()
        {
            // 自機は左上のすり抜け床に立たせ、敵が下をくぐっても触れないようにする。
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "####################",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#---...............#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "####################"),
                enemies: new[] { new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(4, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(2, 6), TestContent.GoalId, room, TestContent.ClosedGoal())));
            var walker = game.Enemies[0];
            Assert.That(walker.Facing, Is.EqualTo(-1), "starts facing the player");

            TestContent.Frames(game, InputFrame.None, 120);

            Assert.That(walker.Facing, Is.EqualTo(1));
            Assert.That(walker.Body.Box.Left, Is.GreaterThanOrEqualTo(1f));
        }

        [Test]
        public void AChaserChasesOnlyWithinItsDistance()
        {
            var near = TestContent.Arena("a", new[] { new RoomEnemySpec(EnemyCatalog.ChaserId, new Spot(10, 1)) });
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, near, TestContent.ClosedGoal())));
            TestContent.Frames(game, InputFrame.None, 12);

            var chaser = game.Enemies[0];
            Assert.That(chaser.Patrolling, Is.False);
            Assert.That(chaser.Facing, Is.EqualTo(-1));
            Assert.That(chaser.Speed, Is.EqualTo(chaser.Spec.MoveSpeed));
            Assert.That(chaser.Body.Feet.X, Is.LessThan(chaser.Spawn.X));

            var far = TestContent.Arena("a", new[] { new RoomEnemySpec(EnemyCatalog.ChaserId, new Spot(17, 1)) });
            game = new Game(TestContent.With(TestContent.Map("a", new Spot(2, 1), TestContent.GoalId, far, TestContent.ClosedGoal())));
            TestContent.Frames(game, InputFrame.None, 12);

            Assert.That(game.Enemies[0].Patrolling, Is.True);
        }

        [Test]
        public void EnemiesComeBackWhenTheRoomIsEnteredAgain()
        {
            var a = new RoomSpec(
                "a",
                TestContent.Of(
                    "##########",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#.........",
                    "#.........",
                    "#.........",
                    "#.........",
                    "##########"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, "b", "west") },
                enemies: new[] { new RoomEnemySpec(EnemyCatalog.WalkerId, new Spot(2, 1)) });
            var b = TestContent.WestDoorRoom("b", "a", "east");
            var game = new Game(TestContent.With(TestContent.Map("a", new Spot(5, 1), TestContent.GoalId, a, b, TestContent.ClosedGoal())));
            game.Enemies[0].Health.TakeDamage(game.Enemies[0].Health.Max);

            TestContent.Drive(game, "b", g => _runRight);
            Assert.That(game.Enemies, Is.Empty);
            TestContent.Drive(game, "a", g => new InputFrame(-1f, false, false, false));

            Assert.That(game.Enemies, Has.Count.EqualTo(1));
            Assert.That(game.Enemies[0].IsDead, Is.False);
        }

        [Test]
        public void TheGameStartsInTheStartRoomAndLogsIt()
        {
            var lines = new List<string>();
            var game = new Game(Content.Default, log: lines.Add);

            Assert.That(game.Room.Id, Is.EqualTo(MapSpec.EntryId));
            Assert.That(game.Player.Body.Feet, Is.EqualTo(MapSpec.Default.Start.Feet(MapSpec.Default.TileSize)));
            Assert.That(game.Health.Current, Is.EqualTo(Spec.Default.PlayerMaxHealth));
            Assert.That(game.Player.Abilities.Count, Is.Zero);
            Assert.That(lines, Is.EqualTo(TestContent.Of("[Platformer] entered room 'entry'")));
        }

        [Test]
        public void MissingPartsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => _ = new Game(null));
            Assert.Throws<ArgumentException>(() => _ = new Game(Content.Default, new MemoryStorage(), " "));
        }

        // a: 拾うとダッシュ (3 列目) → セーブ地点 (6 列目) → 右の出口。b: 二段ジャンプ (4 列目) → 10 列目から底無しの穴。右の端は閉じている。
        private static MapSpec SaveMap()
        {
            var a = new RoomSpec(
                "a",
                TestContent.Of(
                    "####################",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#...................",
                    "#...................",
                    "#...................",
                    "#...................",
                    "####################"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, "b", "west") },
                pickups: new[] { new PickupSpec("a-dash", AbilitySet.Dash, new Spot(3, 1)) },
                savePoints: new[] { new SavePointSpec("a-save", new Spot(6, 1)) });
            var b = new RoomSpec(
                "b",
                TestContent.Of(
                    "##############################",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    ".............................#",
                    ".............................#",
                    ".............................#",
                    ".............................#",
                    "##########.........###########"),
                exits: new[] { new ExitSpec("west", ExitSide.Left, 1, 4, "a", "east") },
                pickups: new[] { new PickupSpec("b-double", AbilitySet.DoubleJump, new Spot(4, 1)) });
            return TestContent.Map("a", new Spot(1, 1), TestContent.GoalId, a, b, TestContent.ClosedGoal());
        }

        // 床がとげの閉じた部屋。自機はとげの上に立つ。
        private static MapSpec SpikeMap()
        {
            var room = new RoomSpec(
                "a",
                TestContent.Of(
                    "##########",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#........#",
                    "#^^^^^^^^#",
                    "##########"));
            return TestContent.Map("a", new Spot(5, 2), TestContent.GoalId, room, TestContent.ClosedGoal());
        }
    }
}
