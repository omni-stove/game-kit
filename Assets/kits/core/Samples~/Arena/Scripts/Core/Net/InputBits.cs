using System.Numerics;

namespace GameKit.Samples.Arena.Core.Net
{
    // InputFrame のボタンを 1 つの数に詰める。下の 2 ビットが跳ぶ・ダッシュで、その上に撃つボタンを撃つ枠の並びの番号の順に置く。
    public static class InputBits
    {
        public const int Jump = 1;
        public const int Dash = 2;

        public const int FireShift = 2;

        // 読むときに断る境目。これ以上のビットは使っていない。
        public const int Limit = 1 << (FireShift + InputFrame.MaxFireSlots);

        public static int Of(InputFrame input)
        {
            var bits = input.Fire << FireShift;
            bits |= input.Jump ? Jump : 0;
            bits |= input.Dash ? Dash : 0;
            return bits;
        }

        public static InputFrame Frame(Vector2 move, int bits)
        {
            return new InputFrame(move, (bits & Jump) != 0, (bits & Dash) != 0, bits >> FireShift);
        }
    }
}
