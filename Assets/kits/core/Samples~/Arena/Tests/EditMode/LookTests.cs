using System.Collections.Generic;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameKit.Samples.Arena.Tests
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
                Assert.That(look.Obstacle.IsSet, Is.False);
                Assert.That(look.Robot.IsSet, Is.False);
                Assert.That(look.Shot.IsSet, Is.False);
                Assert.That(look.HealthBar.IsSet, Is.False);
                Assert.That(look.Material.IsSet, Is.False);
                Assert.That(look.Robots, Is.Empty);
                Assert.That(look.RobotPrefab(RobotCatalog.BastionId), Is.Null);
                Assert.That(look.RobotPrefab(null), Is.Null);
            }
        }

        [Test]
        public void WithAnEmptyLookEveryPieceIsAStandInShape()
        {
            var game = Duel(StageSpec.PillarsId);

            _stage = ArenaStage.Create(game, new Look());

            AssertStandIn(_stage.Floor.Find(ArenaStage.BodyName), ArenaStage.FloorColor);
            AssertStandIn(_stage.Walls[0].Find(ArenaStage.BodyName), ArenaStage.WallColor);
            AssertStandIn(_stage.Obstacles[0].Find(ArenaStage.BodyName), ArenaStage.ObstacleColor);
            AssertStandIn(_stage.Robots[0].Find(ArenaStage.BodyName), ArenaStage.FirstColor);
            AssertStandIn(_stage.Robots[1].Find(ArenaStage.BodyName), ArenaStage.SecondColor);
            AssertStandIn(_stage.Robots[0].Find(ArenaStage.BarName).Find(ArenaStage.BodyName), ArenaStage.BarColor);
        }

        [Test]
        public void EverySetPrefabIsUsedInsteadOfTheStandInShape()
        {
            var floor = Prefab("CustomFloor");
            var wall = Prefab("CustomWall");
            var obstacle = Prefab("CustomObstacle");
            var robot = Prefab("CustomRobot");
            var shot = Prefab("CustomShot");
            var bar = Prefab("CustomBar");
            var look = new Look(floor, wall, obstacle, robot, null, shot, bar);
            var game = Duel(StageSpec.PillarsId);

            _stage = ArenaStage.Create(game, look);

            Assert.That(look.Floor.Asset, Is.SameAs(floor));
            Assert.That(look.Wall.Asset, Is.SameAs(wall));
            Assert.That(look.Obstacle.Asset, Is.SameAs(obstacle));
            Assert.That(look.Robot.Asset, Is.SameAs(robot));
            Assert.That(look.Shot.Asset, Is.SameAs(shot));
            Assert.That(look.HealthBar.Asset, Is.SameAs(bar));
            AssertSwappedIn(_stage.Floor.Find(ArenaStage.BodyName));
            AssertSwappedIn(_stage.Walls[0].Find(ArenaStage.BodyName));
            AssertSwappedIn(_stage.Obstacles[0].Find(ArenaStage.BodyName));
            foreach (var piece in _stage.Robots)
            {
                AssertSwappedIn(piece.Find(ArenaStage.BodyName));
                Assert.That(piece.Find(ArenaStage.FacingName), Is.Null, "the facing mark is only added to the stand-in capsule");
                AssertSwappedIn(piece.Find(ArenaStage.BarName).Find(ArenaStage.BodyName));
            }

            game.Start();
            Fire(game);
            _stage.Sync(game);
            Assert.That(_stage.Shots, Is.Not.Empty);
            AssertSwappedIn(_stage.Shots[0].Find(ArenaStage.BodyName));
        }

        [Test]
        public void ASetMaterialIsPutOnTheStandInShapes()
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "CustomMaterial" };
            _made.Add(material);
            var look = new Look(material: material);

            _stage = ArenaStage.Create(Duel(StageSpec.OpenId), look);

            Assert.That(look.Material.Asset, Is.SameAs(material));
            Assert.That(_stage.Walls[0].Find(ArenaStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(material));
        }

        [Test]
        public void ARobotWithoutItsOwnEntryUsesTheSharedRobotPrefab()
        {
            var shared = Prefab("SharedRobot");
            var swift = Prefab("CustomSwift");
            var look = new Look(
                robot: shared,
                robots: new[]
                {
                    null,
                    new LookEntry<GameObject>(RobotCatalog.BastionId, null),
                    new LookEntry<GameObject>(RobotCatalog.SwiftId, swift),
                });

            Assert.That(look.RobotPrefab(RobotCatalog.SwiftId), Is.SameAs(swift));
            Assert.That(look.RobotPrefab(RobotCatalog.BastionId), Is.SameAs(shared), "an entry with no prefab does not hide the shared one");
            Assert.That(look.RobotPrefab("ROBOT.SWIFT"), Is.SameAs(shared), "robot ids are matched exactly");
            Assert.That(look.RobotPrefab(string.Empty), Is.SameAs(shared));
            Assert.That(look.RobotPrefab(null), Is.SameAs(shared));
        }

        [Test]
        public void ARobotEntryIsPickedByTheRobotIdOfEachSide()
        {
            var swift = Prefab("CustomSwift");
            var look = new Look(robots: new[] { new LookEntry<GameObject>(RobotCatalog.SwiftId, swift) });

            _stage = ArenaStage.Create(Duel(StageSpec.OpenId), look);

            AssertStandIn(_stage.Robots[0].Find(ArenaStage.BodyName), ArenaStage.FirstColor);
            AssertSwappedIn(_stage.Robots[1].Find(ArenaStage.BodyName));
        }

        [Test]
        public void ADestroyedPrefabCountsAsEmpty()
        {
            var robot = Prefab("GoneRobot");
            var look = new Look(robot: robot);
            Object.DestroyImmediate(robot);

            _stage = ArenaStage.Create(Duel(StageSpec.OpenId), look);

            Assert.That(look.Robot.IsSet, Is.False);
            AssertStandIn(_stage.Robots[0].Find(ArenaStage.BodyName), ArenaStage.FirstColor);
        }

        [Test]
        public void AnEmptyEntryHasNoRobotIdAndNoPrefab()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
                Assert.That(entry.Asset.Asset, Is.Null);
            }
        }

        [Test]
        public void ASetEntryKeepsItsRobotIdAndPrefab()
        {
            var prefab = Prefab("CustomBastion");

            var entry = new LookEntry<GameObject>(RobotCatalog.BastionId, prefab);

            Assert.That(entry.Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(entry.Asset.IsSet, Is.True);
            Assert.That(entry.Asset.Asset, Is.SameAs(prefab));
        }

        internal static Game Duel(string stageId)
        {
            return new Game(Content.Default, RobotCatalog.BastionId, RobotCatalog.SwiftId, stageId);
        }

        // 既定のボムは delay が 0 なので、1 刻み引くだけで 1 機目の弾が 1 発出る。
        internal static void Fire(Game game)
        {
            game.Step(new InputFrame(System.Numerics.Vector2.Zero, false, false, GameKit.Samples.Arena.Core.InputFrame.FireBit(1)), InputFrame.None, 0.02f);
            Assert.That(game.Projectiles, Is.Not.Empty, "the default bomb fires on the step its trigger is pulled");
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
