using Arena.Core;

namespace Arena.Runtime
{
    // 相手の機体を動かす差し込み口。思考・ネットの向こうの入力・リプレイを、手元の入力と同じ InputFrame で渡させる。
    // ブートストラップと同じ GameObject にこれを持つコンポーネントを置くか、Bootstrap.Opponent に入れる。
    public interface IOpponentDriver
    {
        // Game.Step の前に毎フレーム 1 度呼ぶ。robotId は動かす機体。
        InputFrame Drive(Game game, int robotId, float deltaSeconds);
    }
}
