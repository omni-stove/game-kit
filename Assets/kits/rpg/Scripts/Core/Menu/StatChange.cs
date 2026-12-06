using GameKit.Core;

namespace Rpg.Core
{
    public sealed class StatChange
    {
        public StatChange(string statId, float before, float after)
        {
            StatId = SpecLists.Id(statId, nameof(statId));
            Before = before;
            After = after;
        }

        public string StatId { get; }

        public float Before { get; }

        public float After { get; }

        public float Difference => After - Before;
    }
}
