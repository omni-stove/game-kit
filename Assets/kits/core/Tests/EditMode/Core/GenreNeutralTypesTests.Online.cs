using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] OnlineTypes =
        {
            typeof(MapVote),
            typeof(MapVoteCandidate),
            typeof(MapVoteCast),
            typeof(MapVoteDecision),
            typeof(MapVoteDecisionReason),
            typeof(MapVoteStatus),
            typeof(MapVoteLog),
            typeof(RejoinKey),
            typeof(RetrySchedule),
            typeof(ReportReason),
            typeof(BlockList),
            typeof(TextChat),
            typeof(VoiceSettings),
            typeof(VoiceStatus),
            typeof(ServerDrainState),
            typeof(ServerDrainStop),
            typeof(ServerLogFormat),
            typeof(JoinCode),
            typeof(JoinCodeOutcome),
            typeof(ConnectionExtras),
            typeof(LobbyAttribute),
            typeof(LobbyCommand),
            typeof(TickClock),
            typeof(PredictionBuffer<,>),
            typeof(ReconcileOutcome),
            typeof(ReconcileResult),
            typeof(DisconnectKind),
            typeof(SkillRating),
            typeof(SkillSpec),
            typeof(SkillSave),
            typeof(SkillJson),
            typeof(SkillLog),
        };
    }
}
