using System;
using GameKit.Core;
using NUnit.Framework;
using Vector2 = System.Numerics.Vector2;
using Vector3 = System.Numerics.Vector3;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalGameTests
    {
        private const float _dt = 1f / 60f;

        private static readonly MinimalInput _forward = new MinimalInput(new Vector2(0f, 1f), false, false);
        private static readonly MinimalInput _attack = new MinimalInput(Vector2.Zero, false, true);

        [Test]
        public void ThePlayerStartsAtTheSpawnWithFullHealthAndAnEmptyInventory()
        {
            var game = Started(MinimalSpec.Default);

            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
            Assert.That(game.PlayerPosition, Is.EqualTo(MinimalSpec.Default.PlayerSpawn));
            Assert.That(game.Facing, Is.EqualTo(new Vector3(0f, 0f, 1f)));
            Assert.That(game.Health.Current, Is.EqualTo(MinimalSpec.DefaultPlayerMaxHealth));
            Assert.That(game.TrophyCount, Is.Zero);
            Assert.That(game.Inventory.Catalog.Items, Has.Count.EqualTo(1));
            Assert.That(game.Inventory.Catalog.Items[0].Id, Is.EqualTo(MinimalSpec.DefaultTrophyItemId));
            Assert.That(game.Targets, Has.Count.EqualTo(5));
            Assert.That(game.RemainingSeconds, Is.EqualTo(MinimalSpec.DefaultTimeLimitSeconds));
            Assert.That(game.Outcome, Is.EqualTo(MinimalOutcome.None));
            Assert.That(game.AttackCooldown.Charges, Is.EqualTo(MinimalSpec.DefaultAttackMaxCharges));
            Assert.That(game.AttackCooldown.Spec.Id, Is.EqualTo(MinimalSpec.AttackCooldownId));
            Assert.That(game.MoveSpeed, Is.EqualTo(MinimalSpec.DefaultMoveSpeed));
            Assert.That(game.JumpSpeed, Is.EqualTo(MinimalSpec.DefaultJumpSpeed));
            Assert.That(game.Stats.Modifiers, Is.Empty);
            Assert.That(game.Factions, Is.SameAs(MinimalFactions.Default));
            foreach (var target in game.Targets)
            {
                Assert.That(target.FactionId, Is.EqualTo(MinimalFactions.EnemyId));
                Assert.That(target.IsHostile, Is.True);
            }
        }

        [Test]
        public void NothingMovesBeforeStart()
        {
            var game = new MinimalGame(MinimalSpec.Default);

            game.Step(_forward, 1f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Waiting));
            Assert.That(game.PlayerPosition, Is.EqualTo(MinimalSpec.Default.PlayerSpawn));
        }

        [Test]
        public void ThePlayerLandsOnTheFloor()
        {
            var game = Started(MinimalSpec.Default);

            Run(game, MinimalInput.None, 0.5f);

            Assert.That(game.IsGrounded, Is.True);
            Assert.That(game.PlayerPosition.Y, Is.InRange(0f, 0.15f), "the capsule rests a skin width above the floor top at 0");
        }

        [Test]
        public void ThePlayerWalksAtTheMoveSpeedAndFacesTheWayItWalks()
        {
            var game = Started(MinimalSpec.Default);
            Run(game, MinimalInput.None, 0.5f);
            var start = game.PlayerPosition;

            Run(game, new MinimalInput(new Vector2(1f, 0f), false, false), 1f);

            Assert.That(game.PlayerPosition.X - start.X, Is.EqualTo(MinimalSpec.DefaultMoveSpeed).Within(0.1f));
            Assert.That(game.PlayerPosition.Z, Is.EqualTo(start.Z).Within(1e-3f));
            Assert.That(game.Facing, Is.EqualTo(new Vector3(1f, 0f, 0f)));
        }

        [Test]
        public void ThePlayerJumpsOnlyFromTheGround()
        {
            var game = Started(MinimalSpec.Default);
            Run(game, MinimalInput.None, 0.5f);
            var floor = game.PlayerPosition.Y;

            game.Step(new MinimalInput(Vector2.Zero, true, false), _dt);
            Run(game, MinimalInput.None, 0.1f);

            Assert.That(game.IsGrounded, Is.False);
            Assert.That(game.PlayerPosition.Y, Is.GreaterThan(floor + 0.3f));

            var high = game.PlayerPosition.Y;
            game.Step(new MinimalInput(Vector2.Zero, true, false), _dt);
            Assert.That(game.PlayerPosition.Y, Is.LessThan(high + (MinimalSpec.DefaultJumpSpeed * _dt)), "a second jump in the air does not lift again");

            Run(game, MinimalInput.None, 1.5f);
            Assert.That(game.IsGrounded, Is.True);
        }

        [Test]
        public void TheTargetsBlockThePlayer()
        {
            var spec = new MinimalSpec(targetPositions: new[] { new Vector3(0f, 0f, 0f) }, targetsToWin: 1, playerSpawn: new Vector3(0f, 0.05f, -3f));
            var game = Started(spec);

            Run(game, _forward, 2f);

            var front = -spec.TargetHalfExtents.Z - spec.PlayerRadius;
            Assert.That(game.PlayerPosition.Z, Is.LessThan(front + 0.01f), "stopped in front of the target");
            Assert.That(game.PlayerPosition.Z, Is.GreaterThan(front - 0.2f));
        }

        [Test]
        public void HitsBreakATargetAndPutATrophyInTheInventory()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 8f) },
                targetsToWin: 2,
                playerSpawn: new Vector3(0f, 0.05f, -2f),
                targetMaxHealth: 50,
                attackDamage: 25,
                attackCooldownSeconds: 0f);
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);
            var hits = 0;
            var broken = 0;
            game.TargetHit += _ => hits++;
            game.TargetBroken += _ => broken++;

            game.Step(_attack, _dt);

            Assert.That(hits, Is.EqualTo(1));
            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(25));
            Assert.That(game.Targets[0].IsBroken, Is.False);
            Assert.That(game.TrophyCount, Is.Zero);

            game.Step(_attack, _dt);

            Assert.That(hits, Is.EqualTo(2));
            Assert.That(broken, Is.EqualTo(1));
            Assert.That(game.Targets[0].IsBroken, Is.True);
            Assert.That(game.TrophyCount, Is.EqualTo(1));
            Assert.That(game.BrokenCount, Is.EqualTo(1));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing), "one of two targets is not a win yet");

            game.Step(_attack, _dt);
            Assert.That(hits, Is.EqualTo(2), "a broken target is not hit again");
        }

        [Test]
        public void AttacksOutOfRangeHitNothing()
        {
            var spec = new MinimalSpec(targetPositions: new[] { new Vector3(0f, 0f, 0f) }, targetsToWin: 1, playerSpawn: new Vector3(0f, 0.05f, -5f));
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);

            game.Step(_attack, _dt);

            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(spec.TargetMaxHealth));
        }

        [Test]
        public void TheCooldownSpacesTheHits()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f) },
                targetsToWin: 1,
                playerSpawn: new Vector3(0f, 0.05f, -2f),
                attackCooldownSeconds: 0.5f);
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);

            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(spec.TargetMaxHealth - spec.AttackDamage));

            Run(game, MinimalInput.None, 0.5f);
            game.Step(_attack, _dt);

            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(spec.TargetMaxHealth - (2 * spec.AttackDamage)));
        }

        [Test]
        public void NoAttackGoesOutWhileTheCooldownRuns()
        {
            var spec = new MinimalSpec(attackCooldownSeconds: 0.5f, attackMaxCharges: 3, attackChargeSeconds: 10f);
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);
            var attacks = 0;
            game.Attacked += () => attacks++;

            Run(game, _attack, 0.4f);

            Assert.That(attacks, Is.EqualTo(1), "mashing the attack for 0.4 s of a 0.5 s cooldown sends one attack");
            Assert.That(game.AttackCooldown.Block, Is.EqualTo(CooldownBlock.Cooldown));
            Assert.That(game.AttackCooldown.CooldownRemaining, Is.EqualTo(0.5f - (23 * _dt)).Within(1e-4f));

            Run(game, MinimalInput.None, 0.2f);
            game.Step(_attack, _dt);

            Assert.That(attacks, Is.EqualTo(2));
            Assert.That(game.AttackCooldown.Charges, Is.EqualTo(1));
        }

        [Test]
        public void WithNoChargesLeftTheAttackWaitsForTheNextCharge()
        {
            var spec = new MinimalSpec(attackCooldownSeconds: 0f, attackMaxCharges: 2, attackChargeSeconds: 1f);
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);
            var attacks = 0;
            game.Attacked += () => attacks++;

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);
            game.Step(_attack, _dt);

            Assert.That(attacks, Is.EqualTo(2));
            Assert.That(game.AttackCooldown.Charges, Is.Zero);
            Assert.That(game.AttackCooldown.Block, Is.EqualTo(CooldownBlock.NoCharges));

            Run(game, MinimalInput.None, 1f);
            Assert.That(game.AttackCooldown.Charges, Is.EqualTo(1), "one charge comes back after attackChargeSeconds");

            game.Step(_attack, _dt);
            Assert.That(attacks, Is.EqualTo(3));
        }

        [Test]
        public void AFriendlyTargetIsNotHitAndStopsTheAttack()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 2f) },
                targetFactionIds: new[] { MinimalFactions.AllyId, MinimalFactions.EnemyId },
                targetsToWin: 1,
                playerSpawn: new Vector3(0f, 0.05f, -2f),
                attackRange: 5f,
                attackCooldownSeconds: 0f,
                attackMaxCharges: 5);
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);
            var hits = 0;
            var spared = 0;
            game.TargetHit += _ => hits++;
            game.TargetSpared += target =>
            {
                spared++;
                Assert.That(target.Index, Is.EqualTo(0));
            };

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);

            Assert.That(game.Targets[0].IsHostile, Is.False);
            Assert.That(game.Targets[1].IsHostile, Is.True);
            Assert.That(spared, Is.EqualTo(2));
            Assert.That(hits, Is.Zero);
            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(spec.TargetMaxHealth));
            Assert.That(game.Targets[1].Health.Current, Is.EqualTo(spec.TargetMaxHealth), "the enemy behind the friendly target is not reached");
            Assert.That(game.BrokenCount, Is.Zero);
        }

        [Test]
        public void ATargetOfAFactionThatIsNeitherFriendNorFoeIsNotHit()
        {
            var factions = new FactionTable(
                new[] { new FactionSpec(MinimalFactions.PlayerId), new FactionSpec("minimal.wild"), new FactionSpec(MinimalFactions.EnemyId) },
                new[] { new FactionRelationRule(MinimalFactions.PlayerId, MinimalFactions.EnemyId, FactionRelation.Hostile) });
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 8f) },
                targetFactionIds: new[] { "minimal.wild", MinimalFactions.EnemyId },
                targetsToWin: 1,
                playerSpawn: new Vector3(0f, 0.05f, -2f));
            var game = new MinimalGame(spec, factions);
            game.Start();
            Run(game, MinimalInput.None, 0.5f);

            game.Step(_attack, _dt);

            Assert.That(game.Factions, Is.SameAs(factions));
            Assert.That(game.Targets[0].IsHostile, Is.False, "an unlisted pair is neutral");
            Assert.That(game.Targets[0].Health.Current, Is.EqualTo(spec.TargetMaxHealth));
        }

        [Test]
        public void RefusesFactionsThatDoNotFitTheTargets()
        {
            var unknown = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 3f) },
                targetFactionIds: new[] { "minimal.nobody" },
                targetsToWin: 1);
            var tooFewEnemies = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 3f), new Vector3(2f, 0f, 3f) },
                targetFactionIds: new[] { MinimalFactions.AllyId, MinimalFactions.EnemyId },
                targetsToWin: 2);
            var unknownPlayer = new MinimalSpec(playerFactionId: "minimal.nobody");

            Assert.Throws<ArgumentException>(() => new MinimalGame(unknown));
            Assert.Throws<ArgumentException>(() => new MinimalGame(tooFewEnemies));
            Assert.Throws<ArgumentException>(() => new MinimalGame(unknownPlayer));
            Assert.Throws<ArgumentNullException>(() => MinimalGame.HostileFlags(MinimalSpec.Default, null));
            var oneToWin = new MinimalSpec(
                targetPositions: tooFewEnemies.TargetPositions,
                targetFactionIds: tooFewEnemies.TargetFactionIds,
                targetsToWin: 1);
            Assert.That(MinimalGame.HostileFlags(oneToWin, MinimalFactions.Default), Is.EqualTo(new[] { false, true }));
        }

        [Test]
        public void ThePlayerWalksAtTheModifiedMoveSpeed()
        {
            var spec = new MinimalSpec(playerModifiers: new[]
            {
                new StatModifier(MinimalStats.MoveSpeedId, "boots", StatModifierKind.PercentAdd, 0.5f),
                new StatModifier(MinimalStats.MoveSpeedId, "boots", StatModifierKind.Flat, 1f),
            });
            var game = Started(spec);
            Run(game, MinimalInput.None, 0.5f);
            var start = game.PlayerPosition;

            Run(game, new MinimalInput(new Vector2(1f, 0f), false, false), 1f);

            Assert.That(game.MoveSpeed, Is.EqualTo(9f).Within(1e-5f), "(5 + 1) × 1.5: flat first, then percent");
            Assert.That(game.PlayerPosition.X - start.X, Is.EqualTo(9f).Within(0.15f));
            Assert.That(game.Stats.BaseValue(MinimalStats.MoveSpeedId), Is.EqualTo(MinimalSpec.DefaultMoveSpeed));
        }

        [Test]
        public void AModifierWithADurationWearsOff()
        {
            var spec = new MinimalSpec(playerModifiers: new[]
            {
                new StatModifier(MinimalStats.MoveSpeedId, "dash", StatModifierKind.Multiply, 2f, 0.5f),
                new StatModifier(MinimalStats.JumpSpeedId, "heavy", StatModifierKind.Flat, -100f),
            });
            var game = Started(spec);

            Assert.That(game.MoveSpeed, Is.EqualTo(2f * MinimalSpec.DefaultMoveSpeed));
            Assert.That(game.JumpSpeed, Is.Zero, "a stat does not go below 0");

            Run(game, MinimalInput.None, 0.6f);

            Assert.That(game.MoveSpeed, Is.EqualTo(MinimalSpec.DefaultMoveSpeed));
            Assert.That(game.Stats.Modifiers, Has.Count.EqualTo(1));
        }

        [Test]
        public void BreakingTheTargetsToWinWinsAndABrokenTargetNoLongerBlocks()
        {
            var spec = new MinimalSpec(
                targetPositions: new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 2f) },
                targetsToWin: 2,
                playerSpawn: new Vector3(0f, 0.05f, -2f),
                attackRange: 5f,
                attackCooldownSeconds: 0f,
                attackMaxCharges: 4);
            var game = Started(spec);
            var ended = MinimalOutcome.None;
            game.Ended += outcome => ended = outcome;
            Run(game, MinimalInput.None, 0.5f);

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);
            Assert.That(game.Targets[0].IsBroken, Is.True);

            Run(game, _forward, 1f);
            Assert.That(game.PlayerPosition.Z, Is.GreaterThan(0f), "walked through where the broken target stood");
            Assert.That(game.PlayerPosition.Z, Is.LessThan(2f - spec.TargetHalfExtents.Z), "the second target still blocks");

            game.Step(_attack, _dt);
            game.Step(_attack, _dt);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Outcome, Is.EqualTo(MinimalOutcome.Won));
            Assert.That(ended, Is.EqualTo(MinimalOutcome.Won));
            Assert.That(game.BrokenCount, Is.EqualTo(2));
            Assert.That(game.TrophyCount, Is.EqualTo(2));
            Assert.That(game.ElapsedSeconds, Is.GreaterThan(1.5d));

            var position = game.PlayerPosition;
            game.Step(_forward, 1f);
            Assert.That(game.PlayerPosition, Is.EqualTo(position), "nothing moves after the end");
        }

        [Test]
        public void FallingOffTheFloorCostsHealthAndPutsThePlayerBackAtTheSpawn()
        {
            var spec = new MinimalSpec(
                floorHalfExtents: new Vector3(2f, 0.5f, 2f),
                targetPositions: new[] { new Vector3(1.5f, 0f, 1.5f) },
                targetsToWin: 1,
                playerSpawn: new Vector3(0f, 0.05f, -1f),
                fallDamage: 40);
            var game = Started(spec);
            var falls = 0;
            game.PlayerFell += () => falls++;

            for (var i = 0; i < 600 && falls == 0; i++)
            {
                game.Step(new MinimalInput(new Vector2(-1f, 0f), false, false), _dt);
            }

            Assert.That(falls, Is.EqualTo(1));
            Assert.That(game.Health.Current, Is.EqualTo(spec.PlayerMaxHealth - 40));
            Assert.That(game.PlayerPosition, Is.EqualTo(spec.PlayerSpawn));
            Assert.That(game.State, Is.EqualTo(GameModeState.Playing));
        }

        [Test]
        public void FallingWithTheLastHealthLoses()
        {
            var spec = new MinimalSpec(
                floorHalfExtents: new Vector3(2f, 0.5f, 2f),
                targetPositions: new[] { new Vector3(1.5f, 0f, 1.5f) },
                targetsToWin: 1,
                playerSpawn: new Vector3(0f, 0.05f, -1f),
                playerMaxHealth: 40,
                fallDamage: 40);
            var game = Started(spec);

            for (var i = 0; i < 600 && game.State == GameModeState.Playing; i++)
            {
                game.Step(new MinimalInput(new Vector2(-1f, 0f), false, false), _dt);
            }

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Outcome, Is.EqualTo(MinimalOutcome.Died));
            Assert.That(game.Health.IsDead, Is.True);
        }

        [Test]
        public void RunningOutOfTimeEndsWithoutAWin()
        {
            var spec = new MinimalSpec(timeLimitSeconds: 1f);
            var game = Started(spec);

            Run(game, MinimalInput.None, 1.2f);

            Assert.That(game.State, Is.EqualTo(GameModeState.Ended));
            Assert.That(game.Outcome, Is.EqualTo(MinimalOutcome.TimeUp));
            Assert.That(game.RemainingSeconds, Is.EqualTo(0f));
        }

        [Test]
        public void TheFloorAndTheTargetsHaveTheirOwnColliderIds()
        {
            var game = new MinimalGame(MinimalSpec.Default);

            Assert.That(MinimalGame.FloorColliderId, Is.EqualTo(0));
            for (var i = 0; i < game.Targets.Count; i++)
            {
                Assert.That(game.Targets[i].Index, Is.EqualTo(i));
                Assert.That(game.Targets[i].ColliderId, Is.EqualTo(MinimalGame.TargetColliderId(i)));
                Assert.That(game.Targets[i].ColliderId, Is.Not.EqualTo(MinimalGame.FloorColliderId));
                Assert.That(game.Targets[i].Center, Is.EqualTo(MinimalSpec.Default.TargetCenter(i)));
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => MinimalGame.TargetColliderId(-1));
        }

        [Test]
        public void RefusesABadStep()
        {
            var game = Started(MinimalSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(MinimalInput.None, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(MinimalInput.None, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => game.Step(MinimalInput.None, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => new MinimalGame(null));
        }

        [Test]
        public void TheInputClampsALongMoveAndDropsANonFiniteOne()
        {
            Assert.That(new MinimalInput(new Vector2(3f, 4f), false, false).Move, Is.EqualTo(new Vector2(0.6f, 0.8f)));
            Assert.That(new MinimalInput(new Vector2(0.3f, 0f), false, false).Move, Is.EqualTo(new Vector2(0.3f, 0f)));
            Assert.That(new MinimalInput(new Vector2(float.NaN, 1f), false, false).Move, Is.EqualTo(Vector2.Zero));
        }

        private static MinimalGame Started(MinimalSpec spec)
        {
            var game = new MinimalGame(spec);
            game.Start();
            return game;
        }

        private static void Run(MinimalGame game, MinimalInput input, float seconds)
        {
            var steps = (int)Math.Round(seconds / _dt);
            for (var i = 0; i < steps; i++)
            {
                game.Step(input, _dt);
            }
        }
    }
}
