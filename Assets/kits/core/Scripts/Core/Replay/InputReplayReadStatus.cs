namespace GameKit.Core
{
    public enum InputReplayReadStatus
    {
        Found = 0,
        Missing = 1,
        Corrupt = 2,
        OtherKit = 3,
        OtherContent = 4,
        OtherStepRate = 5,
    }
}
