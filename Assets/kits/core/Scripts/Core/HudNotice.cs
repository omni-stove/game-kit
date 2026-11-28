using System;

namespace GameKit.Core
{
    // 文で持たず種類のキーで持つのは、Core から文言を出さず、何をどう言うかを UI に任せるため。
    public readonly struct HudNotice : IEquatable<HudNotice>
    {
        // default では null になるので、読むときに None へ寄せる。
        private readonly string _kind;

        // default では null になるので、読むときに空文字へ寄せる。
        private readonly string _kindId;

        public string Kind => _kind ?? HudNoticeKinds.None;

        public int Seconds { get; }

        public int RevivePercent { get; }

        public string KindId => _kindId ?? string.Empty;

        private HudNotice(string kind, int seconds, int revivePercent, string kindId = null)
        {
            _kind = kind;
            Seconds = seconds;
            RevivePercent = revivePercent;
            _kindId = kindId;
        }

        public static HudNotice None => default;

        public bool IsNone => string.Equals(Kind, HudNoticeKinds.None, StringComparison.Ordinal);

        public static HudNotice CheckpointSaved => new HudNotice(HudNoticeKinds.CheckpointSaved, 0, 0);

        public static HudNotice NoRespawnUntilNextMatch => new HudNotice(HudNoticeKinds.NoRespawnUntilNextMatch, 0, 0);

        public static HudNotice CheckpointRestart(int seconds)
        {
            return WithSeconds(HudNoticeKinds.CheckpointRestart, seconds);
        }

        public static HudNotice NextMatch(int seconds)
        {
            return WithSeconds(HudNoticeKinds.NextMatch, seconds);
        }

        public static HudNotice IdleWarning(int seconds)
        {
            return WithSeconds(HudNoticeKinds.IdleWarning, seconds);
        }

        public static HudNotice Respawn(int seconds)
        {
            return WithSeconds(HudNoticeKinds.Respawn, seconds);
        }

        public static HudNotice SpawnProtected(int seconds)
        {
            return WithSeconds(HudNoticeKinds.SpawnProtected, seconds);
        }

        public static HudNotice StatusEffect(string kindId, int seconds)
        {
            if (string.IsNullOrEmpty(kindId))
            {
                throw new ArgumentException("kind id must not be empty", nameof(kindId));
            }

            CheckSeconds(seconds);
            return new HudNotice(HudNoticeKinds.StatusEffect, seconds, 0, kindId);
        }

        public static HudNotice Downed(int seconds, int revivePercent)
        {
            CheckSeconds(seconds);
            if (revivePercent < 0 || revivePercent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(revivePercent), revivePercent, "revivePercent must be between 0 and 100");
            }

            return new HudNotice(HudNoticeKinds.Downed, seconds, revivePercent);
        }

        // ゲームが足す種類の通知。core の種類のキーを断るのは、Downed の蘇生や StatusEffect の Id のように
        // 種類ごとに要る値を欠いた通知を作らせず、同じ通知の作り方を一つにするため。
        public static HudNotice Of(string kind, int seconds = 0)
        {
            if (string.IsNullOrWhiteSpace(kind))
            {
                throw new ArgumentException("kind must not be empty", nameof(kind));
            }

            if (HudNoticeKinds.IsKnown(kind))
            {
                throw new ArgumentException("kind " + kind + " is a core notice kind; use its own HudNotice factory", nameof(kind));
            }

            return WithSeconds(kind, seconds);
        }

        public static HudNotice ForRespawn(RespawnMode mode, int seconds)
        {
            switch (mode)
            {
                case RespawnMode.Individual:
                case RespawnMode.Wave:
                    return Respawn(seconds);
                case RespawnMode.None:
                    return NoRespawnUntilNextMatch;
                default:
                    throw new ArgumentOutOfRangeException(nameof(mode), mode, "mode is not a defined RespawnMode");
            }
        }

        public bool Equals(HudNotice other)
        {
            return string.Equals(Kind, other.Kind, StringComparison.Ordinal) && Seconds == other.Seconds && RevivePercent == other.RevivePercent
                && string.Equals(KindId, other.KindId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is HudNotice other && Equals(other);
        }

        public static bool operator ==(HudNotice left, HudNotice right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(HudNotice left, HudNotice right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(StringComparer.Ordinal.GetHashCode(Kind), Seconds, RevivePercent, StringComparer.Ordinal.GetHashCode(KindId));
        }

        public override string ToString()
        {
            return Kind + (KindId.Length > 0 ? " " + KindId : string.Empty) + (Seconds != 0 ? " " + Seconds + "s" : string.Empty) + (RevivePercent != 0 ? " " + RevivePercent + "%" : string.Empty);
        }

        private static HudNotice WithSeconds(string kind, int seconds)
        {
            CheckSeconds(seconds);
            return new HudNotice(kind, seconds, 0);
        }

        private static void CheckSeconds(int seconds)
        {
            if (seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "seconds must not be negative");
            }
        }
    }
}
