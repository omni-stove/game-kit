using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class LookTests
    {
        private readonly List<Object> _made = new List<Object>();
        private BoardStage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            TestGames.Destroy(_made);
            _made.Clear();
        }

        [Test]
        public void AnEmptyLookSetsNothing()
        {
            foreach (var look in new[] { new Look(), new Look(null, null, null, null, null, null, null, null, null) })
            {
                Assert.That(look.Tile.IsSet, Is.False);
                Assert.That(look.Unit.IsSet, Is.False);
                Assert.That(look.MoveHighlight.IsSet, Is.False);
                Assert.That(look.AttackHighlight.IsSet, Is.False);
                Assert.That(look.Cursor.IsSet, Is.False);
                Assert.That(look.HealthBar.IsSet, Is.False);
                Assert.That(look.Material.IsSet, Is.False);
                Assert.That(look.Tiles, Is.Empty);
                Assert.That(look.Units, Is.Empty);
                Assert.That(look.TilePrefab(TestGames.PlainVisual), Is.Null);
                Assert.That(look.UnitPrefab(TestGames.FighterVisual), Is.Null);
            }
        }

        [Test]
        public void EverySlotKeepsTheReferenceGivenForIt()
        {
            var tile = Track(new GameObject("Tile"));
            var unit = Track(new GameObject("Unit"));
            var move = Track(new GameObject("Move"));
            var attack = Track(new GameObject("Attack"));
            var cursor = Track(new GameObject("Cursor"));
            var bar = Track(new GameObject("Bar"));
            var material = Track(NewMaterial());
            var tiles = new[] { new LookEntry<GameObject>(TestGames.ForestVisual, tile) };
            var units = new[] { new LookEntry<GameObject>(TestGames.FighterVisual, unit) };

            var look = new Look(tile, tiles, unit, units, move, attack, cursor, bar, material);

            Assert.That(look.Tile.Asset, Is.SameAs(tile));
            Assert.That(look.Tiles, Is.EqualTo(tiles));
            Assert.That(look.Unit.Asset, Is.SameAs(unit));
            Assert.That(look.Units, Is.EqualTo(units));
            Assert.That(look.MoveHighlight.Asset, Is.SameAs(move));
            Assert.That(look.AttackHighlight.Asset, Is.SameAs(attack));
            Assert.That(look.Cursor.Asset, Is.SameAs(cursor));
            Assert.That(look.HealthBar.Asset, Is.SameAs(bar));
            Assert.That(look.Material.Asset, Is.SameAs(material));
        }

        [Test]
        public void WithNothingSetTheStageBuildsEveryPieceInCode()
        {
            var game = TestGames.Game();
            _stage = BoardStage.Create(game, new Look());
            var barSize = game.Rules.HealthBar;

            foreach (var tile in _stage.Tiles)
            {
                Assert.That(tile.Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, tile.name);
                Assert.That(
                    tile.Find(BoardStage.BodyName).GetComponent<MeshRenderer>().sharedMaterial,
                    Is.SameAs(StandInShapes.FallbackMaterial()),
                    "with no material set the stand-in takes the kit's fallback");
            }

            foreach (var unit in _stage.Units)
            {
                Assert.That(unit.Find(BoardStage.BodyName).GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
                var bar = unit.Find(BoardStage.BarName).Find(BoardStage.BodyName);
                Assert.That(bar.localScale, Is.EqualTo(new Vector3(barSize.Width, barSize.Height, barSize.Depth)));
                Assert.That(bar.parent.localPosition.y, Is.EqualTo(game.Rules.UnitHeight + barSize.Gap).Within(1e-5f));
                Assert.That(bar.GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.BarColor));
            }

            var frame = _stage.Cursor.Find(BoardStage.BodyName);
            Assert.That(frame.childCount, Is.EqualTo(4), "the stand-in cursor is a frame of four edges");
            foreach (Transform edge in frame)
            {
                Assert.That(edge.GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.CursorColor));
            }
        }

        [Test]
        public void EverySetReferenceReplacesItsStandIn()
        {
            var tile = Track(TestGames.Prefab("Tile"));
            var unit = Track(TestGames.Prefab("Unit"));
            var cursor = Track(TestGames.Prefab("Cursor"));
            var bar = Track(TestGames.Prefab("Bar"));
            var look = new Look(tile: tile, unit: unit, cursor: cursor, healthBar: bar);

            _stage = BoardStage.Create(TestGames.Game(), look);

            foreach (var piece in _stage.Tiles)
            {
                Assert.That(TestGames.IsSwappedIn(piece), Is.True, piece.name);
            }

            foreach (var piece in _stage.Units)
            {
                Assert.That(TestGames.IsSwappedIn(piece), Is.True, piece.name);
                Assert.That(TestGames.IsSwappedIn(piece.Find(BoardStage.BarName)), Is.True, piece.name + " bar");
            }

            Assert.That(TestGames.IsSwappedIn(_stage.Cursor), Is.True);
            Assert.That(_stage.GetComponentsInChildren<StandInTint>(true), Is.Empty, "nothing is built in code");
        }

        [Test]
        public void ASetMaterialIsUsedByEveryStandIn()
        {
            var material = Track(NewMaterial());
            _stage = BoardStage.Create(TestGames.Game(), new Look(material: material));
            _stage.ShowRange(Highlight.Move, new[] { new Cell(0, 1) });
            _stage.ShowRange(Highlight.Attack, new[] { new Cell(1, 1) });

            var renderers = _stage.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(renderers, Is.Not.Empty);
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.sharedMaterial, Is.SameAs(material), renderer.name);
            }
        }

        [Test]
        public void ADestroyedReferenceCountsAsEmpty()
        {
            var tile = new GameObject("Gone");
            var look = new Look(tile: tile, tiles: new[] { new LookEntry<GameObject>(TestGames.PlainVisual, tile) });
            Object.DestroyImmediate(tile);

            Assert.That(look.Tile.IsSet, Is.False);
            Assert.That(look.TilePrefab(TestGames.PlainVisual), Is.Null);

            _stage = BoardStage.Create(TestGames.Game(), look);
            Assert.That(_stage.Tiles[0].Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the stage falls back to the stand-in");
        }

        private T Track<T>(T item)
            where T : Object
        {
            _made.Add(item);
            return item;
        }

        private static Material NewMaterial()
        {
            return new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "LookTests" };
        }
    }
}
