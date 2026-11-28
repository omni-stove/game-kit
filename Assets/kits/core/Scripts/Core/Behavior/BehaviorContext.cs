namespace GameKit.Core
{
    public sealed class BehaviorContext
    {
        internal BehaviorContext(Blackboard blackboard, BehaviorRandom random, int ticksPerSecond)
        {
            Blackboard = blackboard;
            Random = random;
            TicksPerSecond = ticksPerSecond;
            StepSeconds = 1f / ticksPerSecond;
        }

        public Blackboard Blackboard { get; }

        public BehaviorRandom Random { get; }

        public int TicksPerSecond { get; }

        public float StepSeconds { get; }

        public long Tick { get; internal set; }
    }
}
