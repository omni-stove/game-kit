namespace GameKit.Samples.Arena.Runtime
{
    public enum ArenaPhase
    {
        // 組み替え画面を出し、決めるのを待っている。
        Loadout,

        // 勝ち抜き戦の次の相手と試合をしている。
        Match,

        // 決着がつき、組み替えへ戻るのを待っている。
        Result,

        // 対戦の部屋を立てて相手を待っているか、部屋に入ろうとしている。
        Connecting,
    }
}
