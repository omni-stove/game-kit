using GameKit.Samples.Arena.Core;

namespace GameKit.Samples.Arena.Runtime
{
    // 手元の機体のほか (相手と味方) を動かす差し込み口。思考・ネットの向こうの入力・リプレイを、手元の入力と同じ InputFrame で渡させる。
    // ブートストラップと同じ GameObject にこれを持つコンポーネントを置くか、Bootstrap.Opponent に入れる。
    public interface IOpponentDriver
    {
        // Game.Step の前に毎フレーム、手元の機体のほかの機体ごとに 1 度ずつ呼ぶ。robotId は動かす機体。
        InputFrame Drive(Game game, int robotId, float deltaSeconds);
    }
}
