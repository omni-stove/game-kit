namespace GameKit.Core
{
    public sealed class PickupRespawn
    {
        private float _remaining;

        public PickupRespawn(float respawnSeconds)
        {
            RespawnSeconds = SpecGuard.NonNegativeFinite(respawnSeconds, nameof(respawnSeconds));
            IsAvailable = true;
        }

        public float RespawnSeconds { get; }

        public bool Respawns => RespawnSeconds > 0f;

        public bool IsAvailable { get; private set; }

        public float? RemainingSeconds => !IsAvailable && Respawns ? _remaining : (float?)null;

        public bool Collect()
        {
            if (!IsAvailable)
            {
                return false;
            }

            IsAvailable = false;
            _remaining = RespawnSeconds;
            return true;
        }

        public bool Tick(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            if (IsAvailable || !Respawns)
            {
                return false;
            }

            _remaining -= deltaSeconds;
            if (_remaining > 0f)
            {
                return false;
            }

            _remaining = 0f;
            IsAvailable = true;
            return true;
        }
    }
}
