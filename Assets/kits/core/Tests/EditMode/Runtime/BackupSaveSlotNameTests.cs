using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class BackupSaveSlotNameTests
    {
        [TestCase("profile")]
        [TestCase("campaign.save")]
        [TestCase("ends-with-dot.")]
        public void GenerationSlotsPassTheFileSlotCheck(string slot)
        {
            FileSaveStorage.ValidateSlot(slot);

            for (var generation = 1; generation <= BackupSaveSpec.MaxGenerations; generation++)
            {
                var generationSlot = BackupSaveStorage.GenerationSlot(slot, generation);

                Assert.DoesNotThrow(() => FileSaveStorage.ValidateSlot(generationSlot), generationSlot);
            }
        }
    }
}
