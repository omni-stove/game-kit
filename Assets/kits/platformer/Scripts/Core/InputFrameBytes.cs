using System;
using GameKit.Core;

namespace Platformer.Core
{
    // 左右の小数はビットのまま書く。丸めると、スティックを少しだけ倒した走りが再生で記録とずれるため。
    public static class InputFrameBytes
    {
        public const int Size = 5;

        // 押し始めのビットは InputFrame.Presses と同じ値にそろえ、押し続けのジャンプだけを足す。
        public const int JumpHeldBit = 8;

        private const int _horizontalOffset = 0;
        private const int _buttonsOffset = 4;

        public static void Write(InputFrame input, Span<byte> bytes)
        {
            if (bytes.Length < Size)
            {
                throw new ArgumentException("an input frame needs " + Size + " bytes", nameof(bytes));
            }

            InputReplayBytes.WriteSingle(bytes.Slice(_horizontalOffset), input.Horizontal);
            bytes[_buttonsOffset] = (byte)(input.Presses | (input.JumpHeld ? JumpHeldBit : 0));
        }

        public static InputFrame Read(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length < Size)
            {
                throw new ArgumentException("an input frame needs " + Size + " bytes", nameof(bytes));
            }

            var buttons = bytes[_buttonsOffset];
            return new InputFrame(
                InputReplayBytes.ReadSingle(bytes.Slice(_horizontalOffset)),
                (buttons & InputFrame.JumpPress) != 0,
                (buttons & JumpHeldBit) != 0,
                (buttons & InputFrame.DashPress) != 0,
                (buttons & InputFrame.AttackPress) != 0);
        }

        public static byte[] ToBytes(InputFrame input)
        {
            var bytes = new byte[Size];
            Write(input, bytes);
            return bytes;
        }
    }
}
