namespace Rpg.Core
{
    // パーティ・敵の群れと書かず使う側から見た向きで持つのは、同じスキルを仲間と敵のどちらにも使わせるため。
    public enum BattleTarget
    {
        OneFoe,
        AllFoes,
        OneAlly,
        AllAllies,
        Self,
    }
}
