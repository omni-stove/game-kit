using System;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    public sealed class ArenaStageTests
    {
        private ArenaStage _stage;
        private GameObject _prefab;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            if (_prefab != null)
            {
                Object.DestroyImmediate(_prefab);
            }
        }

        [Test]
        public void WithNothingToSwapInTheArenaIsBuiltFromStandInBoxesStretchedToTheRooms()
        {
            var game = new Game(Content.Default);

            _stage = ArenaStage.Create(game, new Look());

            for (var i = 0; i < game.Arena.Walls.Count; i++)
            {
                var wall = _stage.Walls[i];
                Assert.That(wall.localPosition, Is.EqualTo(game.Arena.Walls[i].Center.ToUnity()));
                Assert.That(wall.localScale, Is.EqualTo(game.Arena.Walls[i].Size.ToUnity()));
                var body = wall.Find(ArenaStage.BodyName);
                Assert.That(body.localScale, Is.EqualTo(Vector3.one), "the block is a unit box stretched by its root");
                Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.WallColor));
                Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            }

            var player = _stage.Player.Find(ArenaStage.BodyName);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(player.GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.PlayerColor));
            Assert.That(player.localScale, Is.EqualTo(new Vector3(
                Spec.DefaultPlayerRadius / StandInShapes.BuiltinCapsuleRadius,
                Spec.DefaultPlayerHeight / StandInShapes.BuiltinCapsuleHeight,
                Spec.DefaultPlayerRadius / StandInShapes.BuiltinCapsuleRadius)), "the capsule is sized like before");
            Assert.That(_stage.Player.Find(ArenaStage.FacingName).GetComponent<StandInTint>().Color, Is.EqualTo(ArenaStage.FacingColor));
            Assert.That(player.localPosition, Is.EqualTo(new Vector3(0f, Spec.DefaultPlayerHeight / 2f, 0f)), "the capsule stands on its feet");
            Assert.That(_stage.Player.Find(ArenaStage.BarName), Is.Not.Null);
            Assert.That(_stage.Player.GetComponentsInChildren<Collider>(), Is.Empty, "the collisions live in GameKit.World");
        }

        [Test]
        public void ASwappedInEnemyPrefabIsPickedByItsVisualId()
        {
            _prefab = new GameObject("CustomStalker");
            var look = new Look(enemies: new[] { new LookEntry<GameObject>("enemy.stalker", _prefab) });
            var game = new Game(Content.Default);

            _stage = ArenaStage.Create(game, look);

            for (var i = 0; i < game.Enemies.Count; i++)
            {
                var body = _stage.Enemies[i].Find(ArenaStage.BodyName);
                var swapped = game.Enemies[i].Spec.Id == EnemyCatalog.StalkerId;
                Assert.That(body.GetComponent<StandInTint>() == null, Is.EqualTo(swapped), game.Enemies[i].Spec.Id);
            }

            Assert.That(look.EnemyPrefab("enemy.stalker"), Is.SameAs(_prefab));
            Assert.That(look.EnemyPrefab("enemy.grunt"), Is.Null, "no default enemy prefab is set either");
        }

        [Test]
        public void SyncHidesOpenDoorsAndDeadEnemies()
        {
            var game = new Game(Content.Default);
            game.Start();
            _stage = ArenaStage.Create(game, null);

            foreach (var enemy in game.Enemies)
            {
                if (enemy.RoomIndex == 0)
                {
                    enemy.Health.TakeDamage(enemy.Health.Max);
                }
            }

            _stage.Sync(game);
            Assert.That(_stage.Enemies[0].gameObject.activeSelf, Is.False);
            Assert.That(_stage.Doors[0].gameObject.activeSelf, Is.True, "killing outside the game does not open the door");

            _stage.Place(game);
            Assert.That(_stage.Enemies[0].gameObject.activeSelf, Is.False, "Place shows only who is alive after Sync");
        }

        [Test]
        public void AStageBuiltForOtherRoomsDoesNotFit()
        {
            var game = new Game(Content.Default);
            _stage = ArenaStage.Create(game, null);
            var fewer = new Content(
                Spec.Default,
                Uses.DefaultStamina,
                EnemyCatalog.Default,
                Brain.DefaultTrees,
                new LayoutSpec(new[] { LayoutSpec.DefaultRooms[0] }));
            var other = new Game(fewer);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
            Assert.Throws<ArgumentNullException>(() => ArenaStage.Create(null, null));
        }

        [Test]
        public void AStageBuiltForAnotherPlayerBodyDoesNotFit()
        {
            _stage = ArenaStage.Create(new Game(Content.Default), null);
            var content = new Content(
                new Spec(playerRadius: 0.6f),
                Uses.DefaultStamina,
                EnemyCatalog.Default,
                Brain.DefaultTrees,
                LayoutSpec.Default);
            var other = new Game(content);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
        }

        [Test]
        public void AStageBuiltForOtherHealthBarSizesDoesNotFit()
        {
            _stage = ArenaStage.Create(new Game(Content.Default), null);
            var content = new Content(
                new Spec(healthBar: new GameKit.Core.HealthBarSpec(width: 1.5f)),
                Uses.DefaultStamina,
                EnemyCatalog.Default,
                Brain.DefaultTrees,
                LayoutSpec.Default);
            var other = new Game(content);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.That(_stage.Fits(other, null), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
        }

        [Test]
        public void AStageFitsOnlyTheLookItWasBuiltWith()
        {
            _prefab = new GameObject("CustomPlayer");
            var game = new Game(Content.Default);
            _stage = ArenaStage.Create(game, null);

            Assert.That(_stage.Fits(game, null), Is.True);
            Assert.That(_stage.Fits(game, new Look()), Is.True, "an empty look is the same as none");
            Assert.That(_stage.Fits(game, new Look(player: _prefab)), Is.False, "a player prefab was put in after the stage was built");
            Assert.That(_stage.Fits(game), Is.True, "the rooms and bodies still fit, so Place keeps working");
            Assert.Throws<ArgumentNullException>(() => _stage.Fits(null, null));
        }

        [Test]
        public void AStageBuiltWithAPrefabFitsThatLookButNotAnother()
        {
            _prefab = new GameObject("CustomStalker");
            var look = new Look(enemies: new[] { new LookEntry<GameObject>("enemy.stalker", _prefab) });
            var game = new Game(Content.Default);
            _stage = ArenaStage.Create(game, look);

            Assert.That(_stage.Fits(game, look), Is.True);
            Assert.That(_stage.Fits(game, new Look(enemies: new[] { new LookEntry<GameObject>("enemy.stalker", _prefab) })), Is.True, "the same prefab in a new look");
            Assert.That(_stage.Fits(game, null), Is.False, "the prefab was taken out");
            Assert.That(_stage.Fits(game, new Look(enemy: _prefab)), Is.False, "the grunts would use the default enemy prefab too");
        }

        [TestCase(0.5f, EnemySpec.DefaultHeight, "enemy.grunt", TestName = "Radius")]
        [TestCase(EnemySpec.DefaultRadius, 1.9f, "enemy.grunt", TestName = "Height")]
        [TestCase(EnemySpec.DefaultRadius, EnemySpec.DefaultHeight, "enemy.other", TestName = "VisualId")]
        public void AStageBuiltForAnotherEnemyBodyDoesNotFit(float radius, float height, string visualId)
        {
            _stage = ArenaStage.Create(new Game(Content.Default), null);
            var grunt = EnemyCatalog.Default.Kinds[0];
            var kinds = new System.Collections.Generic.List<EnemySpec>(EnemyCatalog.Default.Kinds);
            kinds[0] = new EnemySpec(
                grunt.Id, grunt.BehaviorId, grunt.NameKey, visualId, grunt.MaxHealth, radius, height, grunt.MoveSpeed, grunt.Attack);
            var content = new Content(
                Spec.Default,
                Uses.DefaultStamina,
                new EnemyCatalog(kinds),
                Brain.DefaultTrees,
                LayoutSpec.Default);
            var other = new Game(content);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
        }
    }
}
