namespace Rpg.Runtime
{
    // ステータスの 1 行。装備の候補を指している間は After に付け替えた後の値が入り、それ以外は Before と同じ。
    public readonly struct StatRow
    {
        public StatRow(string name, float before, float after)
        {
            Name = name ?? string.Empty;
            Before = before;
            After = after;
        }

        public string Name { get; }

        public float Before { get; }

        public float After { get; }

        public float Difference => After - Before;

        public bool Changes => Before != After;
    }
}
