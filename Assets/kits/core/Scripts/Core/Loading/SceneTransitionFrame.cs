using System;
using System.Globalization;

namespace GameKit.Core
{
    public readonly struct SceneTransitionFrame : IEquatable<SceneTransitionFrame>
    {
        public SceneTransitionFrame(SceneTransitionStage stage, float darkness, float progress)
        {
            Stage = stage;
            Darkness = darkness;
            Progress = progress;
        }

        public SceneTransitionStage Stage { get; }

        public float Darkness { get; }

        public float Progress { get; }

        public static bool operator ==(SceneTransitionFrame left, SceneTransitionFrame right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(SceneTransitionFrame left, SceneTransitionFrame right)
        {
            return !left.Equals(right);
        }

        public bool Equals(SceneTransitionFrame other)
        {
            return Stage == other.Stage && Darkness.Equals(other.Darkness) && Progress.Equals(other.Progress);
        }

        public override bool Equals(object obj)
        {
            return obj is SceneTransitionFrame other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Stage, Darkness, Progress);
        }

        public override string ToString()
        {
            return Stage + " darkness=" + Darkness.ToString("0.###", CultureInfo.InvariantCulture)
                + " progress=" + Progress.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
