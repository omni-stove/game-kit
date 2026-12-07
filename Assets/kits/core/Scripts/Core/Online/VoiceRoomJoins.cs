using System;

namespace GameKit.Core
{
    // 同じロビーへ入り直すと、古い入室の返事と今の入室の返事が同じ部屋のものになるので、ハンドルやロビー ID でなく入室ごとの番号で見分ける。
    public sealed class VoiceRoomJoins
    {
        private int _lastTicket;
        private int _pendingTicket;
        private string _claimedLobbyId;
        private bool _staleJoined;

        public bool Joining => _pendingTicket != 0;

        public int Begin(string lobbyId)
        {
            if (string.IsNullOrEmpty(lobbyId))
            {
                throw new ArgumentException("a lobby id is required", nameof(lobbyId));
            }

            if (_claimedLobbyId != null)
            {
                throw new InvalidOperationException("already joining or in the voice room of lobby " + _claimedLobbyId);
            }

            _pendingTicket = ++_lastTicket;
            _claimedLobbyId = lobbyId;
            return _pendingTicket;
        }

        public VoiceRoomReply Finish(int ticket, string lobbyId, bool joined)
        {
            if (ticket != 0 && ticket == _pendingTicket)
            {
                _pendingTicket = 0;
                var staleJoined = _staleJoined;
                _staleJoined = false;
                if (!joined)
                {
                    _claimedLobbyId = null;
                    return staleJoined ? VoiceRoomReply.CurrentFailedLeave : VoiceRoomReply.Current;
                }

                return VoiceRoomReply.Current;
            }

            if (!joined)
            {
                return VoiceRoomReply.Ignore;
            }

            // 同じロビーへ入り直している間に出ると、今の入室が入った部屋から出てしまう
            if (string.Equals(_claimedLobbyId, lobbyId, StringComparison.Ordinal))
            {
                if (_pendingTicket != 0)
                {
                    _staleJoined = true;
                }

                return VoiceRoomReply.Ignore;
            }

            return VoiceRoomReply.Leave;
        }

        // Release で忘れると、無視した古い成功で入った部屋から誰も出なくなるため、ロビー ID を返す
        public string Release()
        {
            var leave = _staleJoined ? _claimedLobbyId : null;
            _staleJoined = false;
            _pendingTicket = 0;
            _claimedLobbyId = null;
            return leave;
        }
    }
}
