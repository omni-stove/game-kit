using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using RailShooter.Core;
using RailShooter.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RailShooter.Tests
{
    public sealed class LookTests
    {
        private const string MarkerPrefix = "Marker:";

        private readonly List<Object> _made = new List<Object>();
        private RailStage _stage;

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
            foreach (var look in new[] { new Look(), new Look(null, null, null, null, null, null, null, null, null, null, null, null) })
            {
                Assert.That(look.Ship.IsSet, Is.False);
                Assert.That(look.Aim.IsSet, Is.False);
                Assert.That(look.LockMark.IsSet, Is.False);
                Assert.That(look.Enemy.IsSet, Is.False);
                Assert.That(look.BossPart.IsSet, Is.False);
                Assert.That(look.Shot.IsSet, Is.False);
                Assert.That(look.HomingShot.IsSet, Is.False);
                Assert.That(look.EnemyShot.IsSet, Is.False);
                Assert.That(look.Ring.IsSet, Is.False);
                Assert.That(look.Guide.IsSet, Is.False);
                Assert.That(look.Material.IsSet, Is.False);
                Assert.That(look.Entries, Is.Empty);
                Assert.That(look.EnemyPrefab(EnemyCatalog.FighterId), Is.Null);
                Assert.That(look.BossPartPrefab("warden.core"), Is.Null);
                Assert.That(look.HomingShotPrefab(), Is.Null);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var game = Content.Default.NewGame(StageCatalog.OpeningId);
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);

            var ship = _stage.Ship.Find(RailStage.BodyName);
            AssertStandIn(ship, RailStage.ShipColor);
            Assert.That(ship.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(0), "the ship is a mesh made in code");
            AssertStandIn(_stage.Aim.Find(RailStage.BodyName), RailStage.AimColor);
            AssertStandIn(_stage.Rings[0].Find(RailStage.BodyName), RailStage.RingColor);
            AssertStandIn(_stage.Guides[0].Find(RailStage.BodyName), RailStage.GuideColor);

            var enemy = TestGames.RunUntilAnEnemyAppears(game);
            game.Step(TestGames.Shoot, TestGames.Step);
            game.FireEnemyShot(enemy.Position, System.Numerics.Vector3.Zero, 0.5f, 1, 1f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            AssertStandIn(_stage.PieceFor(enemy.Target).Find(RailStage.BodyName), RailStage.EnemyColor);
            var shot = _stage.PieceFor(game.Shots[0]).Find(RailStage.BodyName);
            AssertStandIn(shot, RailStage.ShotColor);
            Assert.That(shot.GetComponent<MeshFilter>().sharedMesh.name, Does.StartWith("Sphere"), "shots are balls");
            AssertStandIn(_stage.PieceFor(game.EnemyShots[game.EnemyShots.Count - 1]).Find(RailStage.BodyName), RailStage.EnemyShotColor);
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var look = new Look(
                ship: Prefab("Ship"),
                aim: Prefab("Aim"),
                lockMark: Prefab("LockMark"),
                enemy: Prefab("Enemy"),
                shot: Prefab("Shot"),
                homingShot: Prefab("Homing"),
                enemyShot: Prefab("EnemyShot"),
                ring: Prefab("Ring"),
                guide: Prefab("Guide"));
            var opening = Content.Default.NewGame(StageCatalog.OpeningId);
            _stage = RailStage.Create(opening, look, ViewSpec.Default);
            AssertSwappedIn(_stage.Ship.Find(RailStage.BodyName), "Ship");
            AssertSwappedIn(_stage.Aim.Find(RailStage.BodyName), "Aim");
            AssertSwappedIn(_stage.Rings[0].Find(RailStage.BodyName), "Ring");
            AssertSwappedIn(_stage.Guides[0].Find(RailStage.BodyName), "Guide");
            Object.DestroyImmediate(_stage.gameObject);

            var game = TestGames.Straight();
            var target = game.AddTarget(new System.Numerics.Vector3(0f, 0f, 40f), 1f, 100);
            var enemyShot = game.FireEnemyShot(new System.Numerics.Vector3(0f, 0f, 60f), System.Numerics.Vector3.Zero, 0.5f, 1, 5f);
            _stage = RailStage.Create(game, look, ViewSpec.Default);
            game.Step(TestGames.Shoot, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            AssertSwappedIn(_stage.PieceFor(target).Find(RailStage.BodyName), "Enemy");
            AssertSwappedIn(_stage.PieceFor(game.Shots[0]).Find(RailStage.BodyName), "Shot");
            AssertSwappedIn(_stage.PieceFor(enemyShot).Find(RailStage.BodyName), "EnemyShot");

            TestGames.Run(game, TestGames.Shoot, 0.4f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(game.Marked, Has.Count.EqualTo(1), "holding the shot marked the target");
            AssertSwappedIn(_stage.LockMarks[0].Find(RailStage.BodyName), "LockMark");

            game.Step(InputFrame.None, TestGames.Step);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);
            Shot homing = null;
            foreach (var shot in game.Shots)
            {
                homing = shot.Kind == GameKit.Core.ShotKind.Homing ? shot : homing;
            }

            Assert.That(homing, Is.Not.Null, "letting go fired at the mark");
            AssertSwappedIn(_stage.PieceFor(homing).Find(RailStage.BodyName), "Homing");
        }

        [Test]
        public void EnemiesAndBossPartsTakeTheEntryForTheirVisualIdOrTheSharedPrefab()
        {
            var look = new Look(
                enemy: Prefab("SharedEnemy"),
                bossPart: Prefab("SharedPart"),
                entries: new[]
                {
                    null,
                    new LookEntry<GameObject>("warden.wing", null),
                    new LookEntry<GameObject>(EnemyCatalog.FighterId, Prefab("Fighter")),
                    new LookEntry<GameObject>("warden.core", Prefab("Core")),
                });

            Assert.That(look.EnemyPrefab(EnemyCatalog.FighterId).name, Is.EqualTo("Fighter"));
            Assert.That(look.EnemyPrefab(EnemyCatalog.TurretId).name, Is.EqualTo("SharedEnemy"));
            Assert.That(look.EnemyPrefab("FIGHTER").name, Is.EqualTo("SharedEnemy"), "visual ids are matched exactly");
            Assert.That(look.EnemyPrefab(null).name, Is.EqualTo("SharedEnemy"));
            Assert.That(look.BossPartPrefab("warden.core").name, Is.EqualTo("Core"));
            Assert.That(look.BossPartPrefab("warden.wing").name, Is.EqualTo("SharedPart"), "an entry with no prefab does not hide the shared one");

            var game = TestGames.BossAtOnce();
            _stage = RailStage.Create(game, look, ViewSpec.Default);
            TestGames.Run(game, InputFrame.None, 1.2f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(game.Boss, Is.Not.Null);
            foreach (var part in game.Boss.Parts)
            {
                AssertSwappedIn(_stage.PieceFor(part.Target).Find(RailStage.BodyName), part.Kind.VisualId == "warden.core" ? "Core" : "SharedPart");
            }

            Object.DestroyImmediate(_stage.gameObject);
            var opening = Content.Default.NewGame(StageCatalog.OpeningId);
            _stage = RailStage.Create(opening, look, ViewSpec.Default);
            var enemy = TestGames.RunUntilAnEnemyAppears(opening);
            _stage.Sync(opening, Quaternion.identity, TestGames.Step);

            Assert.That(enemy.Kind.VisualId, Is.EqualTo(EnemyCatalog.FighterId));
            AssertSwappedIn(_stage.PieceFor(enemy.Target).Find(RailStage.BodyName), "Fighter");
        }

        [Test]
        public void TheBossBodyTakesTheEntryForTheBossVisualIdWhenTheBossAppears()
        {
            var look = new Look(
                bossPart: Prefab("SharedPart"),
                entries: new[] { new LookEntry<GameObject>(EnemyCatalog.WardenId, Prefab("Warden")) });
            Assert.That(look.BossPrefab(EnemyCatalog.WardenId).name, Is.EqualTo("Warden"));
            Assert.That(new Look(bossPart: Prefab("OnlyPart")).BossPrefab(EnemyCatalog.WardenId), Is.Null, "the shared part prefab is not a body");

            var game = TestGames.BossAtOnce();
            _stage = RailStage.Create(game, look, ViewSpec.Default);
            Assert.That(_stage.BossBody, Is.Null, "no body before the boss appears");

            TestGames.Run(game, InputFrame.None, 1.2f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            Assert.That(game.Boss, Is.Not.Null);
            Assert.That(game.Boss.Kind.VisualId, Is.EqualTo(EnemyCatalog.WardenId));
            Assert.That(_stage.BossBody, Is.Not.Null);
            Assert.That(_stage.BossBody.name, Is.EqualTo(RailStage.BossName));
            AssertSwappedIn(_stage.BossBody.Find(RailStage.BodyName), "Warden");
            Assert.That(Vector3.Distance(_stage.BossBody.localPosition, game.Boss.Center.ToUnity()), Is.LessThan(1e-4f));
            foreach (var part in game.Boss.Parts)
            {
                AssertSwappedIn(_stage.PieceFor(part.Target).Find(RailStage.BodyName), "SharedPart");
            }

            var body = _stage.BossBody;
            _stage.Sync(game, Quaternion.identity, TestGames.Step);
            Assert.That(_stage.BossBody, Is.SameAs(body), "the body is made once");
        }

        [Test]
        public void WithAnEmptyLookBossPartsAreStandInBoxes()
        {
            var game = TestGames.BossAtOnce();
            _stage = RailStage.Create(game, new Look(), ViewSpec.Default);
            TestGames.Run(game, InputFrame.None, 1.2f);
            _stage.Sync(game, Quaternion.identity, TestGames.Step);

            foreach (var part in game.Boss.Parts)
            {
                AssertStandIn(_stage.PieceFor(part.Target).Find(RailStage.BodyName), RailStage.BossPartColor);
            }
        }

        [Test]
        public void AHomingShotWithoutItsOwnPrefabUsesTheShotPrefab()
        {
            var shot = Prefab("Shot");

            Assert.That(new Look(shot: shot).HomingShotPrefab(), Is.SameAs(shot));
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);

            _stage = RailStage.Create(TestGames.Straight(), new Look(material: material), ViewSpec.Default);

            Assert.That(_stage.Ship.Find(RailStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_stage.Guides[0].Find(RailStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_stage.Aim.Find(RailStage.BodyName).GetComponentInChildren<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var ship = Prefab("GoneShip");
            var look = new Look(ship: ship);
            Object.DestroyImmediate(ship);

            _stage = RailStage.Create(TestGames.Straight(), look, ViewSpec.Default);

            Assert.That(look.Ship.IsSet, Is.False);
            AssertStandIn(_stage.Ship.Find(RailStage.BodyName), RailStage.ShipColor);
        }

        [Test]
        public void AnEmptyEntryHasNoVisualIdAndNoPrefab()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
            }

            var prefab = Prefab("Turret");
            var set = new LookEntry<GameObject>(EnemyCatalog.TurretId, prefab);
            Assert.That(set.Id, Is.EqualTo(EnemyCatalog.TurretId));
            Assert.That(set.Asset.Asset, Is.SameAs(prefab));
        }

        private GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerPrefix + name).transform.SetParent(prefab.transform, false);
            _made.Add(prefab);
            return prefab;
        }

        private static void AssertStandIn(Transform body, Color color)
        {
            Assert.That(body, Is.Not.Null);
            var tint = body.GetComponentInChildren<StandInTint>();
            Assert.That(tint, Is.Not.Null, body.parent.name);
            Assert.That(tint.Color, Is.EqualTo(color), body.parent.name);
            foreach (Transform child in body)
            {
                Assert.That(child.name, Does.Not.StartWith(MarkerPrefix), body.parent.name);
            }
        }

        private static void AssertSwappedIn(Transform body, string prefab)
        {
            Assert.That(body, Is.Not.Null);
            Assert.That(body.GetComponentInChildren<StandInTint>(), Is.Null, body.parent.name);
            Assert.That(body.Find(MarkerPrefix + prefab), Is.Not.Null, body.parent.name + " is a copy of " + prefab);
        }
    }
}
