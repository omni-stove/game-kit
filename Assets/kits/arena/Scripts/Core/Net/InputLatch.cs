namespace Arena.Core.Net
{
    // 入力を何回か受けてから 1 回で使うとき、間で押して離したボタンを落とさないよう、使うまでに押されたボタンを足しておく。
    // 入った側は送るまでのフレームの入力を、部屋を立てた側は次の Step までに届いた入力を、これでまとめる。
    public sealed class InputLatch
    {
        private InputFrame _latest;
        private int _pressed;

        public void Add(InputFrame input)
        {
            _latest = input;
            _pressed |= InputBits.Of(input);
        }

        // 移動は最後の値を、ボタンは前に Take してから押されたものと今押しているものを返す。
        public InputFrame Take()
        {
            var merged = InputBits.Frame(_latest.Move, _pressed | InputBits.Of(_latest));
            _pressed = 0;
            return merged;
        }

        public void Clear()
        {
            _latest = InputFrame.None;
            _pressed = 0;
        }
    }
}
