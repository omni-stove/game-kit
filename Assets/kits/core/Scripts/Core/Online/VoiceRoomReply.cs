namespace GameKit.Core
{
    public enum VoiceRoomReply
    {
        Current,
        // 今の入室は失敗したが、古い入室が同じロビーの部屋に入っているので、出る必要がある
        CurrentFailedLeave,
        Ignore,
        Leave,
    }
}
