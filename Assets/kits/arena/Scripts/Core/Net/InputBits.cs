using System.Numerics;

namespace Arena.Core.Net
{
    // InputFrame のボタンを 1 バイトに詰める。
    public static class InputBits
    {
        public const byte Jump = 1;
        public const byte Dash = 2;
        public const byte Gun = 4;
        public const byte Bomb = 8;
        public const byte Pod = 16;

        // 読むときに断る境目。これ以上のビットは使っていない。
        public const int Limit = 32;

        public static byte Of(InputFrame input)
        {
            var bits = 0;
            bits |= input.Jump ? Jump : 0;
            bits |= input.Dash ? Dash : 0;
            bits |= input.FireGun ? Gun : 0;
            bits |= input.FireBomb ? Bomb : 0;
            bits |= input.FirePod ? Pod : 0;
            return (byte)bits;
        }

        public static InputFrame Frame(Vector2 move, int bits)
        {
            return new InputFrame(
                move,
                (bits & Jump) != 0,
                (bits & Dash) != 0,
                (bits & Gun) != 0,
                (bits & Bomb) != 0,
                (bits & Pod) != 0);
        }
    }
}
