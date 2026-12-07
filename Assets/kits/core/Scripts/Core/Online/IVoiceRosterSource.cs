namespace GameKit.Core
{
    // 通信の形はゲームごとに違うので、名簿を運ぶメッセージがこの口を実装して VoiceRoster.Apply に渡す。
    public interface IVoiceRosterSource
    {
        int Count { get; }

        int PlayerId(int index);

        string ProductUserId(int index);

        // 通信路が確かめた Id か。確かめていない Id は誰でも名乗れるので、試合をまたいで覚える相手にしない (ClientBlocks)。
        bool Verified(int index);
    }
}
