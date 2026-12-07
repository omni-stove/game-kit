using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using TopDown.Core;
using TopDown.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TopDown.Tests
{
    public sealed class LookTests
    {
        private const string MarkerName = "Marker";

        private readonly List<Object> _made = new List<Object>();
        private ArenaStage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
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
            foreach (var look in new[] { new Look(), new Look(null, null, null, null, null, null, null, null) })
            {
                Assert.That(look.Floor.IsSet, Is.False);
                Assert.That(look.Wall.IsSet, Is.False);
                Assert.That(look.Door.IsSet, Is.False);
                Assert.That(look.Player.IsSet, Is.False);
                Assert.That(look.Enemy.IsSet, Is.False);
                Assert.That(look.HealthBar.IsSet, Is.False);
                Assert.That(look.Material.IsSet, Is.False);
                Assert.That(look.Enemies, Is.Empty);
                Assert.That(look.EnemyPrefab("enemy.grunt"), Is.Null);
                Assert.That(look.EnemyPrefab(null), Is.Null);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var game = new Game(Content.Default);

            _stage = ArenaStage.Create(game, new Look());

            AssertStandIn(_stage.Floors[0].Find(ArenaStage.BodyName), ArenaStage.FloorColor);
            AssertStandIn(_stage.Walls[0].Find(ArenaStage.BodyName), ArenaStage.WallColor);
            AssertStandIn(_stage.Doors[0].Find(ArenaStage.BodyName), ArenaStage.DoorColor);
            AssertStandIn(_stage.Player.Find(ArenaStage.BodyName), ArenaStage.PlayerColor);
            AssertStandIn(_stage.Player.Find(ArenaStage.BarName).Find(ArenaStage.BodyName), ArenaStage.BarColor);
            for (var i = 0; i < _stage.Enemies.Count; i++)
            {
                AssertStandIn(_stage.Enemies[i].Find(ArenaStage.BodyName), ArenaStage.EnemyColor);
            }
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var floor = Prefab("CustomFloor");
            var wall = Prefab("CustomWall");
            var door = Prefab("CustomDoor");
            var player = Prefab("CustomPlayer");
            var enemy = Prefab("CustomEnemy");
            var bar = Prefab("CustomBar");
            var look = new Look(floor, wall, door, player, enemy, null, bar);
            var game = new Game(Content.Default);

            _stage = ArenaStage.Create(game, look);

            Assert.That(look.Floor.Asset, Is.SameAs(floor));
            Assert.That(look.Wall.Asset, Is.SameAs(wall));
            Assert.That(look.Door.Asset, Is.SameAs(door));
            Assert.That(look.Player.Asset, Is.SameAs(player));
            Assert.That(look.Enemy.Asset, Is.SameAs(enemy));
            Assert.That(look.HealthBar.Asset, Is.SameAs(bar));
            AssertSwappedIn(_stage.Floors[0].Find(ArenaStage.BodyName));
            AssertSwappedIn(_stage.Walls[0].Find(ArenaStage.BodyName));
            AssertSwappedIn(_stage.Doors[0].Find(ArenaStage.BodyName));
            AssertSwappedIn(_stage.Player.Find(ArenaStage.BodyName));
            Assert.That(_stage.Player.Find(ArenaStage.FacingName), Is.Null, "the facing mark is only added to the stand-in capsule");
            AssertSwappedIn(_stage.Player.Find(ArenaStage.BarName).Find(ArenaStage.BodyName));
            for (var i = 0; i < _stage.Enemies.Count; i++)
            {
                AssertSwappedIn(_stage.Enemies[i].Find(ArenaStage.BodyName));
                AssertSwappedIn(_stage.Enemies[i].Find(ArenaStage.BarName).Find(ArenaStage.BodyName));
            }
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);
            var look = new Look(material: material);

            _stage = ArenaStage.Create(new Game(Content.Default), look);

            Assert.That(look.Material.Asset, Is.SameAs(material));
            Assert.That(_stage.Walls[0].Find(ArenaStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_stage.Player.Find(ArenaStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void AnEnemyWithoutItsOwnEntryUsesTheSharedEnemyPrefab()
        {
            var shared = Prefab("SharedEnemy");
            var stalker = Prefab("CustomStalker");
            var look = new Look(
                enemy: shared,
                enemies: new[]
                {
                    null,
                    new LookEntry<GameObject>("enemy.grunt", null),
                    new LookEntry<GameObject>("enemy.stalker", stalker),
                });

            Assert.That(look.EnemyPrefab("enemy.stalker"), Is.SameAs(stalker));
            Assert.That(look.EnemyPrefab("enemy.grunt"), Is.SameAs(shared), "an entry with no prefab does not hide the shared one");
            Assert.That(look.EnemyPrefab("ENEMY.STALKER"), Is.SameAs(shared), "visual ids are matched exactly");
            Assert.That(look.EnemyPrefab(string.Empty), Is.SameAs(shared));
            Assert.That(look.EnemyPrefab(null), Is.SameAs(shared));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var player = Prefab("GonePlayer");
            var look = new Look(player: player);
            Object.DestroyImmediate(player);

            _stage = ArenaStage.Create(new Game(Content.Default), look);

            Assert.That(look.Player.IsSet, Is.False);
            AssertStandIn(_stage.Player.Find(ArenaStage.BodyName), ArenaStage.PlayerColor);
        }

        [Test]
        public void AnEmptyEntryHasNoVisualIdAndNoPrefab()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
                Assert.That(entry.Asset.Asset, Is.Null);
            }
        }

        [Test]
        public void ASetEntryKeepsItsVisualIdAndPrefab()
        {
            var prefab = Prefab("CustomGrunt");

            var entry = new LookEntry<GameObject>("enemy.grunt", prefab);

            Assert.That(entry.Id, Is.EqualTo("enemy.grunt"));
            Assert.That(entry.Asset.IsSet, Is.True);
            Assert.That(entry.Asset.Asset, Is.SameAs(prefab));
        }

        private GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerName).transform.SetParent(prefab.transform, false);
            _made.Add(prefab);
            return prefab;
        }

        private static void AssertStandIn(Transform body, Color color)
        {
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponent<StandInTint>(), Is.Not.Null, body.parent.name);
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(color), body.parent.name);
            Assert.That(body.Find(MarkerName), Is.Null, body.parent.name);
        }

        private static void AssertSwappedIn(Transform body)
        {
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponent<StandInTint>(), Is.Null, body.parent.name);
            Assert.That(body.Find(MarkerName), Is.Not.Null, body.parent.name + " is a copy of the set prefab");
        }
    }
}
