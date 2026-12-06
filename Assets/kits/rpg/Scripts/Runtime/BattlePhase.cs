namespace Rpg.Runtime
{
    public enum BattlePhase
    {
        // 戦闘をしていない
        Idle,

        // 仲間の指示 (たたかう・スキル・道具・防御・逃げる) を選んでいる
        Command,

        // 使うスキルか道具を選んでいる
        Use,

        // 相手を選んでいる
        Target,

        // 1 ラウンドの出来事を順に見せている
        Playing,

        // 決着がつき、閉じるのを待っている
        Result,
    }
}
