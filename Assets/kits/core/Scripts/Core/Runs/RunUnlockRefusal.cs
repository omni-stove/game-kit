namespace GameKit.Core
{
    public enum RunUnlockRefusal
    {
        None,

        // 設定に無い解放。
        UnknownUnlock,

        AlreadyUnlocked,

        // 前提の解放をまだ開けていない。
        MissingPrerequisite,

        NotEnoughPoints,
    }
}
