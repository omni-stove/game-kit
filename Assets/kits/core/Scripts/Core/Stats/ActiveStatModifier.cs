namespace GameKit.Core
{
    public sealed class ActiveStatModifier
    {
        internal ActiveStatModifier(StatModifier modifier)
        {
            Modifier = modifier;
            RemainingSeconds = modifier.DurationSeconds;
        }

        public StatModifier Modifier { get; internal set; }

        public float RemainingSeconds { get; internal set; }
    }
}
