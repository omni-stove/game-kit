namespace GameKit.Core
{
    // 復活と拾い物の再出現で数え方を 1 つにそろえるため、どちらもこの型で数える。
    public sealed class Countdown
    {
        public Countdown(float seconds)
        {
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
        }

        public float Seconds { get; }

        public bool IsRunning { get; private set; }

        public float RemainingSeconds { get; private set; }

        public void Start()
        {
            IsRunning = true;
            RemainingSeconds = Seconds;
        }

        public void Cancel()
        {
            IsRunning = false;
            RemainingSeconds = 0f;
        }

        public bool Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (!IsRunning)
            {
                return false;
            }

            RemainingSeconds -= deltaSeconds;
            if (RemainingSeconds > 0f)
            {
                return false;
            }

            Cancel();
            return true;
        }
    }
}
