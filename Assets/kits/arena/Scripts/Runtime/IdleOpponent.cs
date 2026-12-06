using Arena.Core;

namespace Arena.Runtime
{
    // 何も押さない相手。差し込み口が空のときに使い、撃たれるだけの的として立たせる。
    public sealed class IdleOpponent : IOpponentDriver
    {
        public static IdleOpponent Instance { get; } = new IdleOpponent();

        public InputFrame Drive(Game game, int robotId, float deltaSeconds) => InputFrame.None;
    }
}
