using System;

namespace GameKit.Core.Tests
{
    public sealed partial class GenreNeutralTypesTests
    {
        internal static readonly Type[] MatchTypes =
        {
            typeof(Team),
            typeof(TeamRelation),
            typeof(TeamAssigner),
            typeof(TeamBalancer),
            typeof(TeamBalanceMember),
            typeof(TeamMove),
            typeof(Participant),
            typeof(ParticipantTable),
            typeof(IParticipants),
            typeof(Side),
            typeof(SideScore),
            typeof(SpawnPoint),
            typeof(SpawnSelector),
            typeof(IGameMode),
            typeof(GameModeState),
            typeof(Match),
            typeof(MatchOutcome),
            typeof(MatchResult),
            typeof(ModeSession),
            typeof(ModeOutcome),
            typeof(ModeStatus),
            typeof(RoundSession),
            typeof(RoundPhase),
            typeof(RoundEndReason),
            typeof(IWinCondition),
            typeof(IScoreRule),
            typeof(ITeamLayout),
            typeof(IRespawnPolicy),
            typeof(ScoreLimitWin),
            typeof(TimeLimitWin),
            typeof(LastSideStandingWin),
            typeof(HealthShareWin),
            typeof(LeaderStandingWin),
            typeof(ISideLeaders),
            typeof(RespawnAnchor),
            typeof(RespawnAnchorOrder),
            typeof(RespawnCountdown),
            typeof(TeamPalette),
            typeof(TeamPaletteJson),
            typeof(ColorPalette),
            typeof(PaletteColor),
            typeof(ScoreboardEntry),
            typeof(ScoreboardRows),
            typeof(ScoreboardSection),
            typeof(ScoreboardName),
            typeof(ScoreboardNameKind),
            typeof(ScoreboardConnection),
        };
    }
}
