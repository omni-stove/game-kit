using System;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class SelectionTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly int[] _three = { 3 };

        private static readonly int[] _four = { 4 };

        private static readonly int[] _five = { 5 };

        private static readonly int[] _threeFour = { 3, 4 };

        private static readonly int[] _fourFive = { 4, 5 };

        private static readonly int[] _threeFive = { 3, 5 };

        private static readonly int[] _threeFourFive = { 3, 4, 5 };

        [Test]
        public void SelectingReplacesAndAddingKeepsTheOrderWithoutRepeats()
        {
            var selection = new Selection();

            selection.SelectUnits(_threeFour, false);
            selection.SelectUnits(_fourFive, true);
            Assert.That(selection.Units, Is.EqualTo(_threeFourFive));

            selection.SelectUnits(_five, false);
            Assert.That(selection.Units, Is.EqualTo(_five));
        }

        [Test]
        public void ToggleAddsOrRemovesOneUnit()
        {
            var selection = new Selection();
            selection.SelectUnits(_threeFour, false);

            selection.ToggleUnit(4);
            selection.ToggleUnit(5);

            Assert.That(selection.Units, Is.EqualTo(_threeFive));
        }

        [Test]
        public void ABuildingAndUnitsAreNeverSelectedTogether()
        {
            var selection = new Selection();
            selection.SelectUnits(_three, false);

            selection.SelectBuilding(2);
            Assert.That(selection.Units, Is.Empty);
            Assert.That(selection.BuildingId, Is.EqualTo(2));

            selection.SelectUnits(_four, true);
            Assert.That(selection.BuildingId, Is.EqualTo(0));
            Assert.That(selection.Units, Is.EqualTo(_four));
        }

        [Test]
        public void ClearingAnEmptySelectionDoesNotReportAChange()
        {
            var selection = new Selection();
            var changes = 0;
            selection.Changed += () => changes++;

            selection.Clear();
            selection.SelectUnits(_three, false);
            selection.Clear();

            Assert.That(changes, Is.EqualTo(2));
            Assert.That(selection.IsEmpty, Is.True);
        }

        [Test]
        public void PruneDropsFallenUnitsAndBuildings()
        {
            var match = Skirmish.NewMatch();
            var selection = new Selection();
            selection.SelectUnits(new[] { Skirmish.BlueWorkerA, Skirmish.BlueWorkerB }, false);
            match.Game.Damage(Skirmish.BlueWorkerA, 1000);

            Assert.That(selection.Prune(match.Game), Is.True);
            Assert.That(selection.Units, Is.EqualTo(new[] { Skirmish.BlueWorkerB }));
            Assert.That(selection.Prune(match.Game), Is.False);

            selection.SelectBuilding(Skirmish.BlueBaseId);
            match.Game.Damage(Skirmish.BlueBaseId, 100000);
            Assert.That(selection.Prune(match.Game), Is.True);
            Assert.That(selection.IsEmpty, Is.True);
        }

        [Test]
        public void AGroupRemembersTheUnitsAndRecallsTheLivingOnes()
        {
            var match = Skirmish.NewMatch();
            var selection = new Selection();
            selection.SelectUnits(new[] { Skirmish.BlueWorkerA, Skirmish.BlueSoldier }, false);
            selection.Assign(1);
            selection.Clear();
            match.Game.Damage(Skirmish.BlueWorkerA, 1000);

            Assert.That(selection.Recall(1, match.Game, false), Is.True);
            Assert.That(selection.Units, Is.EqualTo(new[] { Skirmish.BlueSoldier }));
            Assert.That(selection.GroupOf(1), Is.EqualTo(new[] { Skirmish.BlueSoldier }));
        }

        [Test]
        public void RecallingAnEmptyOrUnknownGroupLeavesTheSelection()
        {
            var match = Skirmish.NewMatch();
            var selection = new Selection();
            selection.SelectUnits(new[] { Skirmish.BlueWorkerB }, false);
            selection.Assign(2);
            match.Game.Damage(Skirmish.BlueWorkerB, 1000);
            selection.SelectUnits(new[] { Skirmish.BlueSoldier }, false);

            Assert.That(selection.Recall(2, match.Game, false), Is.False);
            Assert.That(selection.Recall(7, match.Game, false), Is.False);
            Assert.That(selection.Units, Is.EqualTo(new[] { Skirmish.BlueSoldier }));
        }

        [Test]
        public void IdZeroIsRefused()
        {
            var selection = new Selection();

            Assert.Throws<ArgumentOutOfRangeException>(() => selection.ToggleUnit(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => selection.SelectBuilding(0));
        }
    }
}
