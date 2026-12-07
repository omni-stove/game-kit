using System;

namespace GameKit.Core
{
    // 場面の中身はゲームの部品が持つ。切り替える側は入る・出る・進めるを知らせるだけで、中で何をするかは知らない。
    public interface IMode<TKind, in TContext>
        where TKind : struct, Enum
    {
        TKind Kind { get; }

        void Enter(TContext context);

        void Leave(TContext context);

        void Tick(TContext context, float deltaSeconds);
    }
}
