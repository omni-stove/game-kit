using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Platformer.Tests
{
    public sealed class StageTests
    {
        private const string MarkerName = "Marker";

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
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
        public void AnEmptyLookBuildsAStandInForEveryPiece()
        {
            var game = new Game(Content.Default);

            var stage = Create(game, new Look());

            Assert.That(stage.Room, Is.SameAs(game.Room));
            Assert.That(stage.Tiles, Has.Count.EqualTo(FilledTiles(game.Grid)));
            foreach (var tile in stage.Tiles)
            {
                Assert.That(IsStandIn(tile), Is.True, tile.name);
            }

            Assert.That(stage.Pickups, Has.Count.EqualTo(game.Room.Pickups.Count));
            Assert.That(stage.SavePoints, Has.Count.EqualTo(game.Room.SavePoints.Count));
            Assert.That(stage.Enemies, Has.Count.EqualTo(game.Enemies.Count));
            foreach (var piece in new[] { stage.Player, stage.Backdrop, stage.Pickups[0], stage.SavePoints[0], stage.Enemies[0] })
            {
                Assert.That(IsStandIn(piece), Is.True, piece.name);
            }
        }

        [Test]
        public void SetPrefabsAreUsedInsteadOfStandIns()
        {
            var look = new Look(
                solid: Prefab("CustomSolid"),
                player: Prefab("CustomPlayer"),
                savePoint: Prefab("CustomSavePoint"),
                entries: new[]
                {
                    new LookEntry<GameObject>("enemy.walker", Prefab("CustomWalker")),
                    new LookEntry<GameObject>("ability.dash", Prefab("CustomDashOrb")),
                    new LookEntry<GameObject>("room.entry", Prefab("CustomEntryBackdrop")),
                });
            var game = new Game(Content.Default);

            var stage = Create(game, look);

            foreach (var piece in new[] { stage.Tiles[0], stage.Player, stage.SavePoints[0], stage.Enemies[0], stage.Pickups[0], stage.Backdrop })
            {
                Assert.That(IsSwappedIn(piece), Is.True, piece.name);
            }
        }

        [Test]
        public void AnEntryForAnotherVisualIdLeavesAStandIn()
        {
            var look = new Look(entries: new[] { new LookEntry<GameObject>("enemy.chaser", Prefab("CustomChaser")), new LookEntry<GameObject>("enemy.walker", null) });
            var game = new Game(Content.Default);

            var stage = Create(game, look);

            Assert.That(game.Enemies[0].Spec.VisualId, Is.EqualTo("enemy.walker"));
            Assert.That(IsStandIn(stage.Enemies[0]), Is.True);
        }

        [Test]
        public void EachTileKindTakesItsOwnPrefab()
        {
            var game = new Game(TwoRooms());

            var stage = Create(game, new Look(platform: Prefab("CustomPlatform"), spike: Prefab("CustomSpike")));

            Assert.That(stage.Tiles, Has.Count.EqualTo(18));
            var swapped = 0;
            var standIns = 0;
            foreach (var tile in stage.Tiles)
            {
                swapped += IsSwappedIn(tile) ? 1 : 0;
                standIns += IsStandIn(tile) ? 1 : 0;
            }

            Assert.That(swapped, Is.EqualTo(2), "the platform and the spike");
            Assert.That(standIns, Is.EqualTo(16), "the solid tiles");
        }

        [Test]
        public void ThePlayerStandsAtItsFeetAndTurnsToFaceLeft()
        {
            var game = new Game(TwoRooms());
            var stage = Create(game, new Look());

            Assert.That(stage.Player.localPosition, Is.EqualTo(new Vector3(1.5f, 1f, 0f)));
            Assert.That(stage.Player.localRotation, Is.EqualTo(Quaternion.identity));

            game.Step(new InputFrame(-1f, false, false, false));
            stage.Sync(game);

            Assert.That(game.Player.Facing, Is.EqualTo(-1));
            Assert.That(Quaternion.Angle(stage.Player.localRotation, Quaternion.Euler(0f, 180f, 0f)), Is.LessThan(0.01f));
        }

        [Test]
        public void CrossingIntoTheNextRoomRebuildsTheRoom()
        {
            var game = new Game(TwoRooms());
            var stage = Create(game, new Look());

            for (var i = 0; i < 120 && game.Room.Id == "a"; i++)
            {
                game.Step(new InputFrame(1f, false, false, false));
            }

            Assert.That(game.Room.Id, Is.EqualTo("b"), "running right leaves room a");
            Assert.That(stage.Shows(game), Is.False);

            stage.Sync(game);

            Assert.That(stage.Shows(game), Is.True);
            Assert.That(stage.Room.Id, Is.EqualTo("b"));
            Assert.That(stage.Tiles, Has.Count.EqualTo(12));
            Assert.That(stage.Pickups, Is.Empty);
            Assert.That(stage.SavePoints, Is.Empty);
            Assert.That(Children(stage.transform, Stage.RoomName), Is.EqualTo(1), "the room left behind is gone");
        }

        [Test]
        public void ATakenPickupIsHidden()
        {
            var game = new Game(TwoRooms());
            var stage = Create(game, new Look());
            Assert.That(stage.Pickups[0].gameObject.activeSelf, Is.True);

            game.Step(InputFrame.None);
            stage.Sync(game);

            Assert.That(game.IsTaken("dash-orb"), Is.True);
            Assert.That(stage.Pickups[0].gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AnotherGameIsShownWithOnePlayer()
        {
            var stage = Create(new Game(Content.Default), new Look());
            var next = new Game(TwoRooms());

            stage.Sync(next);

            Assert.That(stage.Game, Is.SameAs(next));
            Assert.That(stage.Room.Id, Is.EqualTo("a"));
            Assert.That(Children(stage.transform, Stage.PlayerName), Is.EqualTo(1));
            Assert.That(Children(stage.transform, Stage.RoomName), Is.EqualTo(1));
        }

        [Test]
        public void TheAttackIsShownOnlyWhileItHits()
        {
            var game = new Game(TwoRooms());
            var stage = Create(game, new Look());
            Assert.That(stage.Attack.gameObject.activeSelf, Is.False);

            game.Step(new InputFrame(0f, false, false, false, true));
            stage.Sync(game);

            Assert.That(game.AttackBox.HasValue, Is.True);
            Assert.That(stage.Attack.gameObject.activeSelf, Is.True);
            Assert.That(stage.Attack.localScale.x, Is.EqualTo(game.Spec.AttackReach));
        }

        [Test]
        public void ThePlayerBlinksWhileInvulnerableAtTheIntervalTheTuningGives()
        {
            var game = new Game(TwoRooms(new Spec(blinkSeconds: 0.5f)));
            var stage = Create(game, new Look());

            Assert.That(stage.PlayerBody.gameObject.activeSelf, Is.True);

            game.Invulnerability.Start(1.4f);
            stage.Sync(game);
            Assert.That(stage.PlayerBody.gameObject.activeSelf, Is.True, "the first half second of 1.4 left is shown");

            game.Invulnerability.Start(0.9f);
            stage.Sync(game);
            Assert.That(stage.PlayerBody.gameObject.activeSelf, Is.False, "the next half second is hidden");

            game.Invulnerability.Clear();
            stage.Sync(game);
            Assert.That(stage.PlayerBody.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void ThePlayerBodyIsTheSwappedInModel()
        {
            var player = Prefab("CustomPlayer");
            var game = new Game(TwoRooms());

            var stage = Create(game, new Look(player: player));

            Assert.That(stage.PlayerBody.parent, Is.SameAs(stage.Player));
            Assert.That(stage.PlayerBody.Find(MarkerName), Is.Not.Null);
        }

        private static Content TwoRooms()
        {
            return TwoRooms(Spec.Default);
        }

        // a の右の出口から b へ出られる 2 部屋と、たどり着けないゴールの c。a には 3 種類のマスと、始まりの所に取得物を置く。
        private static Content TwoRooms(Spec spec)
        {
            var a = new RoomSpec(
                "a",
                new[]
                {
                    "######",
                    "#^.-.#",
                    "#.....",
                    "#.....",
                    "######",
                },
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 2, "b", "west") },
                pickups: new[] { new PickupSpec("dash-orb", AbilityCatalog.DashId, new Spot(1, 1)) },
                savePoints: new[] { new SavePointSpec("a-save", new Spot(3, 1)) });
            var b = new RoomSpec(
                "b",
                new[]
                {
                    "#####",
                    "....#",
                    "....#",
                    "#####",
                },
                exits: new[] { new ExitSpec("west", ExitSide.Left, 1, 2, "a", "east") });
            var c = new RoomSpec("c", new[] { "###", "#.#", "###" });
            var map = new MapSpec(new[] { a, b, c }, "a", new Spot(1, 1), "c");
            return new Content(spec, AbilityCatalog.Default, EnemyCatalog.Default, Brain.DefaultTrees, map);
        }

        private static int FilledTiles(TileGrid grid)
        {
            var count = 0;
            for (var row = 0; row < grid.Rows; row++)
            {
                for (var column = 0; column < grid.Columns; column++)
                {
                    count += grid[column, row] != Tile.Empty ? 1 : 0;
                }
            }

            return count;
        }

        private static bool IsStandIn(Transform piece)
        {
            var body = piece.Find(Stage.BodyName);
            return body != null && body.GetComponentInChildren<StandInTint>(true) != null && body.Find(MarkerName) == null;
        }

        private static bool IsSwappedIn(Transform piece)
        {
            var body = piece.Find(Stage.BodyName);
            return body != null && body.Find(MarkerName) != null && body.GetComponentInChildren<StandInTint>(true) == null;
        }

        private static int Children(Transform parent, string name)
        {
            var count = 0;
            foreach (Transform child in parent)
            {
                count += child.name == name ? 1 : 0;
            }

            return count;
        }

        private Stage Create(Game game, Look look)
        {
            var stage = Stage.Create(game, look);
            _made.Add(stage.gameObject);
            return stage;
        }

        // 差し替えたものと仮の形を見分けるため、差し替えのプレハブには印の子を付ける。
        private GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerName).transform.SetParent(prefab.transform, false);
            _made.Add(prefab);
            return prefab;
        }
    }
}
