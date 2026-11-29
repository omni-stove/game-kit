using System;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    public sealed class TopDownStageTests
    {
        private TopDownStage _stage;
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
            var game = new TopDownGame(TopDownContent.Default);

            _stage = TopDownStage.Create(game, new TopDownLook());

            for (var i = 0; i < game.Arena.Walls.Count; i++)
            {
                var wall = _stage.Walls[i];
                Assert.That(wall.localPosition, Is.EqualTo(TopDownStage.ToUnity(game.Arena.Walls[i].Center)));
                Assert.That(wall.localScale, Is.EqualTo(TopDownStage.ToUnity(game.Arena.Walls[i].Size)));
                var body = wall.Find(TopDownStage.BodyName);
                Assert.That(body.localScale, Is.EqualTo(Vector3.one), "the block is a unit box stretched by its root");
                Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(TopDownStage.WallColor));
                Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            }

            var player = _stage.Player.Find(TopDownStage.BodyName);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(player.GetComponent<StandInTint>().Color, Is.EqualTo(TopDownStage.PlayerColor));
            Assert.That(player.localScale, Is.EqualTo(new Vector3(
                TopDownSpec.DefaultPlayerRadius / StandInShapes.BuiltinCapsuleRadius,
                TopDownSpec.DefaultPlayerHeight / StandInShapes.BuiltinCapsuleHeight,
                TopDownSpec.DefaultPlayerRadius / StandInShapes.BuiltinCapsuleRadius)), "the capsule is sized like before");
            Assert.That(_stage.Player.Find(TopDownStage.FacingName).GetComponent<StandInTint>().Color, Is.EqualTo(TopDownStage.FacingColor));
            Assert.That(player.localPosition, Is.EqualTo(new Vector3(0f, TopDownSpec.DefaultPlayerHeight / 2f, 0f)), "the capsule stands on its feet");
            Assert.That(_stage.Player.Find(TopDownStage.BarName), Is.Not.Null);
            Assert.That(_stage.Player.GetComponentsInChildren<Collider>(), Is.Empty, "the collisions live in GameKit.World");
        }

        [Test]
        public void ASwappedInEnemyPrefabIsPickedByItsVisualId()
        {
            _prefab = new GameObject("CustomStalker");
            var look = new TopDownLook(enemies: new[] { new TopDownLookEntry("enemy.stalker", _prefab) });
            var game = new TopDownGame(TopDownContent.Default);

            _stage = TopDownStage.Create(game, look);

            for (var i = 0; i < game.Enemies.Count; i++)
            {
                var body = _stage.Enemies[i].Find(TopDownStage.BodyName);
                var swapped = game.Enemies[i].Spec.Id == TopDownEnemyCatalog.StalkerId;
                Assert.That(body.GetComponent<StandInTint>() == null, Is.EqualTo(swapped), game.Enemies[i].Spec.Id);
            }

            Assert.That(look.EnemyPrefab("enemy.stalker"), Is.SameAs(_prefab));
            Assert.That(look.EnemyPrefab("enemy.grunt"), Is.Null, "no default enemy prefab is set either");
        }

        [Test]
        public void SyncHidesOpenDoorsAndDeadEnemies()
        {
            var game = new TopDownGame(TopDownContent.Default);
            game.Start();
            _stage = TopDownStage.Create(game, null);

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
            var game = new TopDownGame(TopDownContent.Default);
            _stage = TopDownStage.Create(game, null);
            var fewer = new TopDownContent(
                TopDownSpec.Default,
                TopDownUses.DefaultStamina,
                TopDownEnemyCatalog.Default,
                TopDownBrain.DefaultTrees,
                new TopDownLayoutSpec(new[] { TopDownLayoutSpec.DefaultRooms[0] }));
            var other = new TopDownGame(fewer);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
            Assert.Throws<ArgumentNullException>(() => TopDownStage.Create(null, null));
        }

        [Test]
        public void AStageBuiltForAnotherPlayerBodyDoesNotFit()
        {
            _stage = TopDownStage.Create(new TopDownGame(TopDownContent.Default), null);
            var content = new TopDownContent(
                new TopDownSpec(playerRadius: 0.6f),
                TopDownUses.DefaultStamina,
                TopDownEnemyCatalog.Default,
                TopDownBrain.DefaultTrees,
                TopDownLayoutSpec.Default);
            var other = new TopDownGame(content);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
        }

        [TestCase(0.5f, TopDownEnemySpec.DefaultHeight, "enemy.grunt", TestName = "Radius")]
        [TestCase(TopDownEnemySpec.DefaultRadius, 1.9f, "enemy.grunt", TestName = "Height")]
        [TestCase(TopDownEnemySpec.DefaultRadius, TopDownEnemySpec.DefaultHeight, "enemy.other", TestName = "VisualId")]
        public void AStageBuiltForAnotherEnemyBodyDoesNotFit(float radius, float height, string visualId)
        {
            _stage = TopDownStage.Create(new TopDownGame(TopDownContent.Default), null);
            var grunt = TopDownEnemyCatalog.Default.Kinds[0];
            var kinds = new System.Collections.Generic.List<TopDownEnemySpec>(TopDownEnemyCatalog.Default.Kinds);
            kinds[0] = new TopDownEnemySpec(
                grunt.Id, grunt.BehaviorId, grunt.NameKey, visualId, grunt.MaxHealth, radius, height, grunt.MoveSpeed, grunt.Attack);
            var content = new TopDownContent(
                TopDownSpec.Default,
                TopDownUses.DefaultStamina,
                new TopDownEnemyCatalog(kinds),
                TopDownBrain.DefaultTrees,
                TopDownLayoutSpec.Default);
            var other = new TopDownGame(content);

            Assert.That(_stage.Fits(other), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(other));
        }
    }
}
