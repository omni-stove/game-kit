using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // core は EOS の SDK を参照しないので、SDK を呼ぶ実装はゲームの側 (シューターなら Shooter.NetEos.EosVoiceSession) に置き、この口で ClientVoice に渡す。
    public interface IVoiceSession : IDisposable
    {
        event Action<IReadOnlyList<string>> SpeakersChanged;

        event Action<VoiceSessionState> StateChanged;

        VoiceSessionState State { get; }

        string LobbyId { get; }

        IReadOnlyList<string> Speakers { get; }

        bool WantsSending { get; }

        bool IsSending { get; }

        void Tick();

        void Join(string lobbyId, Action<string> done);

        void Leave();

        void SetSending(bool sending);

        void SetReceiving(string participantId, bool receiving);

        void SetVolume(float volume);
    }
}
