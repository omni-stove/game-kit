using System;

namespace GameKit.Core
{
    public sealed class PlatformInvite : IEquatable<PlatformInvite>
    {
        public PlatformInvite(string id, string fromUserId, string sessionId)
        {
            Id = SpecLists.Id(id, nameof(id));
            FromUserId = SpecLists.Id(fromUserId, nameof(fromUserId));

            // 参加先の無い招待は受けても入る先が無いので、受け取りで止める。
            SessionId = SpecLists.Id(sessionId, nameof(sessionId));
        }

        public string Id { get; }

        public string FromUserId { get; }

        public string SessionId { get; }

        public bool Equals(PlatformInvite other)
        {
            return other != null
                && string.Equals(Id, other.Id, StringComparison.Ordinal)
                && string.Equals(FromUserId, other.FromUserId, StringComparison.Ordinal)
                && string.Equals(SessionId, other.SessionId, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is PlatformInvite other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Id, FromUserId, SessionId);
        }

        public override string ToString()
        {
            return "invite=" + Id + " from=" + FromUserId + " session=" + SessionId;
        }
    }
}
