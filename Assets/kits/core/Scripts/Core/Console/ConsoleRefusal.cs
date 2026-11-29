namespace GameKit.Core
{
    public enum ConsoleRefusal
    {
        None,

        Disabled,

        Empty,

        TooLong,

        UnclosedQuote,

        UnknownCommand,

        // データで宣言していても、ゲームが実行する処理を登録していなければ動かせない。
        NotRegistered,

        // 対戦相手の手元でだけ値が変わると不正になるので、オンライン中はチートを断る。
        CheatsOffline,

        TooFewArguments,

        TooManyArguments,

        Failed,

        Threw,

        // 前のコマンドが断られたので、続くコマンドを動かさなかった。
        Skipped,
    }
}
