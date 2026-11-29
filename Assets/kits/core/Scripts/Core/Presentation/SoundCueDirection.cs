namespace GameKit.Core
{
    // 種類と違い向きはゲームによって増えない画面の 8 方位なので、Id でなく enum で持つ。
    public enum SoundCueDirection
    {
        None,

        Front,
        FrontRight,
        Right,
        BackRight,
        Back,
        BackLeft,
        Left,
        FrontLeft,
    }
}
