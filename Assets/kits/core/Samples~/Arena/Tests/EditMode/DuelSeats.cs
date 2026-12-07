using GameKit.Samples.Arena.Core;
using GameKit.Core;

namespace GameKit.Samples.Arena.Tests
{
    // 1 対 1 の試合を書くテストの短い書き方。Game は N 機の一覧で持つので、1 機目 (Alpha) と 2 機目 (Bravo) をここで名付ける。
    // GameKit.Samples.Arena.Core.Tests の同じ名前の型は別のアセンブリにあり参照できないので、ここにも置く。
    public static class DuelSeats
    {
        public const int FirstId = 0;
        public const int SecondId = 1;

        public static Robot First(this Game game) => game.RobotOf(FirstId);

        public static Robot Second(this Game game) => game.RobotOf(SecondId);

        public static void Step(this Game game, InputFrame first, InputFrame second, float deltaSeconds)
        {
            game.Step(new[] { first, second }, deltaSeconds);
        }

        public static Side SideOf(int robotId) => robotId == FirstId ? Side.Alpha : Side.Bravo;
    }
}
