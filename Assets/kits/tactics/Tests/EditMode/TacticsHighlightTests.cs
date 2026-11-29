using System;
using System.Collections.Generic;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    public sealed class TacticsHighlightTests
    {
        private const float Tolerance = 1e-4f;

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
        public void ThereIsOneHighlightForMovingAndOneForAttacking()
        {
            Assert.That(Enum.GetValues(typeof(TacticsHighlight)), Is.EqualTo(new[] { TacticsHighlight.Move, TacticsHighlight.Attack }));
        }

        [TestCase(TacticsHighlight.Move)]
        [TestCase(TacticsHighlight.Attack)]
        public void WithNoPrefabEachKindGetsAStandInPlateInItsOwnColor(TacticsHighlight kind)
        {
            _stage = TacticsStage.Create(TacticsTestGames.Game(), new TacticsLook());

            _stage.ShowRange(kind, new[] { new TacticsCell(1, 0) });

            var plate = Pool(kind)[0];
            var body = plate.Find(TacticsStage.BodyName);
            Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            Assert.That(body.localScale, Is.EqualTo(new Vector3(TacticsStage.HighlightInset, TacticsStage.HighlightHeight, TacticsStage.HighlightInset)));
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(kind == TacticsHighlight.Move ? TacticsStage.MoveColor : TacticsStage.AttackColor));
            Assert.That(plate.name, Does.StartWith(kind == TacticsHighlight.Move ? TacticsStage.MoveHighlightNamePrefix : TacticsStage.AttackHighlightNamePrefix));
            Assert.That(Pool(Other(kind)), Is.Empty, "the other kind is left alone");
        }

        [TestCase(TacticsHighlight.Move)]
        [TestCase(TacticsHighlight.Attack)]
        public void ASwappedInPrefabIsUsedOnlyForItsOwnKind(TacticsHighlight kind)
        {
            var prefab = Track(TacticsTestGames.Prefab("Highlight"));
            var look = kind == TacticsHighlight.Move ? new TacticsLook(moveHighlight: prefab) : new TacticsLook(attackHighlight: prefab);
            _stage = TacticsStage.Create(TacticsTestGames.Game(), look);

            _stage.ShowRange(kind, new[] { new TacticsCell(0, 1), new TacticsCell(2, 0) });
            _stage.ShowRange(Other(kind), new[] { new TacticsCell(1, 1) });

            Assert.That(Pool(kind), Has.Count.EqualTo(2));
            foreach (var plate in Pool(kind))
            {
                Assert.That(TacticsTestGames.IsSwappedIn(plate), Is.True, plate.name);
            }

            Assert.That(TacticsTestGames.IsSwappedIn(Pool(Other(kind))[0]), Is.False, "the other kind still falls back to the stand-in");
            Assert.That(Pool(Other(kind))[0].Find(TacticsStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null);
        }

        [Test]
        public void TheHighlightsAreStretchedToTheCellSizeOfTheRules()
        {
            var rules = new TacticsRulesSpec(cellSize: 2.5f);
            Assert.That(rules.CellSize, Is.Not.EqualTo(TacticsRulesSpec.DefaultCellSize));
            _stage = TacticsStage.Create(TacticsTestGames.Game(rules), null);

            _stage.ShowRange(TacticsHighlight.Move, new[] { new TacticsCell(2, 1) });
            _stage.ShowRange(TacticsHighlight.Attack, new[] { new TacticsCell(2, 1) });

            var move = _stage.MoveHighlights[0];
            var attack = _stage.AttackHighlights[0];
            Assert.That(move.localScale, Is.EqualTo(new Vector3(2.5f, 1f, 2.5f)));
            Assert.That(attack.localScale, Is.EqualTo(new Vector3(2.5f, 1f, 2.5f)));
            AssertNear(move.localPosition, new Vector3(2.5f, TacticsStage.MoveLift, -1.25f));
            Assert.That(attack.localPosition.y, Is.GreaterThan(move.localPosition.y), "the attack plate shows above the move plate on the same cell");
        }

        [Test]
        public void RefusesAKindItDoesNotKnow()
        {
            _stage = TacticsStage.Create(TacticsTestGames.Game(), null);

            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.ShowRange((TacticsHighlight)99, Array.Empty<TacticsCell>()));
        }

        private IReadOnlyList<Transform> Pool(TacticsHighlight kind)
        {
            return kind == TacticsHighlight.Move ? _stage.MoveHighlights : _stage.AttackHighlights;
        }

        private static TacticsHighlight Other(TacticsHighlight kind)
        {
            return kind == TacticsHighlight.Move ? TacticsHighlight.Attack : TacticsHighlight.Move;
        }

        private T Track<T>(T item)
            where T : Object
        {
            _made.Add(item);
            return item;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), actual + " is not " + expected);
        }
    }
}
