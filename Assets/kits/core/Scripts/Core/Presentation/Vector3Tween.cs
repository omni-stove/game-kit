using System.Numerics;

namespace GameKit.Core
{
    public sealed class Vector3Tween
    {
        public Vector3Tween(Vector3 from, Vector3 to, float seconds, EaseKind kind, EaseSpec spec = null)
        {
            From = SpecGuard.Finite(from, nameof(from));
            To = SpecGuard.Finite(to, nameof(to));
            Timing = new Tween(0f, 1f, seconds, kind, spec);
        }

        public Vector3 From { get; }

        public Vector3 To { get; }

        // 秒数と曲線は float の Tween と同じ決まりで進めたいので、0 から 1 へ動く Tween に持たせて重みだけ借りる。
        public Tween Timing { get; }

        public float Seconds => Timing.Seconds;

        public EaseKind Kind => Timing.Kind;

        public bool IsFinished(float elapsed)
        {
            return Timing.IsFinished(elapsed);
        }

        public Vector3 Value(float elapsed)
        {
            return Timing.IsFinished(elapsed) ? To : Tween.Lerp(From, To, Timing.Weight(elapsed));
        }
    }
}
