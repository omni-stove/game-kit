using System.Globalization;

namespace GameKit.Core
{
    public static class SaveBundleLog
    {
        public const string Tag = BackupSaveLog.Tag;

        public static string WorldStateFromGeneration(string slot, int generation, string generationSlot)
        {
            return $"{Tag} world state of save slot={slot} came from backup generation={generation.ToString(CultureInfo.InvariantCulture)} slot={generationSlot} to match the save";
        }

        public static string NoMatchingWorldState(string slot, int generations)
        {
            return $"{Tag} no world state of save slot={slot} or its {generations.ToString(CultureInfo.InvariantCulture)} backup generations matches the save; placed objects start as placed";
        }
    }
}
