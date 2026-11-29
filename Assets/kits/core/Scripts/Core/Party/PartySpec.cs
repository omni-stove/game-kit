using System;
using System.Globalization;

namespace GameKit.Core
{
    // パーティの人数・問い合わせの間隔・ロビーのバケツの接頭辞はゲームごとに替える値なので、PartyLobby の定数にせずデータ (Tuning/party) から読む。
    public sealed class PartySpec
    {
        public const int DefaultMaxMembers = PartyLobby.DefaultMaxMembers;

        public const float DefaultPollIntervalSeconds = PartyLobby.DefaultPollIntervalSeconds;

        // キットに依らない既定値。キットは自分の値を自分のデータで与える (シューターキットは "shooter-party:")。
        public const string DefaultBucketPrefix = "party:";

        public static PartySpec Default { get; } = new PartySpec();

        // 引数名は JSON の項目名と同じにして、例外の ParamName をそのまま項目名として返せるようにする (PartyJson が返す)。
        public PartySpec(
            int maxMembers = DefaultMaxMembers,
            float pollIntervalSeconds = DefaultPollIntervalSeconds,
            string bucketPrefix = DefaultBucketPrefix)
        {
            if (!PartyLobby.IsValidMaxMembers(maxMembers))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxMembers),
                    maxMembers,
                    nameof(maxMembers) + " must be from " + PartyLobby.MinMaxMembers.ToString(CultureInfo.InvariantCulture)
                    + " to " + PartyLobby.MaxMaxMembers.ToString(CultureInfo.InvariantCulture));
            }

            // サーバーのロビーと同じ書き方の検索の鍵にするので、接頭辞の決まりもそちらとそろえる。
            if (!ServerLobbySpec.IsBucketPrefix(bucketPrefix))
            {
                throw new ArgumentException(nameof(bucketPrefix) + " must be " + ServerLobbySpec.BucketPrefixRule, nameof(bucketPrefix));
            }

            MaxMembers = maxMembers;
            PollIntervalSeconds = SpecGuard.PositiveFinite(pollIntervalSeconds, nameof(pollIntervalSeconds));
            BucketPrefix = bucketPrefix;
        }

        public int MaxMembers { get; }

        public float PollIntervalSeconds { get; }

        public string BucketPrefix { get; }

        public override string ToString()
        {
            return string.Format(
                CultureInfo.InvariantCulture, "max={0} poll={1}s prefix={2}", MaxMembers, PollIntervalSeconds, BucketPrefix);
        }
    }
}
