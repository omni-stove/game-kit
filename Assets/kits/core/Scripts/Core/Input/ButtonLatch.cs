namespace GameKit.Core
{
    // 入力を何回か受けてから 1 回で使うとき、間で押して離したボタンを落とさないよう、使うまでに押されたボタンのビットを足しておく。
    // ボタンをビットで受けるのは、ゲームごとに違うボタンの組を同じ部品で預かるため。
    public sealed class ButtonLatch
    {
        private int _pressed;

        public int Latest { get; private set; }

        public void Add(int buttons)
        {
            Latest = buttons;
            _pressed |= buttons;
        }

        // 押している間を見るボタン向け。次の Add まで同じボタンを返し続けるのは、間に届かなかった刻みでも押し続けを途切れさせないため。
        public int Take()
        {
            var buttons = _pressed | Latest;
            _pressed = 0;
            return buttons;
        }

        // 押した瞬間を見るボタン向け。1 回の刻みで使った押下を返さないのは、同じフレームに刻みが何度か進んでも技が 2 度出ないようにするため。
        public int TakePresses()
        {
            var buttons = _pressed;
            _pressed = 0;
            return buttons;
        }

        public void Clear()
        {
            Latest = 0;
            _pressed = 0;
        }
    }
}
