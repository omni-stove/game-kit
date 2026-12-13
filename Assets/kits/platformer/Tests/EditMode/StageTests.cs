using System.Collections.Generic;
using GameKit.Core;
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

        [Test]
        public void StandInsHaveNoFlipbookToPlay()
        {
            var game = new Game(Content.Default);
            var stage = Create(game, new Look());

            game.Step(new InputFrame(1f, false, false, false));
            stage.Sync(game);

            Assert.That(stage.PlayerFlipbook, Is.Null);
            Assert.That(stage.EnemyFlipbooks, Has.Count.EqualTo(stage.Enemies.Count));
            Assert.That(stage.EnemyFlipbooks, Has.All.Null);
            Assert.That(IsStandIn(stage.Player), Is.True);
        }

        [Test]
        public void ASwappedInModelWithoutAFlipbookHasNoneToPlay()
        {
            var game = new Game(TwoRooms());

            var stage = Create(game, new Look(player: Prefab("CustomPlayer")));

            Assert.That(stage.PlayerFlipbook, Is.Null);
        }

        [Test]
        public void ThePlayerFlipbookFollowsTheStateOfTheGame()
        {
            var game = new Game(TwoRooms());
            var stage = Create(game, new Look(player: FlipbookPrefab("FlipbookPlayer", ActorStates.All)));
            var flipbook = stage.PlayerFlipbook;
            Assert.That(flipbook, Is.Not.Null);

            game.Step(InputFrame.None);
            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo(ActorStates.Idle));
            Assert.That(flipbook.Renderer.sprite.name, Is.EqualTo(ActorStates.Idle));

            for (var i = 0; i < 3; i++)
            {
                game.Step(new InputFrame(1f, false, false, false));
            }

            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo(ActorStates.Run));

            game.Step(new InputFrame(0f, true, true, false));
            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo(ActorStates.Jump));

            game.Step(new InputFrame(0f, false, true, false, true));
            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo(ActorStates.Attack));
            Assert.That(flipbook.Renderer.sprite.name, Is.EqualTo(ActorStates.Attack));
        }

        [Test]
        public void AStateMissingFromTheTableKeepsTheClipPlaying()
        {
            var states = new FlipbookStateMap(new[] { new FlipbookStateClip(ActorStates.Idle, "stand") });
            var game = new Game(TwoRooms(new Spec(flipbookStates: states)));
            var stage = Create(game, new Look(player: FlipbookPrefab("FlipbookPlayer", "stand")));
            var flipbook = stage.PlayerFlipbook;

            Assert.That(flipbook.ClipId, Is.Empty, "falling at the start is not in the table");

            game.Step(InputFrame.None);
            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo("stand"));

            game.Step(new InputFrame(0f, true, true, false));
            stage.Sync(game);
            Assert.That(ActorStates.Of(game), Is.EqualTo(ActorStates.Jump));
            Assert.That(flipbook.ClipId, Is.EqualTo("stand"));
        }

        [Test]
        public void ADefeatedEnemyStaysUntilItsDefeatClipEnds()
        {
            var prefab = FlipbookPrefab("FlipbookWalker", ActorStates.All);
            var clips = new TextAsset("{\"clips\": [{\"id\": \"defeated\", \"wrap\": \"Once\"}]}");
            _made.Add(clips);
            prefab.GetComponent<SpriteFlipbook>().Clips = clips;
            var game = new Game(Content.Default);
            var stage = Create(game, new Look(entries: new[] { new LookEntry<GameObject>("enemy.walker", prefab) }));
            var enemy = game.Enemies[0];
            var flipbook = stage.EnemyFlipbooks[0];
            Assert.That(flipbook, Is.Not.Null);

            enemy.Health.TakeDamage(enemy.Health.Max);
            stage.Sync(game);
            Assert.That(flipbook.ClipId, Is.EqualTo(ActorStates.Defeated));
            Assert.That(stage.Enemies[0].gameObject.activeSelf, Is.True, "the defeat clip is still playing");

            flipbook.Advance(1f);
            stage.Sync(game);
            Assert.That(stage.Enemies[0].gameObject.activeSelf, Is.False, "the defeat clip has ended");
        }

        [Test]
        public void ADefeatedEnemyWithoutADefeatClipIsHiddenAtOnce()
        {
            var prefab = FlipbookPrefab("FlipbookWalker", ActorStates.Idle, ActorStates.Run, ActorStates.Fall);
            var game = new Game(Content.Default);
            var stage = Create(game, new Look(entries: new[] { new LookEntry<GameObject>("enemy.walker", prefab) }));
            var enemy = game.Enemies[0];

            enemy.Health.TakeDamage(enemy.Health.Max);
            stage.Sync(game);

            Assert.That(stage.Enemies[0].gameObject.activeSelf, Is.False);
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

        private GameObject FlipbookPrefab(string name, params string[] clipIds)
        {
            return FlipbookPrefab(name, (IReadOnlyList<string>)clipIds);
        }

        // クリップごとに 1 コマの絵を入れ、絵の名前をクリップの Id にして、どのクリップの絵が出ているかを見分ける。
        private GameObject FlipbookPrefab(string name, IReadOnlyList<string> clipIds)
        {
            var prefab = Prefab(name);
            prefab.AddComponent<SpriteRenderer>();
            var flipbook = prefab.AddComponent<SpriteFlipbook>();
            var texture = new Texture2D(2, 2);
            _made.Add(texture);
            foreach (var clipId in clipIds)
            {
                var sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), Vector2.zero);
                sprite.name = clipId;
                _made.Add(sprite);
                flipbook.SetFrames(clipId, new[] { sprite });
            }

            return prefab;
        }
    }
}
