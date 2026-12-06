namespace Rts.Core
{
    // 経済のログの行だけを組み立てる。画面に出す文はキットに持たせず、ゲームがイベントと状態から作る。
    public static class EconomyLog
    {
        public static string DefaultsUnfit(string message)
        {
            return Log.Tag + " the built-in economy does not fit the content (" + message + "); nothing can be gathered, built or produced";
        }
    }
}
