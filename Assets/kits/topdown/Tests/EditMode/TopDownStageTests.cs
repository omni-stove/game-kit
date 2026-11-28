using System;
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
                Assert.That(body.GetComponent<TopDownTint>().Color, Is.EqualTo(TopDownShapes.WallColor));
                Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(TopDownShapes.CubeMesh)));
            }

            var player = _stage.Player.Find(TopDownStage.BodyName);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(TopDownShapes.CapsuleMesh)));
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
                Assert.That(body.GetComponent<TopDownTint>() == null, Is.EqualTo(swapped), game.Enemies[i].Spec.Id);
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
    }
}
