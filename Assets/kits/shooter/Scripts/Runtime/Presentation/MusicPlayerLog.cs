using GameKit.Runtime;

namespace Shooter.Runtime
{
    // 曲の切り替えと読み込みの行は GameKit.Runtime の MusicPlaybackLog が出す。ここはシューターが場面を決める側の行だけを持つ。
    public static class MusicPlayerLog
    {
        public const string Tag = MusicPlaybackLog.Tag;

        public static string MenuChanged(bool inMenu)
        {
            return Tag + (inMenu ? " entered the main menu scene" : " left the main menu scene");
        }
    }
}
