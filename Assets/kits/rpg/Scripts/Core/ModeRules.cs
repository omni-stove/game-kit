namespace Rpg.Core
{
    public static class ModeRules
    {
        // 戦闘からメニューを開かせないのは、戦闘の中の指示は戦闘のモードが受け持ち、戦闘の途中で装備や所持品を変えられないようにするため。
        public static bool CanSwitch(ModeKind from, ModeKind to)
        {
            return from == ModeKind.Field ? to != ModeKind.Field : to == ModeKind.Field;
        }
    }
}
