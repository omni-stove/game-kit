namespace GameKit.Core
{
    public readonly struct SaveMenuDecision
    {
        public SaveMenuDecision(SaveMenuAction action, int slotNumber = 0)
        {
            Action = action;
            SlotNumber = slotNumber;
        }

        public SaveMenuAction Action { get; }

        // Save と Load のときのスロットの番号。ほかは 0
        public int SlotNumber { get; }
    }
}
