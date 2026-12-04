using System;
using System.Numerics;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class MapRevealTests
    {
        // 原点 (0, 0) から 10 m のマスが 10 x 10 並ぶ。マス (c, r) の中心は (10c + 5, 10r + 5)。
        private static readonly MapRevealSpec _spec = new MapRevealSpec(cellSize: 10f, revealRadius: 10f, originX: 0f, originZ: 0f, columns: 10, rows: 10);

        [Test]
        public void OnlyTheCellsAroundThePositionAreRevealed()
        {
            var reveal = new MapReveal(_spec);

            var revealed = reveal.Reveal(new Vector3(25f, 3f, 25f));

            Assert.That(revealed, Is.EqualTo(5));
            Assert.That(reveal.RevealedCount, Is.EqualTo(5));
            Assert.That(reveal.IsRevealed(2, 2), Is.True);
            Assert.That(reveal.IsRevealed(1, 2), Is.True);
            Assert.That(reveal.IsRevealed(3, 2), Is.True);
            Assert.That(reveal.IsRevealed(2, 1), Is.True);
            Assert.That(reveal.IsRevealed(2, 3), Is.True);
            Assert.That(reveal.IsRevealed(1, 1), Is.False);
            Assert.That(reveal.IsRevealed(3, 3), Is.False);
            Assert.That(reveal.IsRevealed(0, 2), Is.False);
            Assert.That(reveal.IsRevealed(4, 2), Is.False);
            Assert.That(reveal.IsRevealed(new Vector3(28f, -50f, 21f)), Is.True);
            Assert.That(reveal.IsRevealed(new Vector3(85f, 0f, 85f)), Is.False);
            Assert.That(reveal.RevealedFraction, Is.EqualTo(0.05f));
        }

        [Test]
        public void RevealingAgainCountsOnlyTheNewCells()
        {
            var reveal = new MapReveal(_spec);
            reveal.Reveal(new Vector3(25f, 0f, 25f));

            Assert.That(reveal.Reveal(new Vector3(25f, 0f, 25f)), Is.EqualTo(0));
            Assert.That(reveal.Reveal(new Vector3(35f, 0f, 25f)), Is.EqualTo(3));
            Assert.That(reveal.RevealedCount, Is.EqualTo(8));
            Assert.That(reveal.IsRevealed(4, 2), Is.True);
            Assert.That(reveal.IsRevealed(3, 1), Is.True);
            Assert.That(reveal.IsRevealed(3, 3), Is.True);
        }

        [Test]
        public void TheCellUnderfootOpensEvenWithASmallRadius()
        {
            var reveal = new MapReveal(new MapRevealSpec(cellSize: 10f, revealRadius: 0f, originX: 0f, originZ: 0f, columns: 4, rows: 4));

            Assert.That(reveal.Reveal(new Vector3(1f, 0f, 38f)), Is.EqualTo(1));
            Assert.That(reveal.IsRevealed(0, 3), Is.True);
        }

        [Test]
        public void TheGridEdgeClipsTheRevealedCells()
        {
            var reveal = new MapReveal(_spec);

            Assert.That(reveal.Reveal(new Vector3(5f, 0f, 5f)), Is.EqualTo(3));
            Assert.That(reveal.IsRevealed(0, 0), Is.True);
            Assert.That(reveal.IsRevealed(1, 0), Is.True);
            Assert.That(reveal.IsRevealed(0, 1), Is.True);

            Assert.That(reveal.Reveal(new Vector3(-500f, 0f, 500f)), Is.EqualTo(0));
            Assert.That(reveal.Reveal(new Vector3(-5f, 0f, 55f)), Is.EqualTo(1));
            Assert.That(reveal.IsRevealed(0, 5), Is.True);
            Assert.That(reveal.IsRevealed(new Vector3(-5f, 0f, 55f)), Is.False);
            Assert.That(reveal.RevealedCount, Is.EqualTo(4));
        }

        [Test]
        public void CellsMapToAndFromPositions()
        {
            var reveal = new MapReveal(new MapRevealSpec(cellSize: 4f, revealRadius: 1f, originX: -20f, originZ: 8f, columns: 10, rows: 5));

            Assert.That(reveal.TryCellOf(new Vector3(-20f, 0f, 8f), out var column, out var row), Is.True);
            Assert.That(column, Is.EqualTo(0));
            Assert.That(row, Is.EqualTo(0));
            Assert.That(reveal.TryCellOf(new Vector3(-9f, 0f, 27.9f), out column, out row), Is.True);
            Assert.That(column, Is.EqualTo(2));
            Assert.That(row, Is.EqualTo(4));
            Assert.That(reveal.TryCellOf(new Vector3(20f, 0f, 8f), out column, out row), Is.False);
            Assert.That(column, Is.EqualTo(-1));
            Assert.That(reveal.TryCellOf(new Vector3(0f, 0f, 7.9f), out _, out _), Is.False);
            Assert.That(reveal.CellCenter(2, 4), Is.EqualTo(new Vector3(-10f, 0f, 26f)));
        }

        [Test]
        public void SavingAndRestoringKeepsTheSameCells()
        {
            var reveal = new MapReveal(_spec);
            reveal.Reveal(new Vector3(25f, 0f, 25f));
            reveal.Reveal(new Vector3(95f, 0f, 95f));
            var saved = reveal.ToBase64();

            var restored = new MapReveal(_spec);
            Assert.That(restored.TryRestore(saved, out var problem), Is.True, problem);

            Assert.That(problem, Is.Null);
            Assert.That(restored.RevealedCount, Is.EqualTo(reveal.RevealedCount));
            for (var row = 0; row < _spec.Rows; row++)
            {
                for (var column = 0; column < _spec.Columns; column++)
                {
                    Assert.That(restored.IsRevealed(column, row), Is.EqualTo(reveal.IsRevealed(column, row)), $"cell ({column}, {row})");
                }
            }

            Assert.That(restored.ToBase64(), Is.EqualTo(saved));
        }

        [Test]
        public void TheSavedFormHasAHeaderAndOneBitPerCell()
        {
            var reveal = new MapReveal(new MapRevealSpec(cellSize: 1f, revealRadius: 0f, originX: 0f, originZ: 0f, columns: 3, rows: 3));
            reveal.Reveal(new Vector3(0.5f, 0f, 0.5f));
            reveal.Reveal(new Vector3(2.5f, 0f, 2.5f));

            var data = Convert.FromBase64String(reveal.ToBase64());

            Assert.That(data, Is.EqualTo(new byte[] { 1, 3, 0, 0, 0, 3, 0, 0, 0, 0x01, 0x01 }));
        }

        [Test]
        public void ABrokenSaveIsRefusedAndKeepsTheCurrentCells()
        {
            var reveal = new MapReveal(_spec);
            reveal.Reveal(new Vector3(25f, 0f, 25f));
            var other = new MapReveal(new MapRevealSpec(cellSize: 10f, revealRadius: 10f, originX: 0f, originZ: 0f, columns: 5, rows: 20));
            var good = Convert.FromBase64String(new MapReveal(_spec).ToBase64());

            Assert.That(reveal.TryRestore(null, out var empty), Is.False);
            Assert.That(empty, Is.EqualTo("the saved map reveal is empty"));
            Assert.That(reveal.TryRestore("not base64!", out var notBase64), Is.False);
            Assert.That(notBase64, Does.StartWith("the saved map reveal is not Base64"));
            Assert.That(reveal.TryRestore(Convert.ToBase64String(new byte[] { 1, 10, 0 }), out var tooShort), Is.False);
            Assert.That(tooShort, Is.EqualTo("the saved map reveal is too short to have a header"));
            Assert.That(reveal.TryRestore(other.ToBase64(), out var otherGrid), Is.False);
            Assert.That(otherGrid, Is.EqualTo("the saved map reveal is for a 5x20 grid, but the map is 10x10"));

            var newer = (byte[])good.Clone();
            newer[0] = 2;
            Assert.That(reveal.TryRestore(Convert.ToBase64String(newer), out var version), Is.False);
            Assert.That(version, Is.EqualTo("the saved map reveal has an unknown version 2"));

            var cut = new byte[good.Length - 1];
            Array.Copy(good, cut, cut.Length);
            Assert.That(reveal.TryRestore(Convert.ToBase64String(cut), out var shortCells), Is.False);
            Assert.That(shortCells, Is.EqualTo("the saved map reveal has 12 bytes of cells, but a 10x10 grid needs 13"));

            var outside = (byte[])good.Clone();
            outside[outside.Length - 1] = 0x10;
            Assert.That(reveal.TryRestore(Convert.ToBase64String(outside), out var spare), Is.False);
            Assert.That(spare, Is.EqualTo("the saved map reveal marks cells outside the grid"));

            Assert.That(reveal.RevealedCount, Is.EqualTo(5));
            Assert.That(reveal.IsRevealed(2, 2), Is.True);
        }

        [Test]
        public void ClearForgetsEveryCell()
        {
            var reveal = new MapReveal(_spec);
            reveal.Reveal(new Vector3(25f, 0f, 25f));

            reveal.Clear();

            Assert.That(reveal.RevealedCount, Is.EqualTo(0));
            Assert.That(reveal.IsRevealed(2, 2), Is.False);
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var reveal = new MapReveal(_spec);

            Assert.Throws<ArgumentOutOfRangeException>(() => reveal.Reveal(new Vector3(float.NaN, 0f, 0f)));
            Assert.Throws<ArgumentOutOfRangeException>(() => reveal.IsRevealed(10, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => reveal.IsRevealed(0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => reveal.CellCenter(-1, 0));
        }

        [Test]
        public void TheSpecRefusesValuesOutOfRange()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(cellSize: 0f)).ParamName, Is.EqualTo("cellSize"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(revealRadius: -1f)).ParamName, Is.EqualTo("revealRadius"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(originX: float.NaN)).ParamName, Is.EqualTo("originX"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(originZ: float.PositiveInfinity)).ParamName, Is.EqualTo("originZ"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(columns: 0)).ParamName, Is.EqualTo("columns"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(rows: 0)).ParamName, Is.EqualTo("rows"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new MapRevealSpec(columns: 2048, rows: 1024)).ParamName, Is.EqualTo("rows"));
            Assert.That(new MapRevealSpec(columns: 1024, rows: 1024).CellCount, Is.EqualTo(MapRevealSpec.MaxCells));
        }

        [Test]
        public void TheDefaultsCoverAThousandMetreSquare()
        {
            var spec = MapRevealSpec.Default;

            Assert.That(spec.CellSize, Is.EqualTo(10f));
            Assert.That(spec.RevealRadius, Is.EqualTo(30f));
            Assert.That(spec.OriginX, Is.EqualTo(-500f));
            Assert.That(spec.OriginZ, Is.EqualTo(-500f));
            Assert.That(spec.Columns, Is.EqualTo(100));
            Assert.That(spec.Rows, Is.EqualTo(100));
            Assert.That(new MapReveal().Spec, Is.SameAs(spec));
            Assert.That(spec.ToString(), Is.EqualTo("cell=10 radius=30 origin=(-500, -500) grid=100x100"));
        }
    }
}
