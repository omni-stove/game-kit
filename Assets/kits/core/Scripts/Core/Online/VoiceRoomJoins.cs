using System;

namespace GameKit.Core
{
    // 同じロビーへ入り直すと、古い入室の返事と今の入室の返事が同じ部屋のものになるので、ハンドルやロビー ID でなく入室ごとの番号で見分ける。
    public sealed class VoiceRoomJoins
    {
        private int _lastTicket;
        private int _pendingTicket;
        private string _claimedLobbyId;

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
                if (!joined)
                {
                    _claimedLobbyId = null;
                }

                return VoiceRoomReply.Current;
            }

            // 同じロビーへ入り直している間に出ると、今の入室が入った部屋から出てしまう
            if (!joined || string.Equals(_claimedLobbyId, lobbyId, StringComparison.Ordinal))
            {
                return VoiceRoomReply.Ignore;
            }

            return VoiceRoomReply.Leave;
        }

        public void Release()
        {
            _pendingTicket = 0;
            _claimedLobbyId = null;
        }
    }
}
