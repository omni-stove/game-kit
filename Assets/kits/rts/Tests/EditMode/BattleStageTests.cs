using GameKit.Navigation;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;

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

        private static BuildingSpec BarracksOf()
        {
            return TestMatches.NewContent().Buildings.Find(BuildingSpec.BarracksId);
        }
    }
}
