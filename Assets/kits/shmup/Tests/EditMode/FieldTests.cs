using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Shmup.Tests
{
    public sealed class FieldTests
    {
        private const string MarkerName = "Marker";

        // 既定のステージは 1 秒で最初の敵が出るので、その倍の刻みを回しても出なければ失敗にする。
        private const int _stepsToFirstEnemy = 120;

        private readonly List<Object> _made = new List<Object>();
        private Field _field;

        [TearDown]
        public void TearDown()
        {
            if (_field != null)
            {
                Object.DestroyImmediate(_field.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void AnEmptyLookHasNothingToSwapIn()
        {
            foreach (var look in new[] { new Look(), new Look(null, null, null) })
            {
                Assert.That(look.Field.IsSet, Is.False);
                Assert.That(look.Material.IsSet, Is.False);
                Assert.That(look.Entries, Is.Empty);
                Assert.That(look.Prefab(Spec.DefaultPlayerVisualId), Is.Null);
                Assert.That(look.Prefab(null), Is.Null);
            }
        }

        [Test]
        public void AnEntryIsFoundOnlyByItsExactVisualIdAndOnlyWithAPrefab()
        {
            var ship = Prefab("CustomShip");
            var look = new Look(new[] { null, new LookEntry<GameObject>("enemy.drone", null), new LookEntry<GameObject>("player.ship", ship) });

            Assert.That(look.Prefab("player.ship"), Is.SameAs(ship));
            Assert.That(look.Prefab("PLAYER.SHIP"), Is.Null, "visual ids are matched exactly");
            Assert.That(look.Prefab("enemy.drone"), Is.Null, "an entry with no prefab is a stand-in");
            Assert.That(look.Prefab(string.Empty), Is.Null);
        }

        [Test]
        public void AnEmptyEntryHasNoVisualIdAndNoPrefab()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var game = GameWithAnEnemy();

            _field = Field.Create(game, new Look());

            AssertStandIn(_field.Background, Field.BackgroundColor, StandInShapes.Quad());
            AssertStandIn(_field.Player, Field.PlayerColor, StandInShapes.Triangle());
            AssertStandIn(_field.Hitbox, Field.HitboxColor, StandInShapes.Circle());
            AssertStandIn(_field.Bomb, Field.BombColor, StandInShapes.Circle());
            AssertStandIn(_field.EnemyView(game.Enemies[0].Index), Field.EnemyColor, StandInShapes.Circle());
            Assert.That(_field.BackgroundBody.localScale, Is.EqualTo(new Vector3(game.Spec.FieldWidth, game.Spec.FieldHeight, 1f)));
            Assert.That(_field.PlayerBody.localScale, Is.EqualTo(Vector3.one * (game.Spec.PlayerEdge * 2f)));
            Assert.That(_field.BombBody, Is.SameAs(_field.Bomb.Find(Field.BodyName)));
            Assert.That(_field.HitboxBody.localScale, Is.EqualTo(Vector3.one * (game.Spec.HitRadius * 2f)));
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var game = GameWithAnEnemy();
            var enemyVisualId = game.Enemies[0].Spec.VisualId;
            var look = new Look(
                new[]
                {
                    new LookEntry<GameObject>(game.Spec.PlayerVisualId, Prefab("CustomShip")),
                    new LookEntry<GameObject>(game.Spec.HitboxVisualId, Prefab("CustomHitbox")),
                    new LookEntry<GameObject>(game.Spec.BombVisualId, Prefab("CustomBomb")),
                    new LookEntry<GameObject>(enemyVisualId, Prefab("CustomEnemy")),
                },
                Prefab("CustomField"));

            _field = Field.Create(game, look);

            AssertSwappedIn(_field.Background);
            AssertSwappedIn(_field.Player);
            AssertSwappedIn(_field.Hitbox);
            AssertSwappedIn(_field.Bomb);
            AssertSwappedIn(_field.EnemyView(game.Enemies[0].Index));
            Assert.That(
                _field.EnemyView(game.Enemies[0].Index).Find(Field.BodyName).localScale,
                Is.EqualTo(Vector3.one * (game.Enemies[0].Spec.Radius * 2f)),
                "a swapped-in prefab of diameter 1 is stretched to the enemy");
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);

            _field = Field.Create(new Game(Content.Default), new Look(material: material));

            Assert.That(_field.PlayerBody.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_field.Background.Find(Field.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var ship = Prefab("GoneShip");
            var look = new Look(new[] { new LookEntry<GameObject>(Spec.DefaultPlayerVisualId, ship) });
            Object.DestroyImmediate(ship);

            _field = Field.Create(new Game(Content.Default), look);

            AssertStandIn(_field.Player, Field.PlayerColor, StandInShapes.Triangle());
        }

        [Test]
        public void ThePiecesFollowThePlayer()
        {
            var game = new Game(Content.Default);
            _field = Field.Create(game, new Look());
            Assert.That(_field.Hitbox.gameObject.activeSelf, Is.False, "the hitbox shows only while focused");
            Assert.That(_field.Bomb.gameObject.activeSelf, Is.False);

            game.Step(new InputFrame(new System.Numerics.Vector2(1f, 0f), true, false, true));
            _field.Sync(game);

            var at = game.Player.Position;
            Assert.That(_field.Player.localPosition, Is.EqualTo(new Vector3(at.X, at.Y, Field.PlayerDepth)));
            Assert.That(_field.Hitbox.gameObject.activeSelf, Is.True);
            Assert.That(_field.Hitbox.localPosition, Is.EqualTo(new Vector3(at.X, at.Y, Field.HitboxDepth)));
            Assert.That(_field.Bomb.gameObject.activeSelf, Is.True, "the bomb shows while it lasts");

            game.Step(InputFrame.None);
            _field.Sync(game);

            Assert.That(_field.Hitbox.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void TheShipStaysVisibleWhileBombingAndBlinksOnlyAfterAHit()
        {
            var game = new Game(Content.Default);
            _field = Field.Create(game, new Look());
            var bomb = new InputFrame(System.Numerics.Vector2.Zero, false, false, true);

            game.Step(bomb);
            while (game.Player.IsBombing)
            {
                _field.Sync(game);
                Assert.That(_field.PlayerBody.gameObject.activeSelf, Is.True, "a bomb without a hit does not blink");
                game.Step(InputFrame.None);
            }

            var hit = GameWithAnEnemy();
            var enemy = hit.Enemies[0];
            Object.DestroyImmediate(_field.gameObject);
            _field = Field.Create(hit, new Look());
            var hidden = false;
            for (var i = 0; i < _stepsToFirstEnemy * 4 && !hidden && !hit.IsOver; i++)
            {
                var to = enemy.Position - hit.Player.Position;
                hit.Step(new InputFrame(to.LengthSquared() > 1f ? System.Numerics.Vector2.Normalize(to) : System.Numerics.Vector2.Zero, false, false, false));
                _field.Sync(hit);
                hidden = !_field.PlayerBody.gameObject.activeSelf;
            }

            Assert.That(hit.Player.Lives, Is.LessThan(hit.Spec.Lives), "the player was hit");
            Assert.That(hidden, Is.True, "the ship blinks after a hit");
        }

        [Test]
        public void EnemiesAppearAndAreClearedForANewGame()
        {
            var game = GameWithAnEnemy();
            _field = Field.Create(game, new Look());
            Assert.That(_field.EnemyViewCount, Is.EqualTo(game.Enemies.Count));
            var enemy = game.Enemies[0];
            Assert.That(
                _field.EnemyView(enemy.Index).localPosition,
                Is.EqualTo(new Vector3(enemy.Position.X, enemy.Position.Y, Field.EnemyDepth)));

            var next = new Game(game.Content);
            _field.Bind(next);

            Assert.That(_field.EnemyViewCount, Is.EqualTo(0));
            Assert.That(_field.EnemyView(enemy.Index), Is.Null);
            Assert.Throws<System.ArgumentException>(() => _field.Bind(new Game(new Content(new Spec(lives: 9), PatternCatalog.Default, EnemyCatalog.Default, StageSpec.Default))));
        }

        [Test]
        public void ShotsAndEnemyBulletsAreCollectedWithoutGameObjects()
        {
            var game = GameWithAnEnemy();
            var shoot = new InputFrame(System.Numerics.Vector2.Zero, false, true, false);
            for (var i = 0; i < 10; i++)
            {
                game.Step(shoot);
            }

            while (game.EnemyBullets.Count == 0 && !game.IsOver && game.Steps < _stepsToFirstEnemy * 4)
            {
                game.Step(shoot);
            }

            _field = Field.Create(game, new Look());
            var children = _field.transform.childCount;

            Assert.That(game.EnemyBullets.Count, Is.GreaterThan(0));
            Assert.That(_field.EnemyBullets.Count, Is.EqualTo(game.EnemyBullets.Count));
            Assert.That(_field.Shots.Count, Is.EqualTo(game.Shots.Count + game.FocusShots.Count));
            Assert.That(_field.Shots.Count, Is.GreaterThan(0));
            Assert.That(children, Is.EqualTo(4 + game.Enemies.Count), "background, bomb, player, hitbox and one per enemy");
        }

        [TestCase(1f, 224f)]
        [TestCase(2f, 224f)]
        [TestCase(0.5f, 384f)]
        public void TheCameraFramesTheWholeFieldStraightOn(float aspect, float size)
        {
            var camera = new GameObject("FrameCamera").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            camera.aspect = aspect;

            Field.Frame(camera, Spec.Default);

            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.orthographicSize, Is.EqualTo(size).Within(1e-4f));
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(192f, 224f, -Field.CameraDistance)));
            Assert.That(camera.transform.rotation, Is.EqualTo(Quaternion.identity));
        }

        private static Game GameWithAnEnemy()
        {
            var game = new Game(Content.Default);
            while (game.Enemies.Count == 0 && game.Steps < _stepsToFirstEnemy)
            {
                game.Step(InputFrame.None);
            }

            Assert.That(game.Enemies, Is.Not.Empty, "an enemy appeared");
            return game;
        }

        private GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerName).transform.SetParent(prefab.transform, false);
            _made.Add(prefab);
            return prefab;
        }

        private static void AssertStandIn(Transform piece, Color color, Mesh mesh)
        {
            Assert.That(piece, Is.Not.Null);
            var body = piece.Find(Field.BodyName);
            Assert.That(body, Is.Not.Null, piece.name);
            Assert.That(body.GetComponent<StandInTint>(), Is.Not.Null, piece.name);
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(color), piece.name);
            Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh), piece.name);
            Assert.That(body.Find(MarkerName), Is.Null, piece.name);
        }

        private static void AssertSwappedIn(Transform piece)
        {
            Assert.That(piece, Is.Not.Null);
            var body = piece.Find(Field.BodyName);
            Assert.That(body, Is.Not.Null, piece.name);
            Assert.That(body.GetComponent<StandInTint>(), Is.Null, piece.name);
            Assert.That(body.Find(MarkerName), Is.Not.Null, piece.name + " is a copy of the set prefab");
        }
    }
}
