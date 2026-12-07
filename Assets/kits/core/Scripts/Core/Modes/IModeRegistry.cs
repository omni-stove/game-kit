using System;

namespace GameKit.Core
{
    // 場面を差し込む側には切り替えを渡さない。切り替えの前後でゲームの状態をそろえる役はゲームの進行が持つので、差し込む側が勝手に切り替えると状態が半端になる。
    public interface IModeRegistry<TKind, TContext>
        where TKind : struct, Enum
    {
        event Action<TKind, TKind> Changed;

        TKind Current { get; }

        IMode<TKind, TContext> Find(TKind kind);

        void Register(IMode<TKind, TContext> mode);

        bool Unregister(TKind kind);
    }
}
