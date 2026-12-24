using System;
using System.Buffers.Binary;

namespace GameKit.Core
{
    // 小数を丸めて書くと再生の進行が記録とずれるので、ビットのまま書く。端末のバイト順に左右されないようリトルエンディアンにそろえる。
    public static class InputReplayBytes
    {
        public static void WriteSingle(Span<byte> destination, float value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(destination, BitConverter.SingleToInt32Bits(value));
        }

        public static float ReadSingle(ReadOnlySpan<byte> source)
        {
            return BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(source));
        }

        public static void WriteDouble(Span<byte> destination, double value)
        {
            BinaryPrimitives.WriteInt64LittleEndian(destination, BitConverter.DoubleToInt64Bits(value));
        }

        public static double ReadDouble(ReadOnlySpan<byte> source)
        {
            return BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(source));
        }

        public static void WriteInt32(Span<byte> destination, int value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(destination, value);
        }

        public static int ReadInt32(ReadOnlySpan<byte> source)
        {
            return BinaryPrimitives.ReadInt32LittleEndian(source);
        }
    }
}
