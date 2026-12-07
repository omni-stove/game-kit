using System;
using System.Collections.Generic;
using Action3D.Core;
using Action3D.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Action3D.Tests
{
    public sealed class StageViewTests
    {
        private const string MarkerName = "Marker";
        private const float Tolerance = 1e-4f;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<StageView> _views = new List<StageView>();

        [TearDown]
        public void TearDown()
        {
            foreach (var view in _views)
            {
                if (view != null)
                {
                    Object.DestroyImmediate(view.gameObject);
                }
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _views.Clear();
            _made.Clear();
        }

        [Test]
        public void AnEmptyLookHasNothingToSwapIn()
        {
            foreach (var look in new[] { new Look(), new Look(null, null, null, null, null, null, null, null, null, null, null) })
            {
                Assert.That(look.Block.IsSet || look.Platform.IsSet || look.Door.IsSet || look.Checkpoint.IsSet || look.Star.IsSet
                    || look.Coin.IsSet || look.Player.IsSet || look.Enemy.IsSet || look.Material.IsSet, Is.False);
                Assert.That(look.StageBlocks, Is.Empty);
                Assert.That(look.Enemies, Is.Empty);
                Assert.That(look.BlockPrefab(ViewWorld.StageVisualId), Is.Null);
                Assert.That(look.EnemyPrefab(ViewWorld.WalkerVisualId), Is.Null);
                Assert.That(look.EnemyPrefab(null), Is.Null);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var view = Create(new Game(ViewWorld.Content()), new Look());

            Assert.That(view.Blocks, Has.Count.EqualTo(2));
            Assert.That(view.Platforms, Has.Count.EqualTo(1));
            Assert.That(view.Doors, Has.Count.EqualTo(1));
            Assert.That(view.Checkpoints, Has.Count.EqualTo(1));
            Assert.That(view.Stars, Has.Count.EqualTo(2));
            Assert.That(view.Coins, Has.Count.EqualTo(2));
            Assert.That(view.Enemies, Has.Count.EqualTo(2));
            AssertStandIn(view.Blocks[0], StageView.BlockColor);
            AssertStandIn(view.Platforms[0], StageView.PlatformColor);
            AssertStandIn(view.Doors[0], StageView.ClosedDoorColor);
            AssertStandIn(view.Checkpoints[0], StageView.CheckpointColor);
            AssertStandIn(view.Stars[0], StageView.StarColor);
            AssertStandIn(view.Coins[0], StageView.CoinColor);
            AssertStandIn(view.Enemies[0], StageView.EnemyColor);
            AssertStandIn(view.Player, StageView.PlayerColor);
            Assert.That(view.Player.Find(StageView.FacingName), Is.Not.Null, "the stand-in capsule shows which way it faces");
            Assert.That(view.Figure, Is.Null);
        }

        [Test]
        public void TheStandInStarIsAStarAndTheOtherPickupsAreNot()
        {
            var view = Create(new Game(ViewWorld.Content()), new Look());

            Assert.That(Body(view.Stars[0]).GetComponent<MeshFilter>().sharedMesh, Is.SameAs(StandInShapes.StarMesh()));
            Assert.That(Body(view.Stars[0]).localScale.x, Is.EqualTo(Spec.Default.PickupRadius).Within(Tolerance), "the star is as wide as the box it is taken in");
            Assert.That(Body(view.Coins[0]).GetComponent<MeshFilter>().sharedMesh, Is.Not.SameAs(StandInShapes.StarMesh()));
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var look = new Look(
                block: Prefab("CustomBlock"),
                platform: Prefab("CustomPlatform"),
                door: Prefab("CustomDoor"),
                checkpoint: Prefab("CustomCheckpoint"),
                star: Prefab("CustomStar"),
                coin: Prefab("CustomCoin"),
                player: Prefab("CustomPlayer"),
                enemy: Prefab("CustomEnemy"));

            var view = Create(new Game(ViewWorld.Content()), look);

            foreach (var piece in Everything(view))
            {
                AssertSwappedIn(piece);
            }

            Assert.That(view.Player.Find(StageView.FacingName), Is.Null, "the facing mark is only added to the stand-in capsule");
            Assert.That(view.Figure, Is.Null, "a model without a humanoid Animator is not driven by HumanFigure");
        }

        [Test]
        public void AStageAndAnEnemyKindWithTheirOwnEntryUseItOverTheSharedPrefab()
        {
            var sharedBlock = Prefab("SharedBlock");
            var testBlock = Prefab("TestStageBlock");
            var sharedEnemy = Prefab("SharedEnemy");
            var spiny = Prefab("CustomSpiny");
            var look = new Look(
                block: sharedBlock,
                stageBlocks: new[] { null, new LookEntry<GameObject>("stage.other", Prefab("OtherBlock")), new LookEntry<GameObject>(ViewWorld.StageVisualId, testBlock) },
                enemy: sharedEnemy,
                enemies: new[] { new LookEntry<GameObject>(ViewWorld.WalkerVisualId, null), new LookEntry<GameObject>(ViewWorld.SpinyVisualId, spiny) });

            Assert.That(look.BlockPrefab(ViewWorld.StageVisualId), Is.SameAs(testBlock));
            Assert.That(look.BlockPrefab("stage.unknown"), Is.SameAs(sharedBlock));
            Assert.That(look.EnemyPrefab(ViewWorld.SpinyVisualId), Is.SameAs(spiny));
            Assert.That(look.EnemyPrefab(ViewWorld.WalkerVisualId), Is.SameAs(sharedEnemy), "an entry with no prefab does not hide the shared one");
            Assert.That(look.EnemyPrefab("ENEMY.SPINY"), Is.SameAs(sharedEnemy), "visual ids are matched exactly");

            var view = Create(new Game(ViewWorld.Content()), look);

            Assert.That(Body(view.Blocks[0]).name, Is.EqualTo(StageView.BodyName));
            Assert.That(Body(view.Blocks[0]).Find(MarkerName + "TestStageBlock"), Is.Not.Null);
            Assert.That(Body(view.Enemies[0]).Find(MarkerName + "SharedEnemy"), Is.Not.Null, "the walker has no prefab of its own");
            Assert.That(Body(view.Enemies[1]).Find(MarkerName + "CustomSpiny"), Is.Not.Null);
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);

            var view = Create(new Game(ViewWorld.Content()), new Look(material: material));

            Assert.That(Body(view.Blocks[0]).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(Body(view.Stars[0]).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(Body(view.Player).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var star = Prefab("GoneStar");
            var look = new Look(star: star);
            Object.DestroyImmediate(star);

            var view = Create(new Game(ViewWorld.Content()), look);

            Assert.That(look.Star.IsSet, Is.False);
            AssertStandIn(view.Stars[0], StageView.StarColor);
        }

        [Test]
        public void EveryPieceIsPlacedWhereTheGameHasIt()
        {
            var game = new Game(ViewWorld.Content());

            var view = Create(game, new Look());

            Assert.That(view.StageId, Is.EqualTo(ViewWorld.HubId));
            AssertNear(view.Blocks[1].localPosition, new Vector3(5f, 1f, 5f));
            AssertNear(view.Blocks[1].localScale, new Vector3(2f, 2f, 2f));
            AssertNear(view.Blocks[0].localScale, new Vector3(40f, 1f, 40f));
            AssertNear(view.Platforms[0].localPosition, ViewWorld.LiftStart.ToUnity());
            AssertNear(view.Platforms[0].localScale, ViewWorld.LiftSize.ToUnity());
            AssertNear(view.Doors[0].localPosition, new Vector3(0f, 1.5f, 15.5f));
            AssertNear(view.Checkpoints[0].localPosition, new Vector3(0f, 0f, 8.5f), "the pad lies on the bottom of the area");
            AssertNear(view.Stars[1].localPosition, ViewWorld.SecondStar.At.ToUnity());
            AssertNear(view.Coins[0].localPosition, ViewWorld.FirstCoin.At.ToUnity());
            AssertNear(view.Enemies[1].localPosition, ViewWorld.SpinyAt.ToUnity());
            AssertNear(view.Player.localPosition, Vector3.zero);
        }

        [Test]
        public void SyncFollowsTheMovingPlatformAndTheEnemies()
        {
            var game = new Game(ViewWorld.Content());
            var view = Create(game, new Look());

            for (var i = 0; i < 30; i++)
            {
                game.Step(InputFrame.None);
            }

            view.Sync(game, 0f);

            Assert.That(view.Platforms[0].localPosition.y, Is.GreaterThan(ViewWorld.LiftStart.Y), "the lift goes up its path");
            AssertNear(view.Platforms[0].localPosition, game.Stage.Platforms[0].Center.ToUnity());
            AssertNear(view.Enemies[0].localPosition, game.Enemies[0].Feet.ToUnity());
            Assert.That(view.Enemies[0].localPosition.x, Is.GreaterThan(ViewWorld.WalkerAt.X), "the walker patrols toward +X");
        }

        [Test]
        public void ATakenCoinIsHiddenAndTheOthersStay()
        {
            var game = new Game(ViewWorld.Content());
            var view = Create(game, new Look());

            ViewWorld.PlaceAndStep(game, new System.Numerics.Vector3(ViewWorld.FirstCoin.At.X, 0f, ViewWorld.FirstCoin.At.Z));
            view.Sync(game, 0f);

            Assert.That(game.IsCoinTaken(ViewWorld.FirstCoin.Id), Is.True);
            Assert.That(view.Coins[0].gameObject.activeSelf, Is.False);
            Assert.That(view.Coins[1].gameObject.activeSelf, Is.True);
        }

        [Test]
        public void AStarTakenBeforeIsDimAndTheDoorItOpensIsLit()
        {
            var game = new Game(ViewWorld.Content());
            Create(game, new Look());

            ViewWorld.PlaceAndStep(game, new System.Numerics.Vector3(ViewWorld.FirstStar.At.X, 0f, ViewWorld.FirstStar.At.Z));
            var view = Create(game, new Look());

            Assert.That(game.StarCount, Is.EqualTo(1));
            Assert.That(Body(view.Stars[0]).GetComponent<StandInTint>().Color, Is.EqualTo(StageView.TakenStarColor));
            Assert.That(Body(view.Stars[1]).GetComponent<StandInTint>().Color, Is.EqualTo(StageView.StarColor));
            Assert.That(Body(view.Doors[0]).GetComponent<StandInTint>().Color, Is.EqualTo(StageView.OpenDoorColor), "the door needs 1 star");
        }

        [Test]
        public void ThePickupsSpinWithTheTimeGiven()
        {
            var game = new Game(ViewWorld.Content());
            var view = Create(game, new Look());

            view.Sync(game, 1f);

            Assert.That(Quaternion.Angle(view.Stars[0].localRotation, StageView.Yaw(Spec.DefaultPickupSpinDegreesPerSecond)), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(view.Coins[0].localRotation, StageView.Yaw(Spec.DefaultPickupSpinDegreesPerSecond)), Is.LessThan(0.01f));
        }

        [Test]
        public void ThePickupsSpinAtTheSpeedTheTuningGives()
        {
            var game = new Game(ViewWorld.Content(new Spec(pickupSpinDegreesPerSecond: 30f)));
            var view = Create(game, new Look());

            view.Sync(game, 2f);

            Assert.That(Quaternion.Angle(view.Stars[0].localRotation, StageView.Yaw(60f)), Is.LessThan(0.01f));
            Assert.That(Quaternion.Angle(view.Coins[0].localRotation, StageView.Yaw(60f)), Is.LessThan(0.01f));
        }

        [Test]
        public void ThePlayerBlinksWhileInvulnerableAtTheIntervalTheTuningGives()
        {
            var game = new Game(ViewWorld.Content(new Spec(blinkSeconds: 0.5f)));
            var view = Create(game, new Look());
            var renderers = view.Player.GetComponentsInChildren<Renderer>(true);

            game.Invulnerability.Start(1.4f);
            view.Sync(game, 0f);
            Assert.That(renderers, Has.All.Property(nameof(Renderer.enabled)).True, "the first half second of 1.4 left is shown");

            game.Invulnerability.Start(0.9f);
            view.Sync(game, 0f);
            Assert.That(renderers, Has.All.Property(nameof(Renderer.enabled)).False, "the next half second is hidden");

            game.Invulnerability.Clear();
            view.Sync(game, 0f);
            Assert.That(renderers, Has.All.Property(nameof(Renderer.enabled)).True, "the player is shown again once it can be hurt");
        }

        [Test]
        public void AViewOnlyFitsTheStageItWasBuiltFor()
        {
            var game = new Game(ViewWorld.Content());
            var view = Create(game, new Look());
            var other = new Game(Content.Default);

            Assert.That(view.Fits(game), Is.True);
            Assert.That(view.Fits(other), Is.False, "the kit's hub has the same id but other pieces");
            Assert.Throws<InvalidOperationException>(() => view.Place(other));
            Assert.Throws<ArgumentNullException>(() => StageView.Create(null, new Look()));
        }

        [Test]
        public void AFacingIsTurnedClockwiseFromPlusZSeenFromAbove()
        {
            Assert.That((StageView.Yaw(90f) * Vector3.forward).x, Is.EqualTo(1f).Within(Tolerance));
            Assert.That((StageView.Yaw(-90f) * Vector3.forward).x, Is.EqualTo(-1f).Within(Tolerance));
        }

        private StageView Create(Game game, Look look)
        {
            var view = StageView.Create(game, look);
            _views.Add(view);
            return view;
        }

        private GameObject Prefab(string name)
        {
            var prefab = ViewWorld.Prefab(name, MarkerName + name);
            _made.Add(prefab);
            return prefab;
        }

        private static IEnumerable<Transform> Everything(StageView view)
        {
            foreach (var list in new[] { view.Blocks, view.Platforms, view.Doors, view.Checkpoints, view.Stars, view.Coins, view.Enemies })
            {
                foreach (var piece in list)
                {
                    yield return piece;
                }
            }

            yield return view.Player;
        }

        private static Transform Body(Transform piece)
        {
            var body = piece.Find(StageView.BodyName);
            Assert.That(body, Is.Not.Null, piece.name);
            return body;
        }

        private static void AssertStandIn(Transform piece, Color color)
        {
            var body = Body(piece);
            Assert.That(body.GetComponent<StandInTint>(), Is.Not.Null, piece.name);
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(color), piece.name);
            Assert.That(body.childCount, Is.EqualTo(0), piece.name + " is not a copy of a prefab");
        }

        private static void AssertSwappedIn(Transform piece)
        {
            var body = Body(piece);
            Assert.That(body.GetComponent<StandInTint>(), Is.Null, piece.name);
            Assert.That(body.childCount, Is.EqualTo(1), piece.name + " is a copy of the set prefab");
            Assert.That(body.GetChild(0).name, Does.StartWith(MarkerName), piece.name);
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, string message = null)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), message ?? ("expected " + expected + " but was " + actual));
        }
    }
}
