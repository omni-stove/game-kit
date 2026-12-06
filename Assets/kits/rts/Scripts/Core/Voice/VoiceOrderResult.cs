using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 声の命令 1 つを試合に出した結果。
    public sealed class VoiceOrderResult
    {
        private static readonly IReadOnlyList<Command> _noCommands = Array.Empty<Command>();

        public VoiceOrderResult(
            string intentId,
            VoiceOrderRefusal refusal,
            string squadId = null,
            IReadOnlyList<Command> commands = null,
            int produced = 0,
            int buildingId = 0)
        {
            IntentId = intentId;
            Refusal = refusal;
            SquadId = squadId;
            Commands = commands == null || commands.Count == 0 ? _noCommands : new List<Command>(commands).AsReadOnly();
            Produced = produced;
            BuildingId = buildingId;
        }

        // 文法が決めた命令の Id。聞き取れなかったときは null。
        public string IntentId { get; }

        public VoiceOrderRefusal Refusal { get; }

        public bool IsAccepted => Refusal == VoiceOrderRefusal.None;

        // 命令を受けた班。全軍への命令や生産では null。
        public string SquadId { get; }

        // Game.Issue に出した命令。
        public IReadOnlyList<Command> Commands { get; }

        // 生産の列に入れた数。
        public int Produced { get; }

        // 生産を頼んだ建物の Id。生産でなければ 0。
        public int BuildingId { get; }
    }
}
