namespace GameKit.Core
{
    public enum StoryRefusal
    {
        None,

        NotStarted,

        Finished,

        // 今の命令がその操作を待っていない。選択肢の最中の Advance を断り、連打で選択肢を飛ばさないようにする。
        WrongState,

        UnknownChoice,
    }
}
