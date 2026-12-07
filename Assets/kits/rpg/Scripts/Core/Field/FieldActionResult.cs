namespace Rpg.Core
{
    public enum FieldActionResult
    {
        // 今のマップに地形が無い。
        NoMap,

        // 戦闘やメニューの途中。
        NotInField,

        // イベントが流れている。
        Busy,

        // 向きだけ変えて、壁・人・物に止められた。
        Blocked,

        Moved,

        // 踏んだか調べたかで、イベントを流し始めた。
        EventStarted,

        // 出口を踏んで、行き先の入口に移った。
        Transferred,

        // 敵に出会い、戦闘に切り替えた。
        Encounter,

        // 調べた先に何も無いか、話しかけた NPC にイベントが無い。
        NothingFound,

        ChestOpened,

        ChestAlreadyOpened,

        // 宝箱の中身が所持品に入りきらないので、開けずに残した。
        NoRoom,

        // 宝箱のお金を足すと所持金の上限を超えるので、開けずに残した。
        WalletFull,
    }
}
