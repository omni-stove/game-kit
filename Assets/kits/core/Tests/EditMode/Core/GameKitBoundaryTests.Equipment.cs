namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea EquipmentArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(EquipmentSlotSpec),
                typeof(EquipmentModifierSpec),
                typeof(EquipmentItemSpec),
                typeof(EquipmentSpec),
                typeof(EquipmentJson),
                typeof(EquippedItem),
                typeof(EquipmentResult),
                typeof(Equipment),
                typeof(EquipmentSave),
            },
            new[]
            {
                typeof(EquipmentSpec),
                typeof(EquipmentJson),
                typeof(Equipment),
                typeof(EquipmentSave),
            });
    }
}
