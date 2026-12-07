using System.Numerics;
using GameKit.Net;

namespace GameKit.Samples.Arena.Core.Net
{
    // スナップショットの弾 1 発分。毎 tick 変わる位置と向きを、撃った機体・当たりの大きさ・弾けたかと分けて送る。
    public struct ShotRow : ISnapshotEntity<ShotRow>
    {
        public const int PoseBit = 1;
        public const int LookBit = 2;
        public const int All = PoseBit | LookBit;

        public int Id { get; set; }

        public Vector3 Position { get; set; }

        public Vector3 Direction { get; set; }

        public int OwnerId { get; set; }

        public float Radius { get; set; }

        public bool IsBurst { get; set; }

        public int Present { get; set; }

        public int EntityId => Id;

        public int PresentBits => Present;

        public int AllBits => All;

        public int OptionalBits => 0;

        public int ChangedBits(in ShotRow baseline)
        {
            var bits = 0;
            if (!Same.Bits(Position, baseline.Position) || !Same.Bits(Direction, baseline.Direction))
            {
                bits |= PoseBit;
            }

            if (OwnerId != baseline.OwnerId || !Same.Bits(Radius, baseline.Radius) || IsBurst != baseline.IsBurst)
            {
                bits |= LookBit;
            }

            return bits;
        }

        public void WriteBits(MessageWriter writer, int bits)
        {
            if ((bits & PoseBit) != 0)
            {
                writer.WriteVector3(Position);
                writer.WriteVector3(Direction);
            }

            if ((bits & LookBit) != 0)
            {
                writer.WriteByte((byte)OwnerId);
                writer.WriteSingle(Radius);
                writer.WriteBool(IsBurst);
            }
        }

        public void ReadBits(MessageReader reader, int id, int bits)
        {
            Id = id;
            Present = bits;
            if ((bits & PoseBit) != 0)
            {
                Position = reader.ReadFiniteVector3("shot position");
                Direction = reader.ReadFiniteVector3("shot direction");
            }

            if ((bits & LookBit) != 0)
            {
                OwnerId = reader.ReadByteBelow(ArenaSnapshot.MaxRobots, "shot owner");
                Radius = reader.ReadFiniteSingleBetween(0f, float.MaxValue, "shot radius");
                IsBurst = reader.ReadBool();
            }
        }

        public void FillFrom(in ShotRow baseline)
        {
            if ((Present & PoseBit) == 0)
            {
                Position = baseline.Position;
                Direction = baseline.Direction;
            }

            if ((Present & LookBit) == 0)
            {
                OwnerId = baseline.OwnerId;
                Radius = baseline.Radius;
                IsBurst = baseline.IsBurst;
            }

            Present = All;
        }
    }
}
