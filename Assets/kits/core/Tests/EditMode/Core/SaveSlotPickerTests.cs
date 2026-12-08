using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SaveSlotPickerTests
    {
        private static readonly string[] _slots = { "slot-1", "slot-2", "slot-3" };

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _firstTwo = { "slot-1", "slot-2" };

        [Test]
        public void TheLatestIsTheReadSlotSavedLast()
        {
            var reads = Reads(
                ("slot-1", Saved(2026, 3, 1)),
                ("slot-2", Saved(2026, 5, 1)),
                ("slot-3", Saved(2026, 4, 1)));

            Assert.That(SaveSlotPicker.Latest(_slots, reads), Is.EqualTo("slot-2"));
        }

        [Test]
        public void TheLatestSkipsEmptyAndBrokenSlots()
        {
            var reads = Reads(
                ("slot-1", SaveSlotInfoRead.Corrupt("bad json")),
                ("slot-2", null),
                ("slot-3", Saved(2026, 1, 1)));

            Assert.That(SaveSlotPicker.Latest(_slots, reads), Is.EqualTo("slot-3"));
        }

        [Test]
        public void WithoutAnyReadSlotThereIsNoLatest()
        {
            var reads = Reads(("slot-1", SaveSlotInfoRead.Corrupt("bad json")));

            Assert.That(SaveSlotPicker.Latest(_slots, reads), Is.Null);
            Assert.That(SaveSlotPicker.Latest(Array.Empty<string>(), reads), Is.Null);
        }

        [Test]
        public void TheLatestOfTwoSavedAtTheSameTimeIsTheEarlierSlot()
        {
            var reads = Reads(
                ("slot-1", Saved(2026, 1, 1)),
                ("slot-2", Saved(2026, 2, 1)),
                ("slot-3", Saved(2026, 2, 1)));

            Assert.That(SaveSlotPicker.Latest(_slots, reads), Is.EqualTo("slot-2"));
        }

        [Test]
        public void ANewGameTakesTheFirstEmptyOrBrokenSlot()
        {
            var empty = Reads(
                ("slot-1", Saved(2026, 1, 1)),
                ("slot-3", Saved(2026, 2, 1)));
            var broken = Reads(
                ("slot-1", Saved(2026, 1, 1)),
                ("slot-2", Saved(2026, 2, 1)),
                ("slot-3", SaveSlotInfoRead.Corrupt("bad json")));

            Assert.That(SaveSlotPicker.ForNewGame(_slots, empty), Is.EqualTo("slot-2"));
            Assert.That(SaveSlotPicker.ForNewGame(_slots, broken), Is.EqualTo("slot-3"));
        }

        [Test]
        public void ANewGameWithEverySlotUsedTakesTheOldestSave()
        {
            var reads = Reads(
                ("slot-1", Saved(2026, 3, 1)),
                ("slot-2", Saved(2026, 1, 1)),
                ("slot-3", Saved(2026, 1, 1)));

            Assert.That(SaveSlotPicker.ForNewGame(_slots, reads), Is.EqualTo("slot-2"));
            Assert.That(SaveSlotPicker.ForNewGame(Array.Empty<string>(), reads), Is.Null);
        }

        [Test]
        public void ANewGameStopsReadingAtTheFirstFreeSlot()
        {
            var read = new List<string>();

            SaveSlotPicker.ForNewGame(_slots, slot =>
            {
                read.Add(slot);
                return slot == "slot-2" ? SaveSlotInfoRead.Missing : Saved(2026, 1, 1);
            });

            Assert.That(read, Is.EqualTo(_firstTwo));
        }

        [TestCase(0, "0:00")]
        [TestCase(59, "0:00")]
        [TestCase(60, "0:01")]
        [TestCase(3599, "0:59")]
        [TestCase(3600, "1:00")]
        [TestCase(45296, "12:34")]
        [TestCase(360000, "100:00")]
        [TestCase(-5, "0:00")]
        [TestCase(int.MaxValue, "596523:14")]
        public void ThePlayTimeIsHoursAndTwoDigitMinutes(int seconds, string expected)
        {
            Assert.That(SaveSlotPicker.PlayTime(seconds), Is.EqualTo(expected));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            Func<string, SaveSlotInfoRead> none = slot => SaveSlotInfoRead.Missing;
            Assert.Throws<ArgumentNullException>(() => SaveSlotPicker.Latest(null, none));
            Assert.Throws<ArgumentNullException>(() => SaveSlotPicker.Latest(_slots, null));
            Assert.Throws<ArgumentNullException>(() => SaveSlotPicker.ForNewGame(null, none));
            Assert.Throws<ArgumentNullException>(() => SaveSlotPicker.ForNewGame(_slots, null));
            Assert.Throws<ArgumentException>(() => SaveSlotPicker.Latest(new[] { "slot-1", null }, none));
            Assert.Throws<ArgumentException>(() => SaveSlotPicker.ForNewGame(new string[] { null }, none));
        }

        private static SaveSlotInfoRead Saved(int year, int month, int day)
        {
            return SaveSlotInfoRead.Found(new SaveSlotInfo(new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc), 0, "area.test"));
        }

        // 書いていないスロットは空き (Missing) として読む。
        private static Func<string, SaveSlotInfoRead> Reads(params (string Slot, SaveSlotInfoRead Read)[] reads)
        {
            var bySlot = new Dictionary<string, SaveSlotInfoRead>();
            foreach (var (slot, read) in reads)
            {
                bySlot[slot] = read;
            }

            return slot => bySlot.TryGetValue(slot, out var read) ? read : SaveSlotInfoRead.Missing;
        }
    }
}
