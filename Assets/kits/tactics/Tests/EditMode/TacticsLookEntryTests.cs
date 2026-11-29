using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class TacticsLookEntryTests
    {
        private readonly List<Object> _made = new List<Object>();
        private TacticsStage _stage;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            TacticsTestGames.Destroy(_made);
            _made.Clear();
        }

        [Test]
        public void AnEmptyEntryHasNoKeyAndNoPrefab()
        {
            foreach (var entry in new[] { new TacticsLookEntry(), new TacticsLookEntry(null, null) })
            {
                Assert.That(entry.VisualId, Is.EqualTo(string.Empty));
                Assert.That(entry.Prefab.IsSet, Is.False);
            }
        }

        [Test]
        public void AnEntryKeepsItsKeyAndPrefab()
        {
            var prefab = Track(new GameObject("Forest"));

            var entry = new TacticsLookEntry(TacticsTestGames.ForestVisual, prefab);

            Assert.That(entry.VisualId, Is.EqualTo(TacticsTestGames.ForestVisual));
            Assert.That(entry.Prefab.Asset, Is.SameAs(prefab));
        }

        [Test]
        public void AnEntryWithNoPrefabIsSkippedSoTheNextOneOrTheDefaultIsUsed()
        {
            var fallback = Track(new GameObject("AnyTile"));
            var forest = Track(new GameObject("Forest"));
            var look = new TacticsLook(
                tile: fallback,
                tiles: new[]
                {
                    new TacticsLookEntry(TacticsTestGames.ForestVisual, null),
                    null,
                    new TacticsLookEntry(TacticsTestGames.ForestVisual, forest),
                    new TacticsLookEntry(TacticsTestGames.PlainVisual, null),
                });

            Assert.That(look.TilePrefab(TacticsTestGames.ForestVisual), Is.SameAs(forest));
            Assert.That(look.TilePrefab(TacticsTestGames.PlainVisual), Is.SameAs(fallback), "the plain entry is empty, so the default is used");
        }

        [Test]
        public void TheFirstEntryWithTheKeyWins()
        {
            var first = Track(new GameObject("First"));
            var second = Track(new GameObject("Second"));
            var look = new TacticsLook(units: new[]
            {
                new TacticsLookEntry(TacticsTestGames.FighterVisual, first),
                new TacticsLookEntry(TacticsTestGames.FighterVisual, second),
            });

            Assert.That(look.UnitPrefab(TacticsTestGames.FighterVisual), Is.SameAs(first));
        }

        [Test]
        public void KeysMatchExactlyAndAnEmptyKeyMatchesNoEntry()
        {
            var prefab = Track(new GameObject("Fighter"));
            var look = new TacticsLook(units: new[]
            {
                new TacticsLookEntry(TacticsTestGames.FighterVisual, prefab),
                new TacticsLookEntry(string.Empty, prefab),
            });

            Assert.That(look.UnitPrefab(TacticsTestGames.FighterVisual.ToUpperInvariant()), Is.Null);
            Assert.That(look.UnitPrefab(TacticsTestGames.FighterVisual + " "), Is.Null);
            Assert.That(look.UnitPrefab(string.Empty), Is.Null);
            Assert.That(look.UnitPrefab(null), Is.Null);
        }

        [Test]
        public void TheStageSwapsInOnlyTheCellsWhoseTerrainHasAnEntry()
        {
            var forest = Track(TacticsTestGames.Prefab("Forest"));
            var look = new TacticsLook(tiles: new[] { new TacticsLookEntry(TacticsTestGames.ForestVisual, forest) });

            _stage = TacticsStage.Create(TacticsTestGames.Game(), look);

            for (var i = 0; i < _stage.Tiles.Count; i++)
            {
                var isForest = i == 1;
                Assert.That(TacticsTestGames.IsSwappedIn(_stage.Tiles[i]), Is.EqualTo(isForest), _stage.Tiles[i].name);
                Assert.That(_stage.Tiles[i].Find(TacticsStage.BodyName).GetComponent<StandInTint>() != null, Is.EqualTo(!isForest), _stage.Tiles[i].name);
            }
        }

        [Test]
        public void TheStageSwapsInAUnitByTheVisualIdOfItsKind()
        {
            var fighter = Track(TacticsTestGames.Prefab("Fighter"));
            var look = new TacticsLook(units: new[] { new TacticsLookEntry(TacticsTestGames.FighterVisual, fighter) });

            _stage = TacticsStage.Create(TacticsTestGames.Game(), look);

            Assert.That(_stage.Units, Has.Count.EqualTo(2));
            foreach (var unit in _stage.Units)
            {
                Assert.That(TacticsTestGames.IsSwappedIn(unit), Is.True, unit.name);
            }
        }

        private T Track<T>(T item)
            where T : Object
        {
            _made.Add(item);
            return item;
        }
    }
}
