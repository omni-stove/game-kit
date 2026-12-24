using System;

namespace GameKit.Core
{
    // 刻みの間に入れる印。Step 番目の刻みの前に起きたことを表し、Id の意味 (続きからのやり直しなど) はキットが決める。
    public readonly struct InputReplayMark : IEquatable<InputReplayMark>
    {
        public InputReplayMark(int step, int id)
        {
            if (step < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(step), step, "step must not be negative");
            }

            Step = step;
            Id = id;
        }

        public int Step { get; }

        public int Id { get; }

        public bool Equals(InputReplayMark other)
        {
            return Step == other.Step && Id == other.Id;
        }

        public override bool Equals(object obj)
        {
            return obj is InputReplayMark other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked((Step * 397) ^ Id);
        }

        public static bool operator ==(InputReplayMark left, InputReplayMark right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(InputReplayMark left, InputReplayMark right)
        {
            return !left.Equals(right);
        }

        public override string ToString()
        {
            return "step " + ReplayFile.Text(Step) + " mark " + ReplayFile.Text(Id);
        }
    }
}
