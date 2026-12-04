using System.Globalization;

namespace GameKit.Core
{
    public static class BackupSaveLog
    {
        public const string Tag = "[Save]";

        public static string Restored(string slot, int generation, string generationSlot)
        {
            return $"{Tag} save slot={slot} is missing or unreadable; restored backup generation={generation.ToString(CultureInfo.InvariantCulture)} slot={generationSlot}";
        }

        public static string NothingRestorable(string slot, int generations)
        {
            return $"{Tag} save slot={slot} and its {generations.ToString(CultureInfo.InvariantCulture)} backup generations are all missing or unreadable; treating it as no save";
        }
    }
}
