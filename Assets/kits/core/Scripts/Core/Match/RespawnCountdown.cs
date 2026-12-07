namespace GameKit.Core
{
    public sealed class RespawnCountdown
    {
        private readonly Countdown _countdown;

        public RespawnCountdown(float delaySeconds)
        {
            _countdown = new Countdown(SpecGuard.NonNegativeFinite(delaySeconds, nameof(delaySeconds)));
        }

        public float DelaySeconds => _countdown.Seconds;

        public bool IsRunning => _countdown.IsRunning;

        public float RemainingSeconds => _countdown.RemainingSeconds;

        public void Start()
        {
            _countdown.Start();
        }

        public void Cancel()
        {
            _countdown.Cancel();
        }

        public bool Tick(float deltaSeconds)
        {
            return _countdown.Tick(deltaSeconds);
        }
    }
}
