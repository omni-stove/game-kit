using System;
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
    public sealed class HighlightTests
    {
        private const float Tolerance = 1e-4f;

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
        public void ThereIsOneHighlightForMovingAndOneForAttacking()
        {
            Assert.That(Enum.GetValues(typeof(Highlight)), Is.EqualTo(new[] { Highlight.Move, Highlight.Attack }));
        }

        [TestCase(Highlight.Move)]
        [TestCase(Highlight.Attack)]
        public void WithNoPrefabEachKindGetsAStandInPlateInItsOwnColor(Highlight kind)
        {
            _stage = BoardStage.Create(TestGames.Game(), new Look());

            _stage.ShowRange(kind, new[] { new Cell(1, 0) });

            var plate = Pool(kind)[0];
            var body = plate.Find(BoardStage.BodyName);
            Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
            Assert.That(body.localScale, Is.EqualTo(new Vector3(BoardStage.HighlightInset, BoardStage.HighlightHeight, BoardStage.HighlightInset)));
            Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(kind == Highlight.Move ? BoardStage.MoveColor : BoardStage.AttackColor));
            Assert.That(plate.name, Does.StartWith(kind == Highlight.Move ? BoardStage.MoveHighlightNamePrefix : BoardStage.AttackHighlightNamePrefix));
            Assert.That(Pool(Other(kind)), Is.Empty, "the other kind is left alone");
        }

        [TestCase(Highlight.Move)]
        [TestCase(Highlight.Attack)]
        public void ASwappedInPrefabIsUsedOnlyForItsOwnKind(Highlight kind)
        {
            var prefab = Track(TestGames.Prefab("Highlight"));
            var look = kind == Highlight.Move ? new Look(moveHighlight: prefab) : new Look(attackHighlight: prefab);
            _stage = BoardStage.Create(TestGames.Game(), look);

            _stage.ShowRange(kind, new[] { new Cell(0, 1), new Cell(2, 0) });
            _stage.ShowRange(Other(kind), new[] { new Cell(1, 1) });

            Assert.That(Pool(kind), Has.Count.EqualTo(2));
            foreach (var plate in Pool(kind))
            {
                Assert.That(TestGames.IsSwappedIn(plate), Is.True, plate.name);
            }

            Assert.That(TestGames.IsSwappedIn(Pool(Other(kind))[0]), Is.False, "the other kind still falls back to the stand-in");
            Assert.That(Pool(Other(kind))[0].Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null);
        }

        [Test]
        public void TheHighlightsAreStretchedToTheCellSizeOfTheRules()
        {
            var rules = new RulesSpec(cellSize: 2.5f);
            Assert.That(rules.CellSize, Is.Not.EqualTo(RulesSpec.DefaultCellSize));
            _stage = BoardStage.Create(TestGames.Game(rules), null);

            _stage.ShowRange(Highlight.Move, new[] { new Cell(2, 1) });
            _stage.ShowRange(Highlight.Attack, new[] { new Cell(2, 1) });

            var move = _stage.MoveHighlights[0];
            var attack = _stage.AttackHighlights[0];
            Assert.That(move.localScale, Is.EqualTo(new Vector3(2.5f, 1f, 2.5f)));
            Assert.That(attack.localScale, Is.EqualTo(new Vector3(2.5f, 1f, 2.5f)));
            AssertNear(move.localPosition, new Vector3(2.5f, RulesSpec.DefaultMoveHighlightLift, -1.25f));
            Assert.That(attack.localPosition.y, Is.GreaterThan(move.localPosition.y), "the attack plate shows above the move plate on the same cell");
        }

        [Test]
        public void ThePlatesAndTheCursorAreLiftedByTheRules()
        {
            var rules = new RulesSpec(moveHighlightLift: 0.2f, attackHighlightLift: 0.1f, cursorLift: 0.3f);
            _stage = BoardStage.Create(TestGames.Game(rules), null);

            _stage.ShowRange(Highlight.Move, new[] { new Cell(1, 0) });
            _stage.ShowRange(Highlight.Attack, new[] { new Cell(1, 0) });
            _stage.ShowCursor(new Cell(1, 0));

            Assert.That(_stage.MoveHighlights[0].localPosition.y, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(_stage.AttackHighlights[0].localPosition.y, Is.EqualTo(0.1f).Within(1e-5f));
            Assert.That(_stage.Cursor.localPosition.y, Is.EqualTo(0.3f).Within(1e-5f));
        }

        [Test]
        public void RefusesAKindItDoesNotKnow()
        {
            _stage = BoardStage.Create(TestGames.Game(), null);

            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.ShowRange((Highlight)99, Array.Empty<Cell>()));
        }

        private IReadOnlyList<Transform> Pool(Highlight kind)
        {
            return kind == Highlight.Move ? _stage.MoveHighlights : _stage.AttackHighlights;
        }

        private static Highlight Other(Highlight kind)
        {
            return kind == Highlight.Move ? Highlight.Attack : Highlight.Move;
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
