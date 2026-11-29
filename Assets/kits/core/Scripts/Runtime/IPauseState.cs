namespace GameKit.Runtime
{
    // 名前を GameKit.Core の PauseState.IsOpen にそろえるのは、メニューが持つ PauseState をそのまま映せるようにするため。
    public interface IPauseState
    {
        bool IsOpen { get; }
    }
}
