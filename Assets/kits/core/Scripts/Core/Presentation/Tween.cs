using System;
using System.Numerics;

namespace GameKit.Core
{
    // UI の位置や大きさ、カメラの寄りなど、表示の型を選ばず使えるよう float と System.Numerics のベクトルで補間する。
    public sealed class Tween
    {
        public Tween(float from, float to, float seconds, EaseKind kind, EaseSpec spec = null)
        {
            From = SpecGuard.Finite(from, nameof(from));
            To = SpecGuard.Finite(to, nameof(to));
            Seconds = SpecGuard.NonNegativeFinite(seconds, nameof(seconds));
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Spec = spec ?? EaseSpec.Default;
        }

        public float From { get; }

        public float To { get; }

        public float Seconds { get; }

        public EaseKind Kind { get; }

        public EaseSpec Spec { get; }

        public bool IsFinished(float elapsed)
        {
            return Progress(elapsed) >= 1f;
        }

        public float Progress(float elapsed)
        {
            return Progress(elapsed, Seconds);
        }

        public float Weight(float elapsed)
        {
            return Ease.Evaluate(Kind, Progress(elapsed), Spec);
        }

        public float Value(float elapsed)
        {
            var progress = Progress(elapsed);
            if (progress >= 1f)
            {
                return To;
            }

            return Lerp(From, To, Ease.Evaluate(Kind, progress, Spec));
        }

        // 行き過ぎる曲線の重みは 0〜1 の外に出るので、範囲に押し込まずに外へ延ばす。
        public static float Lerp(float from, float to, float weight)
        {
            return from + ((to - from) * weight);
        }

        // Vector2.Lerp が重みを 0〜1 に押し込むかは実行環境の System.Numerics で違うので、式を自分で書く。
        public static Vector2 Lerp(Vector2 from, Vector2 to, float weight)
        {
            return from + ((to - from) * weight);
        }

        public static Vector3 Lerp(Vector3 from, Vector3 to, float weight)
        {
            return from + ((to - from) * weight);
        }

        private static float Progress(float elapsed, float seconds)
        {
            if (float.IsNaN(elapsed))
            {
                throw new ArgumentOutOfRangeException(nameof(elapsed), elapsed, nameof(elapsed) + " must be a number");
            }

            // 0 秒の Tween を割り算で扱うと 0 / 0 になるので、終わりの判定を先にする。
            if (elapsed >= seconds)
            {
                return 1f;
            }

            if (elapsed <= 0f)
            {
                return 0f;
            }

            return elapsed / seconds;
        }
    }
}
