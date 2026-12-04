namespace GameKit.Core
{
    public sealed class EquipmentSlotSpec
    {
        public EquipmentSlotSpec(string id, string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public string NameKey { get; }
    }
}
