namespace Rts.Core
{
    // 負けの条件の 1 つ。刻みの終わりに、まだ負けていない陣営ごとに呼ぶ。
    public interface IDefeatCondition
    {
        bool IsDefeated(Game game, string factionId);
    }
}
