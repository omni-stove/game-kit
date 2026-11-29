using GameKit.Core;

namespace Shooter.Core
{
    // データ (Tuning/party) が無いか壊れているときにシューターキットが使う値。
    // core の中立の既定値 (PartySpec.Default) に落とさないのは、それだと既存のクライアントとパーティのバケツ名が変わり、互いに見つからなくなるため。
    public static class ShooterParty
    {
        public const string BucketPrefix = PartyLobby.BucketPrefix;

        public static PartySpec Default { get; } = new PartySpec(PartySpec.DefaultMaxMembers, PartySpec.DefaultPollIntervalSeconds, BucketPrefix);

        // 書いていない項目もシューターキットの値で埋める。
        public static PartySpec Parse(string text, string sourceName)
        {
            return PartyJson.Parse(text, sourceName, Default);
        }
    }
}
