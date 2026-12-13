namespace GameKit.Runtime
{
    // 出す物が無かったときに null を返すと、呼び手が毎回 null を確かめなければならないので、初めから終わっているハンドルを返す。
    public sealed class FinishedEffectHandle : IEffectHandle
    {
        public static readonly FinishedEffectHandle Instance = new FinishedEffectHandle();

        private FinishedEffectHandle()
        {
        }

        public bool IsFinished => true;

        public void Stop(bool immediate)
        {
        }
    }
}
