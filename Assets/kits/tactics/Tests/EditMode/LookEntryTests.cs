using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class LookEntryTests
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
        public void AnEmptyEntryHasNoKeyAndNoPrefab()
        {
            foreach (var entry in new[] { new LookEntry<GameObject>(), new LookEntry<GameObject>(null, null) })
            {
                Assert.That(entry.Id, Is.EqualTo(string.Empty));
                Assert.That(entry.Asset.IsSet, Is.False);
            }
        }

        [Test]
        public void AnEntryKeepsItsKeyAndPrefab()
        {
            var prefab = Track(new GameObject("Forest"));

            var entry = new LookEntry<GameObject>(TestGames.ForestVisual, prefab);

            Assert.That(entry.Id, Is.EqualTo(TestGames.ForestVisual));
            Assert.That(entry.Asset.Asset, Is.SameAs(prefab));
        }

        [Test]
        public void AnEntryWithNoPrefabIsSkippedSoTheNextOneOrTheDefaultIsUsed()
        {
            var fallback = Track(new GameObject("AnyTile"));
            var forest = Track(new GameObject("Forest"));
            var look = new Look(
                tile: fallback,
                tiles: new[]
                {
                    new LookEntry<GameObject>(TestGames.ForestVisual, null),
                    null,
                    new LookEntry<GameObject>(TestGames.ForestVisual, forest),
                    new LookEntry<GameObject>(TestGames.PlainVisual, null),
                });

            Assert.That(look.TilePrefab(TestGames.ForestVisual), Is.SameAs(forest));
            Assert.That(look.TilePrefab(TestGames.PlainVisual), Is.SameAs(fallback), "the plain entry is empty, so the default is used");
        }

        [Test]
        public void TheFirstEntryWithTheKeyWins()
        {
            var first = Track(new GameObject("First"));
            var second = Track(new GameObject("Second"));
            var look = new Look(units: new[]
            {
                new LookEntry<GameObject>(TestGames.FighterVisual, first),
                new LookEntry<GameObject>(TestGames.FighterVisual, second),
            });

            Assert.That(look.UnitPrefab(TestGames.FighterVisual), Is.SameAs(first));
        }

        [Test]
        public void KeysMatchExactlyAndAnEmptyKeyMatchesNoEntry()
        {
            var prefab = Track(new GameObject("Fighter"));
            var look = new Look(units: new[]
            {
                new LookEntry<GameObject>(TestGames.FighterVisual, prefab),
                new LookEntry<GameObject>(string.Empty, prefab),
            });

            Assert.That(look.UnitPrefab(TestGames.FighterVisual.ToUpperInvariant()), Is.Null);
            Assert.That(look.UnitPrefab(TestGames.FighterVisual + " "), Is.Null);
            Assert.That(look.UnitPrefab(string.Empty), Is.Null);
            Assert.That(look.UnitPrefab(null), Is.Null);
        }

        [Test]
        public void TheStageSwapsInOnlyTheCellsWhoseTerrainHasAnEntry()
        {
            var forest = Track(TestGames.Prefab("Forest"));
            var look = new Look(tiles: new[] { new LookEntry<GameObject>(TestGames.ForestVisual, forest) });

            _stage = BoardStage.Create(TestGames.Game(), look);

            for (var i = 0; i < _stage.Tiles.Count; i++)
            {
                var isForest = i == 1;
                Assert.That(TestGames.IsSwappedIn(_stage.Tiles[i]), Is.EqualTo(isForest), _stage.Tiles[i].name);
                Assert.That(_stage.Tiles[i].Find(BoardStage.BodyName).GetComponent<StandInTint>() != null, Is.EqualTo(!isForest), _stage.Tiles[i].name);
            }
        }

        [Test]
        public void TheStageSwapsInAUnitByTheVisualIdOfItsKind()
        {
            var fighter = Track(TestGames.Prefab("Fighter"));
            var look = new Look(units: new[] { new LookEntry<GameObject>(TestGames.FighterVisual, fighter) });

            _stage = BoardStage.Create(TestGames.Game(), look);

            Assert.That(_stage.Units, Has.Count.EqualTo(2));
            foreach (var unit in _stage.Units)
            {
                Assert.That(TestGames.IsSwappedIn(unit), Is.True, unit.name);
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
