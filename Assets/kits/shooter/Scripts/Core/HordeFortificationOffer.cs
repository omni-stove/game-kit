namespace Shooter.Core
{
    public readonly struct HordeFortificationOffer
    {
        public HordeFortificationOffer(
            HordeFortificationAction action, int fortificationId, string nameKey, int cost, HordePurchaseVerdict verdict, string keyLabel)
        {
            Action = action;
            FortificationId = fortificationId;
            NameKey = nameKey ?? string.Empty;
            Cost = cost;
            Verdict = verdict;
            KeyLabel = keyLabel ?? string.Empty;
        }

        public HordeFortificationAction Action { get; }

        public int FortificationId { get; }

        public string NameKey { get; }

        public int Cost { get; }

        public HordePurchaseVerdict Verdict { get; }

        public string KeyLabel { get; }
    }
}
