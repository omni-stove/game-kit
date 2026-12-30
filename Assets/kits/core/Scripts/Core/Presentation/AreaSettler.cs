namespace GameKit.Core
{
    // 境目を行き来するたびにエリアが替わらないよう、新しいエリアに続けてとどまるまで今のエリアのままにする。
    // 空の Id は、どのエリアにもいないことを表す。
    public sealed class AreaSettler
    {
        private bool _started;
        private float _elapsed;

        public string Current { get; private set; } = string.Empty;

        public string Candidate { get; private set; } = string.Empty;

        // 今のエリアが替わったら true を返す。
        public bool Tick(string areaId, float deltaSeconds, float settleSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
            SpecGuard.NonNegativeFinite(settleSeconds, nameof(settleSeconds));
            var id = SpecGuard.ReferenceId(areaId);

            // 最初のエリアは比べる前のエリアが無いので待たない。待つと、始めた直後に別の曲が少しだけ鳴る。
            if (!_started)
            {
                _started = true;
                Candidate = id;
                return Settle();
            }

            if (id != Candidate)
            {
                Candidate = id;
                _elapsed = 0f;
            }
            else
            {
                _elapsed += deltaSeconds;
            }

            return (id == Current || _elapsed >= settleSeconds) && Settle();
        }

        private bool Settle()
        {
            _elapsed = 0f;
            if (Current == Candidate)
            {
                return false;
            }

            Current = Candidate;
            return true;
        }
    }
}
