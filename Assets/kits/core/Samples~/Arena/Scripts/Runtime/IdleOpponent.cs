using GameKit.Samples.Arena.Core;

namespace GameKit.Samples.Arena.Runtime
{
    // 何も押さない相手。Bootstrap.Opponent に入れると、撃たれるだけの的として立たせられる。
    public sealed class IdleOpponent : IOpponentDriver
    {
        public static IdleOpponent Instance { get; } = new IdleOpponent();

        public InputFrame Drive(Game game, int robotId, float deltaSeconds) => InputFrame.None;
    }
}
