using System;
using System.Globalization;
using System.Numerics;
using GameKit.Core;

namespace Shmup.Core
{
    // 1 刻みの入力を core の InputReplay に入れるバイト列にする。向きは左右・上下の小数をビットのまま、ボタンは 1 バイトのビットにする。
    public static class InputFrameBytes
    {
        public const int Size = 9;

        public const byte FocusBit = 1;
        public const byte ShotBit = 2;
        public const byte BombBit = 4;

        private const int _xAt = 0;
        private const int _yAt = 4;
        private const int _buttonsAt = 8;

        public static void Write(InputFrame input, Span<byte> bytes)
        {
            Check(bytes.Length, nameof(bytes));
            InputReplayBytes.WriteSingle(bytes.Slice(_xAt), input.Move.X);
            InputReplayBytes.WriteSingle(bytes.Slice(_yAt), input.Move.Y);
            var buttons = 0;
            if (input.Focus)
            {
                buttons |= FocusBit;
            }

            if (input.Shot)
            {
                buttons |= ShotBit;
            }

            if (input.Bomb)
            {
                buttons |= BombBit;
            }

            bytes[_buttonsAt] = (byte)buttons;
        }

        public static InputFrame Read(ReadOnlySpan<byte> bytes)
        {
            Check(bytes.Length, nameof(bytes));
            var move = new Vector2(InputReplayBytes.ReadSingle(bytes.Slice(_xAt)), InputReplayBytes.ReadSingle(bytes.Slice(_yAt)));
            var buttons = bytes[_buttonsAt];
            return InputFrame.Recorded(move, (buttons & FocusBit) != 0, (buttons & ShotBit) != 0, (buttons & BombBit) != 0);
        }

        private static void Check(int length, string paramName)
        {
            if (length < Size)
            {
                throw new ArgumentException(
                    "an input frame takes " + Size.ToString(CultureInfo.InvariantCulture) + " bytes but " + length.ToString(CultureInfo.InvariantCulture) + " were given",
                    paramName);
            }
        }
    }
}
