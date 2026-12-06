using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public enum VoiceReplyKind
    {
        Accepted,
        Refused,
        Arrived,
        UnderAttack,
    }

    // ユニットの返事。文は持たず、話し手と文の文言キー、文に入れる名前の文言キーを持つ。字幕と声はゲームがこれから作る。
    public sealed class VoiceReply
    {
        private static readonly IReadOnlyList<string> _noArgs = Array.Empty<string>();

        public VoiceReply(
            VoiceReplyKind kind,
            int tick,
            string speakerKey,
            string textKey,
            string squadId = null,
            VoiceOrderRefusal refusal = VoiceOrderRefusal.None,
            IReadOnlyList<string> argKeys = null)
        {
            Kind = SpecGuard.Defined(kind, nameof(kind));
            Tick = tick;
            SpeakerKey = SpecGuard.NameKey(speakerKey);
            TextKey = SpecLists.Id(textKey, nameof(textKey));
            SquadId = squadId;
            Refusal = SpecGuard.Defined(refusal, nameof(refusal));
            ArgKeys = argKeys == null || argKeys.Count == 0 ? _noArgs : new List<string>(argKeys).AsReadOnly();
        }

        public VoiceReplyKind Kind { get; }

        public int Tick { get; }

        // 話し手の名前の文言キー。班の nameKey、建物の nameKey、または RtsVoiceSpec.CommanderKey。
        public string SpeakerKey { get; }

        public string TextKey { get; }

        // 返事をした班。全軍や建物の返事では null。
        public string SquadId { get; }

        public VoiceOrderRefusal Refusal { get; }

        // 文の {0}、{1} に入れる名前 (ユニットや建物の nameKey など) の文言キー。
        public IReadOnlyList<string> ArgKeys { get; }
    }
}
