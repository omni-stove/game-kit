using System.Collections.Generic;

namespace GameKit.Core
{
    public static class PlatformOwnershipJson
    {
        public const string ResourcePath = "Tuning/ownership";

        public const string OwnedItem = "owned";

        private const string _kind = "ownership JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { OwnedItem };

        public static PlatformOwnershipSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var owned = SpecJsonReader.ReadStrings(fields, OwnedItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new PlatformOwnershipSpec(owned));
            });
        }
    }
}
