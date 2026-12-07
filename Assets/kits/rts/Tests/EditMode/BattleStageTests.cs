using System.Collections.Generic;
using GameKit.Navigation;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using MapPoint = System.Numerics.Vector2;

namespace Rts.Tests
{
    public sealed class BattleStageTests
    {
        [Test]
        public void TheStandInPlacementIsAFlatBoxAsWideAsTheBuilding()
        {
            var stage = BattleStage.Create(TestMatches.NewMatch(), null, null);
            try
            {
                stage.ShowPlacement(BarracksOf(), new Cell(6, 0), true);

                Assert.That(stage.Placement.Find(BattleStage.BodyName).localScale, Is.EqualTo(new Vector3(2f, 0.15f, 2f)));
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
            }
        }

        [Test]
        public void APlacementPrefabKeepsItsOwnHeight()
        {
            var prefab = new GameObject("Placement");
            var stage = BattleStage.Create(TestMatches.NewMatch(), new Look(placement: prefab), null);
            try
            {
                stage.ShowPlacement(BarracksOf(), new Cell(6, 0), true);

                Assert.That(stage.Placement.Find(BattleStage.BodyName).localScale, Is.EqualTo(new Vector3(2f, 1f, 2f)));
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void TheHealthBarTakesItsSizeFromTheViewAndStaysHiddenWhileFull()
        {
            var match = TestMatches.NewMatch();
            var size = new GameKit.Core.HealthBarSpec(width: 0.5f, height: 0.05f, depth: 0.06f, gap: 0.4f);
            var stage = BattleStage.Create(match, null, null, size);
            try
            {
                stage.Sync(match, FactionSpec.BlueId, new int[0], 1f, new Dictionary<int, MapPoint>());

                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var piece), Is.True);
                var bar = piece.Find(BattleStage.BarName);
                Assert.That(bar.Find(BattleStage.BodyName).localScale, Is.EqualTo(new Vector3(0.5f, 0.05f, 0.06f)));
                Assert.That(bar.localPosition.y, Is.EqualTo(BattleStage.UnitHeight + 0.4f).Within(1e-5f));
                Assert.That(bar.gameObject.activeSelf, Is.False, "a full bar is hidden");
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
            }
        }

        [Test]
        public void WithoutASizeTheBarKeepsTheRtsDefault()
        {
            var match = TestMatches.NewMatch();
            var stage = BattleStage.Create(match, null, null);
            try
            {
                stage.Sync(match, FactionSpec.BlueId, new int[0], 1f, new Dictionary<int, MapPoint>());

                Assert.That(stage.TryFindBuilding(TestMatches.BlueBaseId, out var piece), Is.True);
                var size = ViewSpec.DefaultHealthBar;
                var bar = piece.Find(BattleStage.BarName);
                Assert.That(bar.Find(BattleStage.BodyName).localScale, Is.EqualTo(new Vector3(size.Width, size.Height, size.Depth)));
                Assert.That(bar.localPosition.y, Is.EqualTo(BattleStage.BuildingHeight + size.Gap).Within(1e-5f));
                Assert.That(ViewSpec.Default.HealthBar, Is.SameAs(size));
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
            }
        }

        private static BuildingSpec BarracksOf()
        {
            return TestMatches.NewContent().Buildings.Find(BuildingSpec.BarracksId);
        }
    }
}
