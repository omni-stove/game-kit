using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public interface IPlatformInvites
    {
        event Action<PlatformInvite> Received;

        // 受け取って、まだ受けても断ってもいない招待。受け取った順に並ぶ。
        IReadOnlyList<PlatformInvite> Pending { get; }

        // 呼び戻しは呼んだその場でも後のフレームでも返してよい。送れたら null、送れなければ理由を入れる。
        void Send(string friendUserId, string sessionId, Action<string> done);

        // 受けた招待を Pending から外して返す。Pending に無い Id なら null。
        PlatformInvite Accept(string inviteId);

        bool Decline(string inviteId);
    }
}
