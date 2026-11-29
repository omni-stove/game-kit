using System;

namespace GameKit.Runtime
{
    public sealed class GroupHold
    {
        public GroupHold(GroupHoldSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public GroupHoldSpec Spec { get; }

        public int HoldingCount { get; private set; }

        public float ElapsedSeconds { get; private set; }

        public bool IsRunning { get; private set; }

        public bool IsCompleted { get; private set; }

        public float Progress
        {
            get
            {
                if (IsCompleted)
                {
                    return 1f;
                }

                return Spec.HoldSeconds > 0f ? ElapsedSeconds / Spec.HoldSeconds : 0f;
            }
        }

        public GroupHoldStep Tick(int holdingCount, float deltaSeconds)
        {
            if (holdingCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(holdingCount), holdingCount, "holdingCount must not be negative");
            }

            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must not be negative and must be finite");
            }

            HoldingCount = holdingCount;
            if (IsCompleted)
            {
                return GroupHoldStep.None;
            }

            if (holdingCount < Spec.RequiredCount)
            {
                if (!IsRunning)
                {
                    return GroupHoldStep.None;
                }

                IsRunning = false;
                if (Spec.ResetOnInterrupt)
                {
                    ElapsedSeconds = 0f;
                }

                return GroupHoldStep.Interrupted;
            }

            var step = IsRunning ? GroupHoldStep.None : GroupHoldStep.Started;
            IsRunning = true;
            ElapsedSeconds = Math.Min(ElapsedSeconds + deltaSeconds, Spec.HoldSeconds);
            if (ElapsedSeconds >= Spec.HoldSeconds)
            {
                IsRunning = false;
                IsCompleted = true;
                return GroupHoldStep.Completed;
            }

            return step;
        }

        public void Reset()
        {
            HoldingCount = 0;
            ElapsedSeconds = 0f;
            IsRunning = false;
            IsCompleted = false;
        }
    }
}
