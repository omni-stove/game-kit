using System;

namespace GameKit.Net.Tests
{
    // ゲームの表の代わり。位置・名前の 2 つの部分と、既定値のあいだは全部を送るときにも省ける部分 (Extra) を持つ。
    internal struct TestRow : ISnapshotEntity<TestRow>
    {
        public const int PositionBit = 1;
        public const int NameBit = 2;
        public const int ExtraBit = 4;
        public const int All = PositionBit | NameBit | ExtraBit;

        public int Id;
        public float X;
        public string Name;
        public int Extra;
        public int Present;

        public int EntityId => Id;

        public int PresentBits => Present;

        public int AllBits => All;

        public int OptionalBits => ExtraBit;

        public int ChangedBits(in TestRow baseline)
        {
            var bits = 0;
            if (!Same.Bits(X, baseline.X))
            {
                bits |= PositionBit;
            }

            if (!string.Equals(Name ?? "", baseline.Name ?? "", StringComparison.Ordinal))
            {
                bits |= NameBit;
            }

            if (Extra != baseline.Extra)
            {
                bits |= ExtraBit;
            }

            return bits;
        }

        public void WriteBits(MessageWriter writer, int bits)
        {
            if ((bits & PositionBit) != 0)
            {
                writer.WriteSingle(X);
            }

            if ((bits & NameBit) != 0)
            {
                writer.WriteString(Name);
            }

            if ((bits & ExtraBit) != 0)
            {
                writer.WriteInt32(Extra);
            }
        }

        public void ReadBits(MessageReader reader, int id, int bits)
        {
            Id = id;
            Present = bits;
            if ((bits & PositionBit) != 0)
            {
                X = reader.ReadFiniteSingle("test row x");
            }

            if ((bits & NameBit) != 0)
            {
                Name = reader.ReadString();
            }

            if ((bits & ExtraBit) != 0)
            {
                Extra = reader.ReadInt32();
            }
        }

        public void FillFrom(in TestRow baseline)
        {
            if ((Present & PositionBit) == 0)
            {
                X = baseline.X;
            }

            if ((Present & NameBit) == 0)
            {
                Name = baseline.Name;
            }

            if ((Present & ExtraBit) == 0)
            {
                Extra = baseline.Extra;
            }

            Present = All;
        }
    }
}
