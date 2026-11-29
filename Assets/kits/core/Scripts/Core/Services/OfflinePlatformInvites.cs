using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class OfflinePlatformInvites : IPlatformInvites
    {
        public const string NoPlatformReason = "no-platform";

        private readonly List<PlatformInvite> _pending = new List<PlatformInvite>();

        public event Action<PlatformInvite> Received;

        public IReadOnlyList<PlatformInvite> Pending => _pending;

        // 届け先のフレンドがいないので、送りは必ず理由付きで返す。黙って成功にすると相手が来るのを待ち続けてしまう。
        public void Send(string friendUserId, string sessionId, Action<string> done)
        {
            if (done == null)
            {
                throw new ArgumentNullException(nameof(done));
            }

            SpecLists.Id(friendUserId, nameof(friendUserId));
            SpecLists.Id(sessionId, nameof(sessionId));
            done(NoPlatformReason);
        }

        // プラットフォームの代わりに招待を届ける口。同じ Id の招待が二度届いても 1 つとして持ち、知らせも 1 度にする。
        public bool Receive(PlatformInvite invite)
        {
            if (invite == null)
            {
                throw new ArgumentNullException(nameof(invite));
            }

            if (IndexOf(invite.Id) >= 0)
            {
                return false;
            }

            _pending.Add(invite);
            Received?.Invoke(invite);
            return true;
        }

        public PlatformInvite Accept(string inviteId)
        {
            var index = IndexOf(inviteId);
            if (index < 0)
            {
                return null;
            }

            var invite = _pending[index];
            _pending.RemoveAt(index);
            return invite;
        }

        public bool Decline(string inviteId)
        {
            return Accept(inviteId) != null;
        }

        private int IndexOf(string inviteId)
        {
            if (inviteId == null)
            {
                return -1;
            }

            for (var i = 0; i < _pending.Count; i++)
            {
                if (string.Equals(_pending[i].Id, inviteId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
