using System;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed partial class GameKitRuntimeBoundaryTests
    {
        internal static readonly Type[] RhythmTypes =
        {
            typeof(SongClock),
            typeof(SongClockState),
            typeof(LatencySettingsStore),
        };

        // 補正値は FileSaveStorage のスロットとして置くので、ファイル名として通る名前にしておく。
        [Test]
        public void TheLatencySaveIsASlotOfTheFileStorage()
        {
            Assert.DoesNotThrow(() => FileSaveStorage.ValidateSlot(LatencySettingsStore.DefaultSlot));
            Assert.That(LatencySettingsStore.LogTag, Is.EqualTo("[Rhythm]"));
        }
    }
}
