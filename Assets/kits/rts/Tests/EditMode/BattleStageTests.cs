using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Runtime;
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

        [Test]
        public void AUnitPrefabHasItsBarAboveTheTopOfWhatItDraws()
        {
            var match = TestMatches.NewMatch();
            var prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            prefab.transform.localScale = new Vector3(0.5f, 2f, 0.5f);
            prefab.transform.localPosition = new Vector3(0f, 1f, 0f);
            var size = new GameKit.Core.HealthBarSpec(gap: 0.3f);
            var stage = BattleStage.Create(match, new Look(unit: prefab), null, size);
            try
            {
                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var piece), Is.True);
                Assert.That(piece.Find(BattleStage.BarName).localPosition.y, Is.EqualTo(2f + 0.3f).Within(1e-4f), "the 2-tall cube stands on the ground");
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void ABuildingPrefabWithNothingToDrawKeepsTheStandInHeight()
        {
            var match = TestMatches.NewMatch();
            var prefab = new GameObject("Empty");
            var stage = BattleStage.Create(match, new Look(building: prefab), null);
            try
            {
                Assert.That(stage.TryFindBuilding(TestMatches.BlueBaseId, out var piece), Is.True);
                Assert.That(
                    piece.Find(BattleStage.BarName).localPosition.y,
                    Is.EqualTo(BattleStage.BuildingHeight + ViewSpec.DefaultHealthBar.Gap).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void TheStandInsTakeTheirColorsFromTheLook()
        {
            var match = TestMatches.NewMatch();
            var colors = new LookColors(terrain: new[] { Color.gray }, site: Color.yellow);
            var stage = BattleStage.Create(match, new Look(colors: colors), null);
            try
            {
                Assert.That(stage.TileColor(new Cell(5, 2)), Is.EqualTo(Color.gray));
                Assert.That(stage.TryFindSite(TestMatches.SiteId, out var site), Is.True);
                Assert.That(site.Find(BattleStage.ShapeName).GetComponent<StandInTint>().Color, Is.EqualTo(Color.yellow));
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
            }
        }

        [Test]
        public void TheStandInFactionColorsFollowThePaletteInTheSettings()
        {
            var before = AppliedControlSettings.Current;
            var match = TestMatches.NewMatch();
            BattleStage stage = null;
            try
            {
                AppliedControlSettings.Apply(before.WithPalette(GameKit.Core.ColorPalette.Standard));
                stage = BattleStage.Create(match, null, null);
                AppliedControlSettings.Apply(before.WithPalette(GameKit.Core.ColorPalette.RedGreen));

                stage.Sync(match, FactionSpec.BlueId, new int[0], 1f, null);

                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var piece), Is.True);
                Assert.That(
                    piece.Find(BattleStage.ShapeName).GetComponent<StandInTint>().Color,
                    Is.EqualTo(GameKit.Core.TeamPalette.RedGreen.Sides[0].ToUnity()));
            }
            finally
            {
                AppliedControlSettings.Apply(before);
                if (stage != null)
                {
                    Object.DestroyImmediate(stage.gameObject);
                }
            }
        }

        [Test]
        public void ByDefaultTheDistanceDetailNeverChangesWhatIsDrawn()
        {
            var match = TestMatches.NewMatch();
            var stage = BattleStage.Create(match, null, null);
            var camera = FarCamera();
            try
            {
                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var unit), Is.True);
                Assert.That(stage.TryFindBuilding(TestMatches.BlueBaseId, out var building), Is.True);
                Assert.That(unit.GetComponent<DistanceDetail>(), Is.Not.Null);
                Assert.That(building.GetComponent<DistanceDetail>(), Is.Not.Null);
                Assert.That(stage.Details.Spec, Is.SameAs(ViewSpec.DefaultDetail));

                Assert.That(stage.ShowDetail(camera), Is.Zero);
                Assert.That(Drawn(unit), Is.True);
                Assert.That(Drawn(building), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void BeyondTheCullDistanceUnitsAndBuildingsAreNotDrawnAndComeBackNear()
        {
            var match = TestMatches.NewMatch();
            var detail = new GameKit.Core.DetailSpec(cullDistance: 100f, hysteresis: 1f, checksPerFrame: 1000);
            var stage = BattleStage.Create(match, null, null, null, detail);
            var camera = FarCamera();
            try
            {
                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var unit), Is.True);
                Assert.That(stage.TryFindBuilding(TestMatches.BlueBaseId, out var building), Is.True);

                Assert.That(stage.ShowDetail(camera), Is.EqualTo(stage.Details.Count));
                Assert.That(Drawn(unit), Is.False);
                Assert.That(Drawn(building), Is.False);

                stage.Sync(match, FactionSpec.BlueId, new[] { TestMatches.BlueWorkerA }, 1f, null);
                Assert.That(stage.HasRing(TestMatches.BlueWorkerA), Is.False, "no ring on a piece that is not drawn");

                camera.transform.position = new Vector3(0f, 5f, 0f);
                stage.ShowDetail(camera);
                Assert.That(Drawn(unit), Is.True);
                Assert.That(Drawn(building), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void EachDetailStepChecksNoMoreThanTheViewLimit()
        {
            var match = TestMatches.NewMatch();
            var detail = new GameKit.Core.DetailSpec(cullDistance: 100f, checksPerFrame: 1);
            var stage = BattleStage.Create(match, null, null, null, detail);
            var camera = FarCamera();
            try
            {
                Assert.That(stage.Details.Count, Is.GreaterThan(1));
                Assert.That(stage.ShowDetail(camera), Is.EqualTo(1));
                Assert.That(stage.ShowDetail(null), Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void AUnitPrefabWithDetailLevelsHandsThemToThePiece()
        {
            var match = TestMatches.NewMatch();
            var prefab = new GameObject("Unit");
            var near = GameObject.CreatePrimitive(PrimitiveType.Cube);
            near.name = "Near";
            near.transform.SetParent(prefab.transform, false);
            var far = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            far.name = "Far";
            far.transform.SetParent(prefab.transform, false);
            prefab.AddComponent<DistanceDetail>().SetLevels(new[] { near, far });
            var detail = new GameKit.Core.DetailSpec(new[] { 50f }, checksPerFrame: 1000);
            var stage = BattleStage.Create(match, new Look(unit: prefab), null, null, detail);
            var camera = FarCamera();
            try
            {
                Assert.That(stage.TryFindUnit(TestMatches.BlueWorkerA, out var unit), Is.True);
                var pieceDetail = unit.GetComponent<DistanceDetail>();
                Assert.That(pieceDetail.LevelCount, Is.EqualTo(2));

                stage.ShowDetail(camera);

                var shape = unit.Find(BattleStage.ShapeName);
                Assert.That(shape.Find("Near").GetComponent<Renderer>().enabled, Is.False);
                Assert.That(shape.Find("Far").GetComponent<Renderer>().enabled, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(stage.gameObject);
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(prefab);
            }
        }

        private static Camera FarCamera()
        {
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 1000f, 0f);
            return camera;
        }

        private static bool Drawn(Transform piece)
        {
            foreach (var renderer in piece.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.enabled)
                {
                    return true;
                }
            }

            return false;
        }

        private static BuildingSpec BarracksOf()
        {
            return TestMatches.NewContent().Buildings.Find(BuildingSpec.BarracksId);
        }
    }
}
