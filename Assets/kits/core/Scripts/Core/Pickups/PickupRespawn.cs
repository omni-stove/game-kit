namespace GameKit.Core
{
    public sealed class PickupRespawn
    {
        private readonly Countdown _countdown;

        public PickupRespawn(float respawnSeconds)
        {
            _countdown = new Countdown(SpecGuard.NonNegativeFinite(respawnSeconds, nameof(respawnSeconds)));
            IsAvailable = true;
        }

        public float RespawnSeconds => _countdown.Seconds;

        public bool Respawns => RespawnSeconds > 0f;

        public bool IsAvailable { get; private set; }

        public float? RemainingSeconds => !IsAvailable && Respawns ? _countdown.RemainingSeconds : (float?)null;

        public bool Collect()
        {
            if (!IsAvailable)
            {
                return false;
            }

            IsAvailable = false;

            // 0 秒の拾い物は二度と出ないので、数え始めない。
            if (Respawns)
            {
                _countdown.Start();
            }

            return true;
        }

        public bool Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (IsAvailable || !_countdown.Tick(deltaSeconds))
            {
                return false;
            }

            IsAvailable = true;
            return true;
        }
    }
}
