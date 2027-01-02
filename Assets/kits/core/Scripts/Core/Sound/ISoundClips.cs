namespace GameKit.Core
{
    // SoundModel が音の長さから鳴り終わる時刻を決めるので、あるかどうかと長さを一度に引く。
    public interface ISoundClips
    {
        bool TryGetSeconds(string clipId, out float seconds);
    }
}
