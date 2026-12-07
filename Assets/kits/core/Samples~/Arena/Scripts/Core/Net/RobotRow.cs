using System.Numerics;
using GameKit.Core;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // スナップショットの 1 機分。位置と向き・体力・ダウン値を別々の部分にし、変わった部分だけを差分で送る。
    public struct RobotRow : ISnapshotEntity<RobotRow>
    {
        public const int PoseBit = 1;
        public const int HealthBit = 2;
        public const int DownBit = 4;
        public const int All = PoseBit | HealthBit | DownBit;

        // 足元の位置と、水平の向き。
        public int Id { get; set; }

        public Vector3 Position { get; set; }

        public Vector3 Facing { get; set; }

        public int Health { get; set; }

        public int MaxHealth { get; set; }

        public float DownValue { get; set; }

        public DownState DownState { get; set; }

        public int Present { get; set; }

        public int EntityId => Id;

        public int PresentBits => Present;

        public int AllBits => All;

        public int OptionalBits => 0;

        public int ChangedBits(in RobotRow baseline)
        {
            var bits = 0;
            if (!Same.Bits(Position, baseline.Position) || !Same.Bits(Facing, baseline.Facing))
            {
                bits |= PoseBit;
            }

            if (Health != baseline.Health || MaxHealth != baseline.MaxHealth)
            {
                bits |= HealthBit;
            }

            if (!Same.Bits(DownValue, baseline.DownValue) || DownState != baseline.DownState)
            {
                bits |= DownBit;
            }

            return bits;
        }

        public void WriteBits(MessageWriter writer, int bits)
        {
            if ((bits & PoseBit) != 0)
            {
                writer.WriteVector3(Position);
                writer.WriteVector3(Facing);
            }

            if ((bits & HealthBit) != 0)
            {
                writer.WriteInt32(Health);
                writer.WriteInt32(MaxHealth);
            }

            if ((bits & DownBit) != 0)
            {
                writer.WriteSingle(DownValue);
                writer.WriteByte((byte)DownState);
            }
        }

        public void ReadBits(MessageReader reader, int id, int bits)
        {
            Id = id;
            Present = bits;
            if ((bits & PoseBit) != 0)
            {
                Position = reader.ReadFiniteVector3("robot position");
                Facing = reader.ReadFiniteVector3("robot facing");
            }

            if ((bits & HealthBit) != 0)
            {
                Health = reader.ReadInt32AtLeast(0, "robot health");
                MaxHealth = reader.ReadInt32AtLeast(1, "robot max health");
            }

            if ((bits & DownBit) != 0)
            {
                DownValue = reader.ReadFiniteSingleBetween(0f, float.MaxValue, "robot down value");
                DownState = (DownState)reader.ReadByteBelow((int)DownState.GettingUp + 1, "robot down state");
            }
        }

        public void FillFrom(in RobotRow baseline)
        {
            if ((Present & PoseBit) == 0)
            {
                Position = baseline.Position;
                Facing = baseline.Facing;
            }

            if ((Present & HealthBit) == 0)
            {
                Health = baseline.Health;
                MaxHealth = baseline.MaxHealth;
            }

            if ((Present & DownBit) == 0)
            {
                DownValue = baseline.DownValue;
                DownState = baseline.DownState;
            }

            Present = All;
        }
    }
}
