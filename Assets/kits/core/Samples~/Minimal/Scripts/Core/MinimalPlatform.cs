using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // プラットフォームの口はインターフェースで受け、サンプルはオフラインの実装をつなぐ。Steam などに替えるときもここから先は変えずに済む。
    public sealed class MinimalPlatform
    {
        // ownership.json の owned に書けば持っていることになる、サンプルの DLC の Id。
        public const string SupporterProductId = "minimal.supporter";

        public const string BrokenValue = "broken";
        public const string GoalValue = "goal";

        // プラットフォームへは文でなくキーを渡すので、キーは状態を作るここに置き、HUD の文の表 (MinimalTextKeys) もこれを読む。
        public const string PresencePlayingKey = "minimal.presence.playing";
        public const string PresenceEndedKey = "minimal.presence.ended";

        public MinimalPlatform(IPlatformOwnership ownership, IPlatformPresence presence, IPlatformInvites invites)
        {
            Ownership = ownership ?? throw new ArgumentNullException(nameof(ownership));
            Presence = presence ?? throw new ArgumentNullException(nameof(presence));
            Invites = invites ?? throw new ArgumentNullException(nameof(invites));
        }

        public IPlatformOwnership Ownership { get; }

        public IPlatformPresence Presence { get; }

        public IPlatformInvites Invites { get; }

        // 答えが返るまでは null。
        public bool? OwnsSupporter { get; private set; }

        public string OwnershipProblem { get; private set; }

        public static MinimalPlatform Offline(PlatformOwnershipSpec ownership)
        {
            return new MinimalPlatform(new OfflinePlatformOwnership(ownership), new OfflinePlatformPresence(), new OfflinePlatformInvites());
        }

        // 確かめられなかったときは持っていないと読む。持っていない人に DLC の中身を出さないため。
        public void CheckOwnership()
        {
            Ownership.Check(SupporterProductId, (owned, error) =>
            {
                OwnershipProblem = error;
                OwnsSupporter = error == null && owned;
            });
        }

        public static PlatformPresence PresenceOf(GameModeState state, int broken, int goal)
        {
            if (state != GameModeState.Playing)
            {
                return new PlatformPresence(PresenceEndedKey);
            }

            return new PlatformPresence(
                PresencePlayingKey,
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    [BrokenValue] = broken.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    [GoalValue] = goal.ToString(System.Globalization.CultureInfo.InvariantCulture),
                });
        }

        public void Show(MinimalGame game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            Presence.Set(PresenceOf(game.State, game.BrokenCount, game.Spec.TargetsToWin));
        }

        // 値の並びを文の {0} {1} にそろえる。値の無い状態は文をそのまま出す。
        public static string Describe(PlatformPresence presence, StringTable table)
        {
            if (presence == null)
            {
                throw new ArgumentNullException(nameof(presence));
            }

            if (table == null)
            {
                throw new ArgumentNullException(nameof(table));
            }

            if (presence.IsNone)
            {
                return string.Empty;
            }

            return presence.Values.Count == 0
                ? table.Get(presence.StatusKey)
                : table.Format(presence.StatusKey, presence.ValueOf(BrokenValue) ?? string.Empty, presence.ValueOf(GoalValue) ?? string.Empty);
        }
    }
}
