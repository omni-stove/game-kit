using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Shmup.Core
{
    // 弾幕の型。角度は度で、+x を 0 として反時計回りに測る。速さは 1 秒あたりの距離、角速度は 1 秒あたりの度。
    // 弾の見た目は表示の型を持たず、キーの文字列 (visualId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class Pattern
    {
        public const int DefaultCount = 1;
        public const float DefaultAngle = 270f;
        public const float DefaultSpread = 0f;
        public const float DefaultSpin = 0f;
        public const float DefaultSpeed = 120f;
        public const float DefaultAcceleration = 0f;
        public const float DefaultAngularVelocity = 0f;
        public const float DefaultRadius = 4f;
        public const float DefaultInterval = 0f;
        public const int DefaultRepeat = 1;

        public Pattern(
            string id,
            PatternKind kind,
            int count = DefaultCount,
            float angle = DefaultAngle,
            float spread = DefaultSpread,
            float spin = DefaultSpin,
            float speed = DefaultSpeed,
            float acceleration = DefaultAcceleration,
            float angularVelocity = DefaultAngularVelocity,
            float radius = DefaultRadius,
            float interval = DefaultInterval,
            int repeat = DefaultRepeat,
            string visualId = null,
            IEnumerable<PatternStep> steps = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            Kind = SpecGuard.Defined(kind, nameof(kind));
            Count = SpecGuard.AtLeast(count, 1, nameof(count));
            Angle = Finite(angle, nameof(angle));
            Spread = SpecGuard.NonNegativeFinite(spread, nameof(spread));
            if (Spread > 360f)
            {
                throw new ArgumentOutOfRangeException(nameof(spread), spread, "spread must be at most 360");
            }

            // 円形は全方位に等分するので広がりを、回すのは渦巻きだけなので回転を、他の型に書いたら黙って捨てずに断る。
            if (Spread > 0f && (Kind == PatternKind.Ring || Kind == PatternKind.Spiral))
            {
                throw new ArgumentException("spread is only for Aimed and Fan; " + Kind + " splits the full circle", nameof(spread));
            }

            Spin = Finite(spin, nameof(spin));
            if (Spin != 0f && Kind != PatternKind.Spiral)
            {
                throw new ArgumentException("spin is only for Spiral", nameof(spin));
            }

            Speed = SpecGuard.NonNegativeFinite(speed, nameof(speed));
            Acceleration = Finite(acceleration, nameof(acceleration));
            AngularVelocity = Finite(angularVelocity, nameof(angularVelocity));
            Radius = SpecGuard.NonNegativeFinite(radius, nameof(radius));
            Interval = SpecGuard.NonNegativeFinite(interval, nameof(interval));
            Repeat = SpecGuard.AtLeast(repeat, 1, nameof(repeat));
            VisualId = SpecGuard.ReferenceId(visualId);

            var list = new List<PatternStep>();
            if (steps != null)
            {
                foreach (var step in steps)
                {
                    if (step == null)
                    {
                        throw new ArgumentException("steps must not contain null", nameof(steps));
                    }

                    list.Add(step);
                }
            }

            if (Kind == PatternKind.Sequence && list.Count == 0)
            {
                throw new ArgumentException("a Sequence needs at least one step", nameof(steps));
            }

            if (Kind != PatternKind.Sequence && list.Count > 0)
            {
                throw new ArgumentException("steps are only for Sequence", nameof(steps));
            }

            // 再生は遅れの順に段を始めるので、書いた順ではなく遅れの順に並べておく。同じ遅れは書いた順を保つ。
            var ordered = new List<PatternStep>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                var at = ordered.Count;
                while (at > 0 && ordered[at - 1].Delay > list[i].Delay)
                {
                    at--;
                }

                ordered.Insert(at, list[i]);
            }

            Steps = new ReadOnlyCollection<PatternStep>(ordered);
        }

        public string Id { get; }

        public PatternKind Kind { get; }

        public int Count { get; }

        public float Angle { get; }

        public float Spread { get; }

        public float Spin { get; }

        public float Speed { get; }

        public float Acceleration { get; }

        public float AngularVelocity { get; }

        public float Radius { get; }

        public float Interval { get; }

        public int Repeat { get; }

        public string VisualId { get; }

        public IReadOnlyList<PatternStep> Steps { get; }

        private static float Finite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be a finite number");
            }

            return value;
        }
    }
}
